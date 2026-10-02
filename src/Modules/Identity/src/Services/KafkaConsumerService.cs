using System.Text.Json;
using Confluent.Kafka;
using Identity.Extensions;
using Identity.Identity.Events;
using Identity.Identity.Exceptions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Identity.Services;

public sealed class KafkaConsumerService(
    ConsumerConfig consumerConfig,
    KafkaOptions kafkaOptions,
    IServiceScopeFactory scopeFactory,
    ILogger<KafkaConsumerService> logger) : BackgroundService
{
    private const int MaxRetries = 5;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Offload blocking Kafka consumption to a background thread
        await Task.Yield();

        using IConsumer<Ignore, string> consumer = new ConsumerBuilder<Ignore, string>(consumerConfig)
            .SetErrorHandler((_, err) => logger.LogWarning("Kafka error: {Reason}", err.Reason))
            .Build();

        consumer.Subscribe(kafkaOptions.Topics);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    ConsumeResult<Ignore, string> consumeResult = consumer.Consume(stoppingToken);
                    if (consumeResult.Message is null) continue;

                    // Console.WriteLine($"Received message at {consumeResult.TopicPartitionOffset}: {consumeResult.Message}");
                    // Console.WriteLine($"Message: {consumeResult.Message.Key}: {consumeResult.Message.Value}");
                    await ProcessWithRetryAsync(consumeResult, stoppingToken);
                    consumer.Commit(consumeResult);
                }
                catch (ConsumeException ex)
                {
                    logger.LogWarning("Consume error: {Reason}", ex.Error.Reason);
                }
                catch (KafkaException ex)
                {
                    logger.LogWarning(ex, "Kafka error: {Reason}", ex.Error.Reason);
                }
                catch (OperationCanceledException) { break; } // Triggered when stoppingToken is canceled during Consume
            }
        }
        finally
        {
            consumer.Close();
        }
    }

    private async Task ProcessWithRetryAsync(ConsumeResult<Ignore, string> result, CancellationToken ct)
    {
        for (int attempt = 1; attempt <= MaxRetries; attempt++)
        {
            try
            {
                await ProcessAsync(result, ct);
                return;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw; // shutting down: don't commit, message is redelivered next start
            }
            catch (Exception ex) when (attempt < MaxRetries)
            {
                TimeSpan delay = TimeSpan.FromSeconds(Math.Pow(2, attempt)); // 2s, 4s, 8s, 16s
                logger.LogWarning(ex, "Attempt {Attempt}/{Max} failed for {Tpo}, retrying in {Delay}s",
                    attempt, MaxRetries, result.TopicPartitionOffset, delay.TotalSeconds);
                await Task.Delay(delay, ct);
            }
            catch (Exception ex)
            {
                logger.LogCritical(ex, "Giving up on {Tpo} after {Max} attempts. Value: {Value}",
                    result.TopicPartitionOffset, MaxRetries, result.Message.Value);
                // TODO: publish to a dead-letter topic or persist to a failed_events table
                return;
            }
        }
    }

    private async Task ProcessAsync(ConsumeResult<Ignore, string> result, CancellationToken ct)
    {
        KeycloakEnvelope? envelope;
        try
        {
            envelope = JsonSerializer.Deserialize<KeycloakEnvelope>(result.Message.Value, Json);
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "Malformed message at {Tpo}, skipping", result.TopicPartitionOffset);
            return; // commit and move on (or publish to a DLQ)
        }

        if (envelope is null) return;

        await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
        IAuthEventHandler? handler = scope.ServiceProvider.GetServices<IAuthEventHandler>()
            .FirstOrDefault(h => h.EventType == envelope.Data.Type);

        if (handler is null) return; // not interested in this event type

        try
        {
            await handler.HandleAsync(envelope, ct);
        }
        catch (InvalidEventException ex)
        {
            logger.LogError(ex, "Invalid event {EventId}, skipping", envelope.EventId);
        }
    }
}