using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;

using Host.Extensions;
using BuildingBlocks.Web;

using Identity.Extensions;
using OpenIddict.Validation.AspNetCore;
using Wallet.Extensions;


var builder = WebApplication.CreateBuilder(args);

builder.AddSharedInfrastructure();

builder.AddIdentityModules();
builder.AddWalletModules();

// builder.Services.Configure<AuthenticationOptions>(options =>
// {
//     options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
//     options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
// });
builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme;
});

var app = builder.Build();

app.UseIdentityModules();
app.UseWalletModules();

app.UseAuthentication();
app.UseAuthorization();


app.UserSharedInfrastructure();
app.MapMinimalEndpoints();

app.Run();
