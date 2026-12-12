namespace Cognantic.Application.Features.Admin.GetVettingList;

public class VettingListResponse
{
    public Guid ClinicianId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Specialization { get; set; } = string.Empty;
    public string Credential { get; set; } = string.Empty;   // "MD", "PhD" etc.
    public string DocumentsUrl { get; set; } = string.Empty;
    public DateTime AppliedDate { get; set; }
    public string VettingStatus { get; set; } = "Pending";      // "Pending" | "Approved" | "Rejected"
    public bool IsVetted { get; set; }
}