using MediatR;
using Microsoft.EntityFrameworkCore;
using Cognantic.Application.Common;
using Cognantic.Application.Common.Interfaces;

namespace Cognantic.Application.Features.Admin.GetVettingList;

public class GetVettingListHandler
    : IRequestHandler<VettingListRequest, Result<List<VettingListResponse>>>
{
    private readonly ICognanticDbContext _context;

    public GetVettingListHandler(ICognanticDbContext context) => _context = context;

    public async Task<Result<List<VettingListResponse>>> Handle(
        VettingListRequest request, CancellationToken cancellationToken)
    {
        // ── THE FIX ───────────────────────────────────────────────────────────
        // Old code filtered !c.IsActive — but clinicians registered via the app
        // start as IsActive=true. The correct filter is VettingStatus == "Pending".
        // ─────────────────────────────────────────────────────────────────────
        var query = _context.Clinician
            .Include(c => c.Sessions)   // for session count
            .AsQueryable();

        if (request.PendingOnly)
            query = query.Where(c => c.VettingStatus == "Pending");

        var list = await query
            .OrderByDescending(c => c.CreatedTime)
            .Select(c => new VettingListResponse
            {
                ClinicianId = c.Id,
                Name = c.Name,
                Email = c.Email,
                Specialization = c.Specialty,
                Credential = c.Credential ?? string.Empty,
                AppliedDate = c.CreatedTime,
                VettingStatus = c.VettingStatus,
                IsVetted = c.VettingStatus == "Approved",
                DocumentsUrl = string.Empty,   // Phase 2: attach license upload URL
            })
            .ToListAsync(cancellationToken);

        return Result<List<VettingListResponse>>.Success(list);
    }
}