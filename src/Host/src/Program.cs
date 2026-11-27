using Host.Extensions;
using BuildingBlocks.Web;

using Identity.Extensions;
using LedgerWallet.Extensions;
using Transaction.Extensions;


var builder = WebApplication.CreateBuilder(args);

builder.AddSharedInfrastructure();

builder.AddIdentityModules();
builder.AddWalletModules();
builder.AddTransactionModules();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();


app.UseIdentityModules();
app.UseWalletModules();

app.UserSharedInfrastructure();
app.MapMinimalEndpoints();

app.Run();
