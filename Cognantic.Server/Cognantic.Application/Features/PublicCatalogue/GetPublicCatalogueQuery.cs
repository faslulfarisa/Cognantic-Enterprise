using Cognantic.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cognantic.Application.Features.PublicCatalogue;

public record PublicClinicServiceResponse(
    Guid Id,
    string Name,
    string OrganizationName,
    string BranchName);

public record GetPublicCatalogueQuery(
    Guid? AfterId,
    int Limit)
    : IRequest<IReadOnlyList<PublicClinicServiceResponse>>;

public sealed class GetPublicCatalogueQueryHandler :
    IRequestHandler<
        GetPublicCatalogueQuery,
        IReadOnlyList<PublicClinicServiceResponse>>
{
    private readonly ICognanticDbContext _context;

    public GetPublicCatalogueQueryHandler(
        ICognanticDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<PublicClinicServiceResponse>> Handle(
        GetPublicCatalogueQuery request,
        CancellationToken cancellationToken)
    {
        var services = _context.ClinicServices
            .AsNoTracking()
            .Where(s => s.IsActive && s.IsPublished);

        if (request.AfterId.HasValue)
        {
            var afterId = request.AfterId.Value;

            services = services.Where(
                s => s.Id.CompareTo(afterId) > 0);
        }

        var query =
            from service in services
            join organization in _context.Organizations.AsNoTracking()
                on service.OrganizationId equals organization.Id
            join branch in _context.Branches.AsNoTracking()
                on new
                {
                    service.OrganizationId,
                    BranchId = service.BranchId
                }
                equals new
                {
                    branch.OrganizationId,
                    BranchId = branch.Id
                }
            where organization.IsActive && branch.IsActive
            orderby service.Id
            select new
            {
                service.Id,
                service.Name,
                OrganizationName = organization.Name,
                BranchName = branch.Name
            };

        return await query
            .Take(Math.Clamp(request.Limit, 1, 100))
            .Select(s => new PublicClinicServiceResponse(
                s.Id,
                s.Name,
                s.OrganizationName,
                s.BranchName))
            .ToListAsync(cancellationToken);
    }
}