using System.Security.Claims;
using Marketplace.Extensions;

namespace Marketplace.Models;

public class VeracityUser
{
    public Guid VeracityUserId { get; set; }
    public string? DisplayName { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Email { get; set; }

    public VeracityUser(ClaimsIdentity identity)
    {
        VeracityUserId = Guid.Parse(ClaimReader.GetClaimValue(identity, VeracityClaimTypes.VeracityUserId)!);
        FirstName = ClaimReader.GetClaimValue(identity, VeracityClaimTypes.FirstName);
        LastName = ClaimReader.GetClaimValue(identity, VeracityClaimTypes.LastName);
        Email = ClaimReader.GetClaimValue(identity, VeracityClaimTypes.Email);
        DisplayName = ClaimReader.GetClaimValue(identity, VeracityClaimTypes.DisplayName) ?? GetDisplayNameOrProvideDefault();
    }

    public string GetDisplayNameOrProvideDefault() => DisplayName ?? $"{LastName}, {FirstName}";
}