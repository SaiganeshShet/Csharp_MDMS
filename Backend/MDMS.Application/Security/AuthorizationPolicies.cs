namespace MDMS.Application.Security;

/// <summary>
/// Named authorization policy constants configured in the API.
/// </summary>
public static class AuthorizationPolicies
{
    public const string EnterpriseAdminOnly = "EnterpriseAdminOnly";
    public const string ZoneAdminOnly = "ZoneAdminOnly";
    public const string EndUserOnly = "EndUserOnly";
    public const string ZoneOrEnterprise = "ZoneOrEnterprise";
}
