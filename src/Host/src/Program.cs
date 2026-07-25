using BuildingBlocks.Web;
using Host.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.AddSharedInfrastructure();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

app.UserSharedInfrastructure();
app.MapMinimalEndpoints();

app.Run();
