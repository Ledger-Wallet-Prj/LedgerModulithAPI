using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;

using Host.Extensions;
using BuildingBlocks.Web;

using Identity.Extensions;
using Wallet.Extensions;


var builder = WebApplication.CreateBuilder(args);

builder.AddSharedInfrastructure();

builder.AddIdentityModules();
builder.AddWalletModules();

builder.Services.Configure<AuthenticationOptions>(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
});


var app = builder.Build();

app.UseIdentityModules();
app.UseWalletModules();

app.UseAuthentication();
app.UseAuthorization();


app.UserSharedInfrastructure();
app.MapMinimalEndpoints();

app.Run();
