using Cognantic.Domain.Common;

namespace Cognantic.Domain.Entities;

public class ClinicService : BaseEntity
{
    public Guid OrganizationId { get; set; }

    public Guid BranchId { get; set; }

    public Guid? DepartmentId { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsPublished { get; set; } = false;
}