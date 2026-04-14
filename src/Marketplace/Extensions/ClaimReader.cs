using System.Security.Claims;

namespace Marketplace.Extensions;

public static class ClaimReader
{
    public static string? GetClaimValue(ClaimsIdentity claimsIdentity, string claimType) =>
        claimsIdentity.Claims.FirstOrDefault(o => o.Type == claimType)?.Value;

    public static string[] GetClaimsValue(ClaimsIdentity claimsIdentity, string claimType) =>
        claimsIdentity.Claims.Where(o => o.Type == claimType).Select(c => c.Value).ToArray();
}