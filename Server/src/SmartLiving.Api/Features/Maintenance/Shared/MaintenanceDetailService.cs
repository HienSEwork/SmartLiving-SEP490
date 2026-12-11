using AutoMapper;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>Full request details (UC-47, UC-61), returned by every use case that changes a request.</summary>
public sealed class MaintenanceDetailService(
    IMaintenanceRequestRepository requestRepository,
    IMaintenanceEventRepository eventRepository,
    IMaintenanceAssignmentRepository assignmentRepository,
    IMaintenanceAttachmentRepository attachmentRepository,
    IMaintenanceAssessmentRepository assessmentRepository,
    IAiDiagnosisRepository aiDiagnosisRepository,
    IMaintenanceQuoteRepository quoteRepository,
    ITechnicianRepository technicianRepository,
    TechnicianScheduleService schedule,
    MaintenanceWorkflowService workflow,
    IMapper mapper)
{
    public async Task<MaintenanceRequestDetailResponse> GetAsync(Actor actor, Guid id, CancellationToken cancellationToken)
    {
        var (scope, assignments) = await EnsureVisibleAsync(actor, id, cancellationToken);

        var request = (await requestRepository.FindAsync(r => r.Id == id, cancellationToken))[0];
        var attachments = mapper.Map<List<MaintenanceAttachmentResponse>>(
            (await attachmentRepository.FindAsync(a => a.RequestId == id, cancellationToken)).OrderBy(a => a.UploadedAt));
        var diagnosis = (await aiDiagnosisRepository.FindAsync(d => d.RequestId == id, cancellationToken))
            .OrderByDescending(d => d.CreatedAt).FirstOrDefault();
        var assessment = await assessmentRepository.FindAsync(a => a.RequestId == id, cancellationToken) is [var assessed, ..] ? assessed : null;
        var events = await eventRepository.ListForRequestAsync(id, cancellationToken);

        // The price agreed between owner and technician (quotes, cost limit) is not shown to the resident.
        var isResident = actor.Role == AppRoles.Resident;
        // "Trùng lịch" is for the owner and the technician: the booking clashes with work the technician already accepted.
        var clash = !isResident && (await schedule.FindClashesAsync([id], cancellationToken)).Contains(id);
        var assignmentDtos = mapper.Map<List<MaintenanceAssignmentResponse>>(assignments)
            .Select(a => isResident ? a with { CostLimit = null } : a)
            .Select(a => clash && a.Status == AssignmentStatus.Active ? a with { ScheduleConflict = true } : a)
            .ToList();
        // BR-38: the resident sees the quotes they were asked to pay part of, without the owner's decision note.
        var quotes = mapper.Map<List<MaintenanceQuoteResponse>>(await quoteRepository.ListForRequestAsync(id, cancellationToken));
        if (isResident)
        {
            // Only the latest approved quote of each assignment is in force; an unanswered one lapses with its assignment.
            var active = assignments.Where(a => a.Status == AssignmentStatus.Active).Select(a => a.Id).ToHashSet();
            quotes = quotes.Where(q => q.Status == QuoteStatus.Approved)
                .GroupBy(q => q.AssignmentId)
                .Select(g => g.OrderBy(q => q.DecidedAt).Last())
                .Where(q => q.ResidentConsent != ResidentConsent.NotNeeded
                            && (active.Contains(q.AssignmentId) || !ResidentConsent.BlocksWork(q.ResidentConsent)))
                .OrderBy(q => q.SubmittedAt)
                .Select(q => q with { DecisionNote = null })
                .ToList();
        }
        var editable = MaintenanceRules.IsResidentOf(scope, actor) && request.Status == MaintenanceRequestStatus.Pending;
        return new MaintenanceRequestDetailResponse(
            request.Id, request.RequestNo, request.Category, request.Title, request.Description, request.Priority,
            request.Status, request.PreferredTime, request.CancelReason, request.CreatedAt, request.UpdatedAt,
            request.CompletedAt, request.ClosedAt,
            new MaintenanceLocationResponse(scope.MiniHouseId, scope.MiniHouseName, scope.RoomId, scope.RoomCode),
            new MaintenanceResidentResponse(scope.ResidentId, scope.ResidentName),
            attachments.Where(a => a.EventId is null).ToList(),
            diagnosis is null ? null : mapper.Map<AiDiagnosisSummaryResponse>(diagnosis),
            assignmentDtos.LastOrDefault(a => a.Status == AssignmentStatus.Active),
            assignmentDtos,
            ToTimeline(isResident ? events.Where(e => !MaintenanceEventAction.IsQuote(e.Action)).ToList() : events, attachments),
            assessment is null ? null : mapper.Map<MaintenanceAssessmentResponse>(assessment),
            editable, editable, quotes);
    }

    /// <summary>
    /// BR-05: the request and its assignments when <paramref name="actor"/> may see it (admin, owner of the Mini-House,
    /// reporting resident, or a technician who was assigned to it); otherwise NOT_FOUND so its existence is not revealed.
    /// </summary>
    public async Task<(MaintenanceRequestScope Scope, IReadOnlyList<MaintenanceAssignmentRow> Assignments)> EnsureVisibleAsync(
        Actor actor, Guid id, CancellationToken cancellationToken)
    {
        var scope = await workflow.GetScopeAsync(id, cancellationToken);
        var assignments = await assignmentRepository.ListForRequestAsync(id, cancellationToken);
        if (!await CanViewAsync(scope, actor, assignments, cancellationToken))
        {
            throw BusinessException.NotFound("maintenance request");
        }
        return (scope, assignments);
    }

    private async Task<bool> CanViewAsync(MaintenanceRequestScope scope, Actor actor,
        IReadOnlyList<MaintenanceAssignmentRow> assignments, CancellationToken cancellationToken)
    {
        switch (actor.Role)
        {
            case AppRoles.Admin:
                return true;
            case AppRoles.Owner:
                return MaintenanceRules.IsOwnerOf(scope, actor);
            case AppRoles.Resident:
                return MaintenanceRules.IsResidentOf(scope, actor);
            case AppRoles.Technician:
                var mine = (await technicianRepository.ListByUserIdAsync(actor.UserId, cancellationToken)).Select(t => t.Id).ToHashSet();
                return assignments.Any(a => mine.Contains(a.TechnicianId));
            default:
                return false;
        }
    }

    private static List<MaintenanceEventResponse> ToTimeline(IReadOnlyList<MaintenanceEventRow> events,
        IReadOnlyList<MaintenanceAttachmentResponse> attachments)
    {
        var byEvent = attachments.Where(a => a.EventId is not null).ToLookup(a => a.EventId!.Value);
        return events.Select(e => new MaintenanceEventResponse(e.Id, e.AssignmentId, e.Action, e.FromStatus, e.ToStatus,
                e.Note, e.ActorUserId, e.ActorName, e.ActorRole, e.CreatedAt, byEvent[e.Id].ToList()))
            .ToList();
    }
}
