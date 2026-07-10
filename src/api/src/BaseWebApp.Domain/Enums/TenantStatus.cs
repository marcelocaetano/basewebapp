namespace BaseWebApp.Domain.Enums;

public enum TenantStatus
{
    Pending = 0,
    Active = 1,
    Suspended = 2,
    Deactivated = 3
}

public enum TenantPlan
{
    Starter = 0,
    Professional = 1,
    Enterprise = 2
}

public enum UserAccountStatus
{
    Active = 0,
    Locked = 1,
    Suspended = 2
}

public enum TenantMembershipRole
{
    Admin = 0,
    Member = 1,
    External = 2
}

public enum TenantMembershipStatus
{
    Active = 0,
    Suspended = 1,
    Inactive = 2
}

public enum ProjectStatus
{
    Active = 0,
    Completed = 1,
    Archived = 2
}
