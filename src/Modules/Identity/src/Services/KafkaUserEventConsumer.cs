using System.Text.Json;
using Confluent.Kafka;
using Identity.Extensions;
using Identity.Identity.Exceptions;
using Identity.Identity.Features.Shared.Events;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Identity.Services;

public sealed class KafkaUserEventConsumer(
    ConsumerConfig consumerConfig,
    KafkaOptions options,
    IServiceScopeFactory scopeFactory,
    ILogger<KafkaUserEventConsumer> logger) : BackgroundService
{
    private const int MaxAttempts = 5;

    // Consume() blocks, so run on its own thread instead of the host startup path.
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.Run(() => RunAsync(stoppingToken), stoppingToken);

    private async Task RunAsync(CancellationToken ct)
    {
        using IConsumer<string, string> consumer = new ConsumerBuilder<string, string>(consumerConfig)
            .SetErrorHandler((_, err) => logger.LogError("Kafka error: {Reason}", err.Reason))
            .Build();

        using IProducer<string, string> dlqProducer = new ProducerBuilder<string, string>(
            new ProducerConfig { BootstrapServers = consumerConfig.BootstrapServers }).Build();

        consumer.Subscribe(options.Topics);
        logger.LogInformation("Subscribed to {Topics}", string.Join(", ", options.Topics));

        try
        {
            while (!ct.IsCancellationRequested)
            {
                ConsumeResult<string, string>? result;
                try
                {
                    result = consumer.Consume(ct);
                }
                catch (ConsumeException ex)
                {
                    logger.LogError(ex, "Consume error");
                    continue;
                }

                if (result?.Message?.Value is null) continue; // tombstone / EOF

                if (await ProcessAsync(result, dlqProducer, ct))
                    consumer.Commit(result); // at-least-once: commit only after the handler succeeded
            }
        }
        catch (OperationCanceledException)
        {
            // shutting down
        }
        finally
        {
            consumer.Close();
        }
    }

    // Returns true when the message is finished with (handled, skipped or dead-lettered).
    private async Task<bool> ProcessAsync(
        ConsumeResult<string, string> result, IProducer<string, string> dlq, CancellationToken ct)
    {
        UserEventEnvelope? envelope;
        try
        {
            envelope = JsonSerializer.Deserialize<UserEventEnvelope>(result.Message.Value, UserEventJson.Options);
            if (envelope?.Data is null) throw new InvalidEventException("Envelope has no data.");
        }
        catch (Exception ex) when (ex is JsonException or InvalidEventException)
        {
            await DeadLetterAsync(result, dlq, ex, ct);
            return true;
        }

        for (int attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            try
            {
                using IServiceScope scope = scopeFactory.CreateScope();
                var dispatcher = scope.ServiceProvider.GetRequiredService<UserEventDispatcher>();
                await dispatcher.DispatchAsync(envelope, ct);
                return true;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return false; // not committed, will be redelivered
            }
            catch (InvalidEventException ex)
            {
                await DeadLetterAsync(result, dlq, ex, ct); // retrying a bad event won't help
                return true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Attempt {Attempt}/{Max} failed for event {EventId} ({Type})",
                    attempt, MaxAttempts, envelope.EventId, envelope.Data.Type);

                if (attempt == MaxAttempts)
                {
                    await DeadLetterAsync(result, dlq, ex, ct);
                    return true;
                }

                await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt)), ct);
            }
        }

        return false;
    }

    private async Task DeadLetterAsync(
        ConsumeResult<string, string> result, IProducer<string, string> dlq, Exception ex, CancellationToken ct)
    {
        logger.LogError(ex, "Dead-lettering {Topic}[{Partition}]@{Offset}",
            result.Topic, result.Partition.Value, result.Offset.Value);

        await dlq.ProduceAsync($"{result.Topic}.dlq", new Message<string, string>
        {
            Key = result.Message.Key,
            Value = result.Message.Value,
            Headers = new Headers { { "error", System.Text.Encoding.UTF8.GetBytes(ex.Message) } }
        }, ct);
    }
}