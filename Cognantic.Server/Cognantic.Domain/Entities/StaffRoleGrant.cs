using Cognantic.Domain.Common;

namespace Cognantic.Domain.Entities;

public enum StaffRole
{
    Unknown = 0,
    OrganizationAdmin = 1,
    BranchAdmin = 2,
    Receptionist = 3,
    Clinician = 4,
    OperationsManager = 5
}

public class StaffRoleGrant : BaseEntity
{
    public Guid IdentityUserId { get; set; }

    public Guid OrganizationId { get; set; }

    public Guid? BranchId { get; set; }

    public StaffRole Role { get; set; }

    public DateTimeOffset EffectiveFromUtc { get; set; }

    public DateTimeOffset? EffectiveToUtc { get; set; }
}