using System.Security.Claims;
using Cognantic.Application.Common.Interfaces;
using Cognantic.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cognantic.Application.Features.Admin.ClinicServices;

public enum SaveClinicServiceStatus
{
    Saved,
    Denied,
    Invalid,
    Conflict
}

public record SaveClinicServiceResult(
    SaveClinicServiceStatus Status,
    ClinicServiceResponse? Service = null);

public record SaveClinicServiceCommand(
    ClaimsPrincipal Principal,
    Guid OrganizationId,
    Guid BranchId,
    Guid? ServiceId,
    Guid? DepartmentId,
    string Name,
    bool? IsPublished,
    byte[]? RowVersion,
    string CorrelationId)
    : IRequest<SaveClinicServiceResult>;

public class SaveClinicServiceHandler
    : IRequestHandler<SaveClinicServiceCommand, SaveClinicServiceResult>
{
    private readonly ICognanticDbContext _context;
    private readonly IClinicAdministrationScope _scope;

    public SaveClinicServiceHandler(
        ICognanticDbContext context,
        IClinicAdministrationScope scope)
    {
        _context = context;
        _scope = scope;
    }

    public async Task<SaveClinicServiceResult> Handle(
        SaveClinicServiceCommand request,
        CancellationToken cancellationToken)
    {
        if (request.Principal.Identity?.IsAuthenticated != true ||
            !Guid.TryParse(
                request.Principal.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                out var actorId))
        {
            return new(SaveClinicServiceStatus.Denied);
        }

        var name = request.Name?.Trim();

        bool isUpdate = request.ServiceId.HasValue;

        if (string.IsNullOrWhiteSpace(name) ||
            name.Length > 150 ||
            !request.IsPublished.HasValue ||
            (isUpdate && request.RowVersion is not { Length: 8 }) ||
            (!isUpdate && request.RowVersion != null))
        {
            return new(SaveClinicServiceStatus.Invalid);
        }

        var correlationId = string.IsNullOrWhiteSpace(request.CorrelationId)
            ? Guid.NewGuid().ToString("N")
            : request.CorrelationId;

        if (correlationId.Length > 128)
            correlationId = correlationId[..128];

        var action = isUpdate
            ? "ClinicServiceUpdate"
            : "ClinicServiceCreate";

        await using var transaction =
            await _context.BeginSerializableTransactionAsync(
                cancellationToken);

        // Verify current branch administration permissions
        if (!await _scope.CanManageBranchAsync(
                request.Principal,
                request.OrganizationId,
                request.BranchId,
                cancellationToken))
        {
            AddAudit(AuditOutcome.Denied, null, false);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new(SaveClinicServiceStatus.Denied);
        }

        // Ensure the department belongs to the same branch
        if (request.DepartmentId.HasValue)
        {
            var departmentExists = await _context.Departments.AnyAsync(
                d => d.Id == request.DepartmentId.Value &&
                     d.OrganizationId == request.OrganizationId &&
                     d.BranchId == request.BranchId &&
                     d.IsActive,
                cancellationToken);

            if (!departmentExists)
            {
                AddAudit(AuditOutcome.Failed, null, true);

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return new(SaveClinicServiceStatus.Invalid);
            }
        }

        ClinicService service;

        if (isUpdate)
        {
            var existingService = await _context.ClinicServices
                .AsTracking()
                .SingleOrDefaultAsync(
                    s => s.Id == request.ServiceId &&
                         s.OrganizationId == request.OrganizationId &&
                         s.BranchId == request.BranchId &&
                         s.IsActive,
                    cancellationToken);

            if (existingService == null)
            {
                AddAudit(AuditOutcome.Denied, null, true);

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return new(SaveClinicServiceStatus.Denied);
            }

            // Reject stale updates
            if (!existingService.RowVersion.SequenceEqual(
                    request.RowVersion!))
            {
                AddAudit(AuditOutcome.Failed, existingService, true);

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return new(SaveClinicServiceStatus.Conflict);
            }

            service = existingService;
        }
        else
        {
            service = new ClinicService
            {
                Id = Guid.NewGuid(),
                OrganizationId = request.OrganizationId,
                BranchId = request.BranchId,
                IsActive = true,
                CreatedTime = DateTime.UtcNow,
                CreatedBy = actorId.ToString()
            };

            _context.ClinicServices.Add(service);
        }

        // Identify publication changes for auditing
        if (service.IsPublished != request.IsPublished.Value)
        {
            action = request.IsPublished.Value
                ? "ClinicServicePublish"
                : "ClinicServiceUnpublish";
        }

        service.Name = name;
        service.DepartmentId = request.DepartmentId;
        service.IsPublished = request.IsPublished.Value;

        await _context.SaveChangesAsync(cancellationToken);

        // Persist the mutation and audit evidence together
        AddAudit(AuditOutcome.Succeeded, service, true);

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new(
            SaveClinicServiceStatus.Saved,
            new ClinicServiceResponse(
                service.Id,
                service.OrganizationId,
                service.BranchId,
                service.DepartmentId,
                service.Name,
                service.IsPublished,
                service.RowVersion));

        void AddAudit(
            AuditOutcome outcome,
            ClinicService? resource,
            bool scopeVerified)
        {
            _context.SecurityAuditEvents.Add(
                new SecurityAuditEvent
                {
                    OccurredAtUtc = DateTimeOffset.UtcNow,
                    ActorIdentityUserId = actorId,
                    OrganizationId = scopeVerified
                        ? request.OrganizationId
                        : null,
                    BranchId = scopeVerified
                        ? request.BranchId
                        : null,
                    Action = action,
                    ResourceType = "ClinicService",
                    ResourceId = resource?.Id ?? request.ServiceId,
                    ResourceVersion = resource?.RowVersion,
                    Outcome = outcome,
                    CorrelationId = correlationId
                });
        }
    }
}