using Confluent.Kafka;
using Identity.Extensions;
using Microsoft.Extensions.Hosting;

namespace Identity.Services;

public sealed class KafkaConsumerService(ConsumerConfig consumerConfig, KafkaOptions kafkaOptions) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Offload blocking Kafka consumption to a background thread
        await Task.Yield();

        using IConsumer<Ignore, string> consumer = new ConsumerBuilder<Ignore, string>(consumerConfig).Build();

        consumer.Subscribe(kafkaOptions.Topics);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                ConsumeResult<Ignore, string> consumeResult = consumer.Consume(stoppingToken);

                if (consumeResult.Message is not null)
                {
                    Console.WriteLine($"Received message at {consumeResult.TopicPartitionOffset}: {consumeResult.Message}");
                    Console.WriteLine($"Message: {consumeResult.Message.Key}: {consumeResult.Message.Value}");
                }

            }
            catch (ConsumeException e)
            {
                Console.WriteLine($"Consume error: {e.Error.Reason}");
            }
            catch (OperationCanceledException)
            {
                // Triggered when stoppingToken is canceled during Consume
                break;
            }
            catch (Exception e)
            {
                Console.WriteLine($"Unexpected error: {e.Message}");
            }
        }

        consumer.Close();
    }
}