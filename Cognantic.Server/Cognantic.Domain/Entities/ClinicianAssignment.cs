using Cognantic.Domain.Common;

namespace Cognantic.Domain.Entities;

public class ClinicianAssignment : BaseEntity
{
    public Guid ClinicianProfileId { get; set; }

    public Guid OrganizationId { get; set; }

    public Guid BranchId { get; set; }

    public DateTimeOffset EffectiveFromUtc { get; set; }

    public DateTimeOffset? EffectiveToUtc { get; set; }
}