using MediatR;
using Microsoft.EntityFrameworkCore;
using Cognantic.Application.Common;
using Cognantic.Application.Common.Interfaces;

namespace Cognantic.Application.Features.Admin.GetStats;

public class GetAdminStatsHandler : IRequestHandler<GetAdminStatsRequest, Result<AdminStatsResponse>>
{
    private readonly ICognanticDbContext _context;

    public GetAdminStatsHandler(ICognanticDbContext context) => _context = context;

    public async Task<Result<AdminStatsResponse>> Handle(GetAdminStatsRequest request, CancellationToken cancellationToken)
    {
        var firstDayOfMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);

        var response = new AdminStatsResponse
        {
            TotalPatients = await _context.Patients.CountAsync(cancellationToken),
            TotalClinicians = await _context.Clinician.CountAsync(cancellationToken),
            TotalSessions = await _context.Session.CountAsync(cancellationToken),

            // Sum of all session amounts
            TotalRevenue = await _context.Session.SumAsync(s => s.Amount, cancellationToken),

            // Growth check
            NewUsersThisMonth = await _context.Users
                .Where(u => u.CreatedTime >= firstDayOfMonth)
                .CountAsync(cancellationToken),

            // AI Quality check
            AverageMatchScore = await _context.Match.AnyAsync()
                ? await _context.Match.AverageAsync(m => m.MatchScore, cancellationToken)
                : 0,

            // Breakdown by status (Scheduled, Completed, Cancelled)
            SessionsByStatus = await _context.Session
                .GroupBy(s => s.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Status, x => x.Count, cancellationToken)
        };

        return Result<AdminStatsResponse>.Success(response);
    }
}