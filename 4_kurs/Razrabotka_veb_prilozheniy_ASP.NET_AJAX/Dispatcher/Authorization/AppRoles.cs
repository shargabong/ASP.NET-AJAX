namespace Dispatcher.Authorization;

public static class AppRoles
{
    public const string Admin = "Admin";
    public const string OnCall = "OnCall";
}

public static class AppPolicies
{
    public const string IncidentOwner = "IncidentOwner";

    public const string ServiceAdmin = "ServiceAdmin";
}
