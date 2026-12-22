using Microsoft.AspNetCore.Identity;

namespace Cognantic.Infrastructure.Identity;

public class ApplicationUser : IdentityUser<Guid>
{
    public ApplicationUser()
    {
        Id = Guid.NewGuid();
    }

    public string FullName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = false;

    public bool RequiresEnrollment { get; set; } = true;
}