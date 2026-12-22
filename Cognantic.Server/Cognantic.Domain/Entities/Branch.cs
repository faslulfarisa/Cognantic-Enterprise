using Cognantic.Domain.Common;

namespace Cognantic.Domain.Entities;

public class Branch : BaseEntity
{
    public Guid OrganizationId { get; set; }

    public string Name { get; set; } = string.Empty;
}