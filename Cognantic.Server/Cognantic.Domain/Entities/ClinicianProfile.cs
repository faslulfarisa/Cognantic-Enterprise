using Cognantic.Domain.Common;

namespace Cognantic.Domain.Entities;

public class ClinicianProfile : BaseEntity
{
    public Guid IdentityUserId { get; set; }

    public Guid OrganizationId { get; set; }

    public string DisplayName { get; set; } = string.Empty;
}