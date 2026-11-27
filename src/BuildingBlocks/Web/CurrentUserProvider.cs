// using System.Security.Claims;
// using Microsoft.AspNetCore.Http;
//
// namespace BuildingBlocks.Web;
//
//
// /// <summary>
// /// Provides access to information about the currently authenticated user.
// /// </summary>
// public interface ICurrentUserProvider
// {
//     Guid? GetCurrentUserId();
// }
//
// /// <summary>
// /// Retrieves information about the currently authenticated user from the current HTTP request.
// /// </summary>
// public sealed class CurrentUserProvider : ICurrentUserProvider
// {
//     private readonly IHttpContextAccessor _httpContextAccessor;
//
//     public CurrentUserProvider(IHttpContextAccessor httpContextAccessor)
//     {
//         _httpContextAccessor = httpContextAccessor;
//     }
//
//
//     public Guid? GetCurrentUserId()
//     {
//         // Retrieve the NameIdentifier claim from the authenticated user.
//         string? nameIdentifier = _httpContextAccessor?.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
//
//         // Convert the claim value to Guid if possible.
//         return Guid.TryParse(nameIdentifier, out Guid userId) ? userId : null;
//     }
// }