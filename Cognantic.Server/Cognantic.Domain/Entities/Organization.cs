using Cognantic.Domain.Common;

namespace Cognantic.Domain.Entities;

public class Organization : BaseEntity
{
    public string Name { get; set; } = string.Empty;
}