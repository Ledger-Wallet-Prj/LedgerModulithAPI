using BuildingBlocks.Web;
using Host.Extensions;
using Identity.Extensions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;


var builder = WebApplication.CreateBuilder(args);

builder.AddSharedInfrastructure();

builder.AddIdentityModules();

builder.Services.Configure<AuthenticationOptions>(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
});


var app = builder.Build();

app.UseIdentityModules();


app.UseAuthentication();
app.UseAuthorization();


app.UserSharedInfrastructure();
app.MapMinimalEndpoints();

app.Run();
