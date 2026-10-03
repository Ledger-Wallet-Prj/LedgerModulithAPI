using Host.Extensions;
using BuildingBlocks.Web;

using Identity.Extensions;
using Wallet.Extensions;


var builder = WebApplication.CreateBuilder(args);

builder.AddSharedInfrastructure();

builder.AddIdentityModules();
builder.AddWalletModules();

var app = builder.Build();

app.UseIdentityModules();
app.UseWalletModules();

// app.UseAuthentication();
// app.UseAuthorization();


app.UserSharedInfrastructure();
app.MapMinimalEndpoints();

app.Run();
