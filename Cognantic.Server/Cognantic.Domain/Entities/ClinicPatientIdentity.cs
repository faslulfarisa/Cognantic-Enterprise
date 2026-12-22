using Cognantic.Domain.Common;

namespace Cognantic.Domain.Entities;

public class ClinicPatientIdentity : BaseEntity
{
    public Guid OrganizationId { get; set; }

    public Guid IdentityUserId { get; set; }

    public Guid? LegacyPatientId { get; set; }
}