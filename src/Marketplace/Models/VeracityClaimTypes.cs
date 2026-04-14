namespace Marketplace.Models;

public static class VeracityClaimTypes
{
    public static readonly string Email = "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress";
    public static readonly string FirstName = "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/givenname";
    public static readonly string LastName = "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/surname";
    public static readonly string VeracityUserId = "userId";
    public static readonly string DisplayName = "name";
}