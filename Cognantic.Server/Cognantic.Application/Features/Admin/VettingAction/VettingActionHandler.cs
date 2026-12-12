using MediatR;
using Microsoft.EntityFrameworkCore;
using Cognantic.Application.Common;
using Cognantic.Application.Common.Interfaces;

namespace Cognantic.Application.Features.Admin.VettingAction;

public class VettingActionHandler
    : IRequestHandler<VettingActionRequest, Result<VettingActionResponse>>
{
    private readonly ICognanticDbContext _context;

    public VettingActionHandler(ICognanticDbContext context) => _context = context;

    public async Task<Result<VettingActionResponse>> Handle(
        VettingActionRequest request, CancellationToken cancellationToken)
    {
        var clinician = await _context.Clinician
            .FirstOrDefaultAsync(c => c.Id == request.ClinicianId, cancellationToken);

        if (clinician == null)
            return Result<VettingActionResponse>.Failure("Clinician not found.");

      
        if (request.Approve)
        {
            clinician.VettingStatus = "Approved";
            clinician.IsActive = true;
        }
        else
        {
            clinician.VettingStatus = "Rejected";
            clinician.IsActive = false;
        }

        await _context.SaveChangesAsync(cancellationToken);

        return Result<VettingActionResponse>.Success(new VettingActionResponse
        {
            Status = request.Approve ? "Clinician Approved" : "Clinician Rejected",
            ProcessedAt = DateTime.UtcNow,
        });
    }
}