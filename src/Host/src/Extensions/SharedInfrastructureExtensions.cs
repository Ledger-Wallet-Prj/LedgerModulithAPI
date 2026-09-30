using BuildingBlocks.Authorization;
using BuildingBlocks.Messaging;
using Figgle.Fonts;
using BuildingBlocks.OpenApi;
using BuildingBlocks.Web;
using Identity;
using Wallet;

namespace Host.Extensions;

/// <summary>
/// Contains extension methods used to configure shared application infrastructure.
/// </summary>
public static class SharedInfrastructureExtensions
{
    public static WebApplicationBuilder AddSharedInfrastructure(this WebApplicationBuilder builder)
    {
        AppOptions appOptions = builder.Configuration.GetOptions<AppOptions>(nameof(AppOptions));
        Console.WriteLine(FiggleFonts.Doom.Render(appOptions.Name));

        // builder.Services.AddJwt(builder.Configuration);
        builder.Services.AddWalletAuthorizationPolicies();

        builder.Services.AddScoped<ICurrentUserProvider, CurrentUserProvider>();
        // builder.Services.AddTransient<AuthHeaderHandler>();

        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddAspnetOpenApi();
        builder.Services.AddHttpContextAccessor();

        builder.AddSharedWolverine(typeof(IdentityRoot).Assembly, typeof(WalletRoot).Assembly);

        // builder.Services.AddProblemDetails();

        return builder;
    }

    public static WebApplication UserSharedInfrastructure(this WebApplication app)
    {
        AppOptions appOptions = app.Configuration.GetOptions<AppOptions>(nameof(AppOptions));

        app.MapGet("/", x => x.Response.WriteAsync(FiggleFonts.Doom.Render(appOptions.Name)));

        if (app.Environment.IsDevelopment()) app.UseAspnetOpenApi();

        return app;
    }
}