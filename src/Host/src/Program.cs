using BuildingBlocks.Web;
using Host.Extensions;
using Identity.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.AddSharedInfrastructure();

builder.AddIdentityModules();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

app.UseIdentityModules();

app.UserSharedInfrastructure();
app.MapMinimalEndpoints();

app.Run();
