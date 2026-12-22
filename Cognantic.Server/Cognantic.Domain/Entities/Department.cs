using Cognantic.Domain.Common;

namespace Cognantic.Domain.Entities;

public class Department : BaseEntity
{
    public Guid OrganizationId { get; set; }

    public Guid BranchId { get; set; }

    public string Name { get; set; } = string.Empty;
}