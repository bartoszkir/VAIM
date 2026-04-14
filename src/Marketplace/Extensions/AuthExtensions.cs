using System.Security.Claims;
using System.Security.Principal;
using Marketplace.Models;

namespace Marketplace.Extensions;

public static class AuthExtensions
{
    public static VeracityUser AuthenticatedUser(this IIdentity identity) => new((identity as ClaimsIdentity)!);
}