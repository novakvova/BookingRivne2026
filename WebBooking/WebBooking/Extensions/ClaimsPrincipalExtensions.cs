using System.Security.Claims;

namespace WebBooking.Extensions;

public static class ClaimsPrincipalExtensions
{
    /// <summary>Id користувача з claim "id" JWT-токена або null, якщо його немає.</summary>
    public static long? GetUserId(this ClaimsPrincipal user)
        => long.TryParse(user.FindFirst("id")?.Value, out var id) ? id : null;
}
