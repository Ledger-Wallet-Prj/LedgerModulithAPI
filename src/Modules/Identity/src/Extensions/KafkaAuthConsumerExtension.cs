using System.ComponentModel.DataAnnotations;
using BuildingBlocks.Web;
using Confluent.Kafka;
using Identity.Identity.Events;
using Identity.Identity.Features.Customer;
// using Identity.Identity.Events.Registration;
using Identity.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Identity.Extensions;

public sealed class KafkaOptions
{
    [Required] public string BootstrapServers { get; set; } = string.Empty;

    [Required] public string GroupId { get; set; } = string.Empty;

    [Required] public string ClientId { get; set; } = string.Empty;

    [Required] [MinLength(1)] public string[] Topics { get; set; } = [];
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
            SessionTimeoutMs = 45000
        };

        services.AddSingleton(kafkaOptions);
        services.AddSingleton(consumerConfig);

        services.AddHostedService<KafkaConsumerService>();

        // services.AddScoped<IAuthEventHandler, RegisterEventHandler>();
        services.AddScoped<IAuthEventHandler, CreateCustomerHandler>();
        
        return services;
    }
}