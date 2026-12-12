using System.ComponentModel.DataAnnotations;

namespace Cognantic.Domain.Common;

public abstract class BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public bool IsActive { get; set; } = true;
    public DateTime CreatedTime { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = "System"; // Usually set via Interceptor
    [Timestamp]
    public byte[] RowVersion { get; set; }
}