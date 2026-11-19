using System.ComponentModel.DataAnnotations;
using BuildingBlocks.Web;
using Confluent.Kafka;
using Identity.Services;
// using Identity.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Identity.Extensions;

public sealed class KafkaOptions
{
    [Required] public string BootstrapServers { get; set; } = string.Empty;

    [Required] public string GroupId { get; set; } = string.Empty;

    [Required] public string ClientId { get; set; } = string.Empty;

    [Required] [MinLength(1)] public string[] Topics { get; set; } = [];
    
    public int TopicMetadataRefreshMs { get; set; } = 30000;
}

public static class KafkaAuthConsumerExtension
{
    public static IServiceCollection AddKafkaAuthConsumer(this IServiceCollection services,
        IConfiguration configuration)
    {
        KafkaOptions kafkaOptions = configuration.GetOptions<KafkaOptions>("Kafka");

        Console.WriteLine($"Using Kafka consumer: {kafkaOptions}");
        
        ConsumerConfig consumerConfig = new()
        {
            BootstrapServers = kafkaOptions.BootstrapServers,
            GroupId = kafkaOptions.GroupId,
            ClientId = kafkaOptions.ClientId,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false,
            SessionTimeoutMs = 45000,
            TopicMetadataRefreshIntervalMs = kafkaOptions.TopicMetadataRefreshMs
        };

        services.AddSingleton(kafkaOptions);
        services.AddSingleton(consumerConfig);
        
        services.AddHostedService<KafkaUserEventConsumer>();
        services.AddScoped<UserEventDispatcher>();
       
        return services;
    }
}