using System.Text.Json.Serialization;
using BuildingBlocks.Authorization;
using BuildingBlocks.Core.Security;
using BuildingBlocks.EFCore;
using BuildingBlocks.Jwt;
using BuildingBlocks.Messaging;
using Figgle.Fonts;
using BuildingBlocks.OpenApi;
using BuildingBlocks.Web;
using Identity;
using Identity.Extensions;
using LedgerWallet;
using LedgerWallet.Extensions;
using Transaction;
using Transaction.Extensions;
using Transaction.Transaction;
using Transaction.Transaction.Features;
using Wolverine.Http;
using Wolverine.Http.FluentValidation;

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

        builder.Services.AddJwtAuthentication(builder.Configuration);
        builder.Services.AddAuthorizationPolicies();

        // builder.Services.AddTransient<AuthHeaderHandler>();

        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddAspnetOpenApi();
        builder.Services.AddHttpContextAccessor();

        builder.Services.AddWolverineHttp();

        builder.Services.AddScoped<ICurrentUserProvider, CurrentUserProvider>();
        builder.Services.AddScoped<IUserIdResolver, UserIdResolver>();

        builder.Services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        PostgresOptions postgresOptions = builder.Configuration.GetOptions<PostgresOptions>(nameof(PostgresOptions));

        builder.AddSharedWolverine(
            opts =>
            {
                opts.AddIdentityWolverineStore(postgresOptions.Identity.ConnectionString);
                opts.AddWalletWolverineStore(postgresOptions.Wallet.ConnectionString);
                opts.AddTransactionWolverineStore(postgresOptions.Transaction.ConnectionString);
                opts.Policies.UseAncillaryStorageFromAssemblyContaining<TransferMoneySaga>(typeof(ITransactionStore));
            },
            typeof(IdentityRoot).Assembly,
            typeof(WalletRoot).Assembly,
            typeof(TransactionRoot).Assembly);

        // builder.Services.AddProblemDetails();

        return builder;
    }

    public static WebApplication UserSharedInfrastructure(this WebApplication app)
    {
        AppOptions appOptions = app.Configuration.GetOptions<AppOptions>(nameof(AppOptions));

        app.MapGet("/", x => x.Response.WriteAsync(FiggleFonts.Doom.Render(appOptions.Name)));

        if (app.Environment.IsDevelopment()) app.UseAspnetOpenApi();

        app.MapWolverineEndpoints(http =>
        {
            http.RejectUnparseableQueryValues = true;
            
            http.UseFluentValidationProblemDetailMiddleware();

            // Global prefix for all Wolverine.HTTP endpoints
            http.RoutePrefix("api");
            
            // Prefix by namespace
            http.RoutePrefix("api/wallets", forEndpointsInNamespace: "LedgerWallet.LedgerWallet.Features");
            http.RoutePrefix("api/transactions", forEndpointsInNamespace: "Transaction.Transaction.Features");
        });

        return app;
    }
}