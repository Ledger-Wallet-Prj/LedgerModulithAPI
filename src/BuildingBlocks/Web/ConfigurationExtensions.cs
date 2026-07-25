using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Options;

namespace BuildingBlocks.Web;



/// <summary>
/// Provides helper methods for loading strongly typed configuration objects from appsettings.json.
/// </summary>
public static class ConfigurationExtensions
{
    /// <summary>
    /// Reads a configuration section and converts it into a strongly typed object.
    /// </summary>
    public static TModel GetOptions<TModel>(this IConfiguration configuration, string section) where TModel : new()
    {
        var model = new TModel();
        configuration.GetSection(section).Bind(model);
        return model;
    }

    /// <summary>
    /// Reads configuration through IServiceCollection.
    /// </summary>
    public static TModel GetOptions<TModel>(this IServiceCollection service, string section) where TModel : new()
    {
        var model = new TModel();
        var configuration = service.BuildServiceProvider().GetService<IConfiguration>();
        configuration?.GetSection(section).Bind(model);
        return model;
    }

    /// <summary>
    /// Reads configuration from a WebApplication instance.
    /// </summary>
    public static TModel GetOptions<TModel>(this WebApplication app, string section) where TModel : new()
    {
        var model = new TModel();
        app.Configuration?.GetSection(section).Bind(model);
        return model;
    }

    /// <summary>
    /// Registers strongly typed options with validation.
    ///
    /// Example:
    ///
    /// services.AddValidateOptions&lt;JwtOptions&gt;();
    ///
    /// Enables:
    /// - Configuration binding
    /// - Data annotation validation
    /// - Dependency injection access
    /// </summary>
    public static void AddValidateOptions<TModel>(this IServiceCollection service) where TModel : class, new()
    {
        service.AddOptions<TModel>()
            .BindConfiguration(typeof(TModel).Name)
            .ValidateDataAnnotations();

        /*
         * Allows injecting TModel directly:
         *
         * public MyService(JwtOptions options)
         *
         */
        service.AddSingleton(x => x.GetRequiredService<IOptions<TModel>>().Value);
    }
}