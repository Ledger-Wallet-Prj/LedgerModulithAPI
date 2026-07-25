using Microsoft.AspNetCore.Routing;

namespace BuildingBlocks.Web;


/// <summary>
/// Represents a Minimal API endpoint.
///
/// Implement this interface in a class to define one or more HTTP endpoints.
///
/// Example:
///
/// public class ProductEndpoint : IMinimalEndpoint
/// {
///     public IEndpointRouteBuilder MapEndpoint(IEndpointRouteBuilder builder)
///     {
///         builder.MapGet("/products", GetProducts);
///         return builder;
///     }
/// }
///
/// During application startup, all implementations are automatically discovered, registered, and mapped.
/// </summary>
public interface IMinimalEndpoint
{
    IEndpointRouteBuilder MapEndpoint(IEndpointRouteBuilder builder);
}
