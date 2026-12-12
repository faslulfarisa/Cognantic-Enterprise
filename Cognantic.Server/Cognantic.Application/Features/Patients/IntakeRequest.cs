using MediatR;
using Cognantic.Application.Common;

namespace Cognantic.Application.Features.Patients;

public class IntakeRequest : IRequest<Result<IntakeResponse>>
{
    // Sent from frontend as the logged-in User.Id
    public Guid Id { get; set; }

    // Step 1 — Profile fields (NEW)
    public string Language { get; set; } = string.Empty;
    public string AgeGroup { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string SessionMode { get; set; } = string.Empty;

    // Step 2 — Assessment
    public string Narrative { get; set; } = string.Empty;
    public int InitialResilienceScore { get; set; } = 50;
}