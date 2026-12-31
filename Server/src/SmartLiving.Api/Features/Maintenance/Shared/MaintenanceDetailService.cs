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
        var (scope, assignments, view) = await EnsureVisibleAsync(actor, id, cancellationToken);

        var request = (await requestRepository.FindAsync(r => r.Id == id, cancellationToken))[0];
        var attachments = mapper.Map<List<MaintenanceAttachmentResponse>>(
            (await attachmentRepository.FindAsync(a => a.RequestId == id, cancellationToken)).OrderBy(a => a.UploadedAt));
        var diagnosis = (await aiDiagnosisRepository.FindAsync(d => d.RequestId == id, cancellationToken))
            .OrderByDescending(d => d.CreatedAt).FirstOrDefault();
        var assessment = await assessmentRepository.FindAsync(a => a.RequestId == id, cancellationToken) is [var assessed, ..] ? assessed : null;
        var events = await eventRepository.ListForRequestAsync(id, cancellationToken);
        var quoteRows = await quoteRepository.ListForRequestAsync(id, cancellationToken);
        // BR-36: a technician sees their own work, not the prices of others nor what happened after they were replaced.
        if (view is not null)
        {
            assignments = assignments.Where(a => view.SeesAssignment(a.Id))
                .Select(a => view.IsMine(a.Id) ? a : a with
                {
                    CostLimit = null, MaterialCost = null, LaborCost = null, TechnicianPhone = string.Empty,
                }).ToList();
            events = events.Where(view.SeesEvent).ToList();
            quoteRows = quoteRows.Where(q => view.IsMine(q.AssignmentId)).ToList();
            assessment = view.IsReplaced ? null : assessment;
            var seen = events.Select(e => e.Id).ToHashSet();
            attachments = attachments.Where(a => a.EventId is null || seen.Contains(a.EventId.Value)).ToList();
        }

        // The price agreed between owner and technician (quotes, cost limit) is not shown to the resident.
        var isResident = actor.Role == AppRoles.Resident;
        // "Trùng lịch" is for the owner and the technician: the booking clashes with work the technician already accepted.
        var clash = !isResident && (await schedule.FindClashesAsync([id], cancellationToken)).Contains(id);
        var assignmentDtos = mapper.Map<List<MaintenanceAssignmentResponse>>(assignments)
            .Select(a => isResident ? a with { CostLimit = null } : a)
            .Select(a =>
            {
                var price = QuoteService.LatestApproved(quoteRows, a.Id);
                return a with
                {
                    VisitPurpose = MaintenanceVisit.PurposeOf(a.QuoteRequired, a.TaskProgress, a.ScheduledAt, price),
                    NeedsRepairDate = MaintenanceVisit.NeedsRepairDate(a.TaskProgress, a.ScheduledAt, price),
                };
            })
            .Select(a => clash && a.Status == AssignmentStatus.Active ? a with { ScheduleConflict = true } : a)
            .ToList();
        // BR-38: the resident sees the quotes they were asked to pay part of, without the owner's decision note.
        var quotes = mapper.Map<List<MaintenanceQuoteResponse>>(quoteRows);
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
        var payerChanged = actor.Role is AppRoles.Owner or AppRoles.Admin
            && assignments.LastOrDefault(a => a.Status == AssignmentStatus.Completed) is { } completed
            && MaintenanceRules.IsPayerChanged(scope, MaintenanceWorkflowService.CostAgreedBy(events, completed.Id));
        var editable = MaintenanceRules.IsResidentOf(scope, actor) && request.Status == MaintenanceRequestStatus.Pending;
        return new MaintenanceRequestDetailResponse(
            request.Id, request.RequestNo, request.Category, request.Title, request.Description, request.Priority,
            request.Status, request.PreferredTime, request.CancelReason, request.CreatedAt, request.UpdatedAt,
            request.CompletedAt, request.ClosedAt,
            new MaintenanceLocationResponse(scope.MiniHouseId, scope.MiniHouseName, scope.RoomId, scope.RoomCode),
            new MaintenanceResidentResponse(scope.ResidentId, scope.ResidentName,
                actor.Role is AppRoles.Owner or AppRoles.Admin ? scope.ResidentPhone : null),
            attachments.Where(a => a.EventId is null).ToList(),
            diagnosis is null ? null : mapper.Map<AiDiagnosisSummaryResponse>(diagnosis),
            assignmentDtos.LastOrDefault(a => a.Status == AssignmentStatus.Active),
            assignmentDtos,
            ToTimeline(isResident ? events.Where(e => !MaintenanceEventAction.IsQuote(e.Action)).ToList() : events, attachments),
            assessment is null ? null : mapper.Map<MaintenanceAssessmentResponse>(assessment),
            editable, editable, quotes,
            editable && !events.Any(e => e.Action == MaintenanceEventAction.PriorityChanged),
            actor.Role == AppRoles.Owner ? null : new MaintenanceOwnerResponse(scope.OwnerName, scope.OwnerPhone),
            MaintenanceRules.IsCostAnswererOf(scope, actor), scope.PayerContractId is null ? null : scope.PayerName,
            payerChanged);
    }

    /// <summary>
    /// BR-05: the request and its assignments when <paramref name="actor"/> may see it (admin, owner of the Mini-House,
    /// reporting resident, the room head who answers its cost, or a technician who was assigned to it); otherwise NOT_FOUND
    /// so its existence is not revealed.
    /// </summary>
    private async Task<(MaintenanceRequestScope Scope, IReadOnlyList<MaintenanceAssignmentRow> Assignments, TechnicianRequestView? View)>
        EnsureVisibleAsync(Actor actor, Guid id, CancellationToken cancellationToken)
    {
        var scope = await workflow.GetScopeAsync(id, cancellationToken);
        var assignments = await assignmentRepository.ListForRequestAsync(id, cancellationToken);
        if (actor.Role == AppRoles.Technician)
        {
            var mine = (await technicianRepository.ListByUserIdAsync(actor.UserId, cancellationToken)).Select(t => t.Id).ToHashSet();
            return assignments.Any(a => mine.Contains(a.TechnicianId))
                ? (scope, assignments, new TechnicianRequestView(assignments, mine))
                : throw BusinessException.NotFound("maintenance request");
        }
        return CanView(scope, actor) ? (scope, assignments, null) : throw BusinessException.NotFound("maintenance request");
    }

    /// <summary>A photo of the request the caller may see: the same ones as in the details.</summary>
    public async Task<MaintenanceAttachment> GetVisibleAttachmentAsync(Actor actor, Guid id, Guid attachmentId,
        CancellationToken cancellationToken)
    {
        var (_, _, view) = await EnsureVisibleAsync(actor, id, cancellationToken);
        var attachment = await attachmentRepository.FindAsync(a => a.Id == attachmentId && a.RequestId == id, cancellationToken)
            is [var found, ..] ? found : throw BusinessException.NotFound("image");
        if (view is not null && attachment.EventId is { } eventId
            && !(await eventRepository.ListForRequestAsync(id, cancellationToken)).Any(e => e.Id == eventId && view.SeesEvent(e)))
        {
            throw BusinessException.NotFound("image");
        }
        return attachment;
    }

    /// <summary>The owner corrected the priority: it is theirs from then on and the resident cannot change it back.</summary>
    public Task<bool> IsPrioritySetByOwnerAsync(Guid id, CancellationToken cancellationToken) =>
        eventRepository.AnyAsync(e => e.RequestId == id && e.Action == MaintenanceEventAction.PriorityChanged, cancellationToken);

    private static bool CanView(MaintenanceRequestScope scope, Actor actor) => actor.Role switch
    {
        AppRoles.Admin => true,
        AppRoles.Owner => MaintenanceRules.IsOwnerOf(scope, actor),
        AppRoles.Resident => MaintenanceRules.CanResidentSee(scope, actor),
        _ => false,
    };

    private static List<MaintenanceEventResponse> ToTimeline(IReadOnlyList<MaintenanceEventRow> events,
        IReadOnlyList<MaintenanceAttachmentResponse> attachments)
    {
        var byEvent = attachments.Where(a => a.EventId is not null).ToLookup(a => a.EventId!.Value);
        return events.Select(e => new MaintenanceEventResponse(e.Id, e.AssignmentId, e.Action, e.FromStatus, e.ToStatus,
                e.Note, e.ActorUserId, e.ActorName, e.ActorRole, e.CreatedAt, byEvent[e.Id].ToList()))
            .ToList();
    }
}
