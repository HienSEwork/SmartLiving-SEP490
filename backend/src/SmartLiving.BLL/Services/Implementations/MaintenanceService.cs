using System.Globalization;
using AutoMapper;
using SmartLiving.BLL.Constants;
using SmartLiving.BLL.DTOs.Maintenance;
using SmartLiving.BLL.Exceptions;
using SmartLiving.BLL.Integrations.Storage;
using SmartLiving.BLL.Services.Interfaces;
using SmartLiving.DAL.Models;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.BLL.Services.Implementations;

/// <summary>FE-10 Maintenance Request Management (UC-45 … UC-49) and the shared request details (UC-47, UC-61).</summary>
public sealed class MaintenanceService(
    IMaintenanceRequestRepository requestRepository,
    IMaintenanceEventRepository eventRepository,
    INotificationRepository notificationRepository,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    IMaintenanceAssignmentRepository assignmentRepository,
    IMaintenanceAttachmentRepository attachmentRepository,
    IMaintenanceAssessmentRepository assessmentRepository,
    IAiDiagnosisRepository aiDiagnosisRepository,
    IResidentRepository residentRepository,
    IOccupancyRepository occupancyRepository,
    IRoomRepository roomRepository,
    IMiniHouseRepository miniHouseRepository,
    ITechnicianRepository technicianRepository,
    IFileStorage fileStorage,
    IMapper mapper)
    : MaintenanceServiceBase(requestRepository, eventRepository, notificationRepository, unitOfWork, clock), IMaintenanceService
{
    // ---------------------------------------------------------------- UC-45 Create Maintenance Request
    public async Task<MaintenanceRequestDetailResponse> CreateAsync(MaintenanceActor actor, CreateMaintenanceRequest request,
        IReadOnlyList<UploadedFile> images, CancellationToken cancellationToken)
    {
        var category = Required(request.Category, "category", "category", 50);
        var title = Required(request.Title, "title", "title", 200);
        var description = Required(request.Description, "description", "description", 2000);
        var priority = OneOf(request.Priority, MaintenancePriority.All, "priority") ?? MaintenancePriority.Medium;
        var now = Now;
        if (request.PreferredTime is { } preferred && preferred <= now)
        {
            throw Invalid("preferredTime");
        }
        ValidateImages(images, "images");

        // BR-08: only a room the resident currently occupies.
        var occupancy = await ResolveOccupancyAsync(actor.UserId, request.RoomId, cancellationToken);
        var room = await roomRepository.GetByIdAsync(occupancy.RoomId, cancellationToken)
                   ?? throw BusinessException.NotFound("room");
        var house = await miniHouseRepository.GetByIdAsync(room.MiniHouseId, cancellationToken)
                    ?? throw BusinessException.NotFound("Mini-House");

        AiDiagnosis? diagnosis = null;
        if (request.AiDiagnosisId is { } diagnosisId)
        {
            diagnosis = await aiDiagnosisRepository.GetByIdAsync(diagnosisId, cancellationToken);
            if (diagnosis is null || diagnosis.ResidentId != occupancy.ResidentId || diagnosis.RoomId != room.Id)
            {
                throw BusinessException.NotFound("AI diagnosis");
            }
            if (diagnosis.RequestId is not null)
            {
                throw new BusinessException(ErrorKind.Conflict, "MSG04", Msg04, "aiDiagnosisId");
            }
        }

        var entity = new MaintenanceRequest(Guid.NewGuid(), await NextRequestNoAsync(now, cancellationToken), room.Id,
            occupancy.ResidentId, category, title, description, priority, request.PreferredTime, now);
        await Requests.AddAsync(entity, cancellationToken);
        await AddEventAsync(entity, null, MaintenanceEventAction.Created, null, null, actor.UserId, cancellationToken);
        await StoreImagesAsync(fileStorage, attachmentRepository, images, entity.Id, AttachmentStage.Report, actor.UserId,
            null, cancellationToken);
        diagnosis?.LinkRequest(entity.Id);
        await NotifyAsync(house.OwnerId, "Yêu cầu sửa chữa mới",
            $"{entity.RequestNo} - {entity.Title}, phòng {room.RoomCode}.", entity.Id, cancellationToken);
        await SaveAsync(cancellationToken);

        return await GetDetailAsync(actor, entity.Id, cancellationToken);
    }

    // ---------------------------------------------------------------- UC-46 View Maintenance Requests
    public async Task<IReadOnlyList<MaintenanceRequestSummaryResponse>> ListAsync(MaintenanceActor actor,
        MaintenanceRequestQuery query, CancellationToken cancellationToken)
    {
        var status = OneOf(query.Status, MaintenanceRequestStatus.All, "status");
        var filter = new MaintenanceRequestFilter
        {
            Statuses = status is null ? null : [status],
            Priority = OneOf(query.Priority, MaintenancePriority.All, "priority"),
        };
        filter = actor.Role switch
        {
            AppRoles.Resident => filter with { ResidentUserId = actor.UserId },
            AppRoles.Owner => filter with { OwnerId = actor.UserId },
            AppRoles.Admin => filter,
            _ => throw Forbidden(),
        };
        var rows = await Requests.SearchAsync(filter, cancellationToken);
        return mapper.Map<List<MaintenanceRequestSummaryResponse>>(rows.OrderByDescending(r => r.UpdatedAt));
    }

    // ---------------------------------------------------------------- UC-47 / UC-61 details
    public async Task<MaintenanceRequestDetailResponse> GetDetailAsync(MaintenanceActor actor, Guid id, CancellationToken cancellationToken)
    {
        var scope = await GetScopeAsync(id, cancellationToken);
        var assignments = await assignmentRepository.ListForRequestAsync(id, cancellationToken);
        if (!await CanViewAsync(scope, actor, assignments, cancellationToken))
        {
            throw BusinessException.NotFound("maintenance request");
        }

        var request = (await Requests.FindAsync(r => r.Id == id, cancellationToken))[0];
        var attachments = mapper.Map<List<MaintenanceAttachmentResponse>>(
            (await attachmentRepository.FindAsync(a => a.RequestId == id, cancellationToken)).OrderBy(a => a.UploadedAt));
        var diagnosis = (await aiDiagnosisRepository.FindAsync(d => d.RequestId == id, cancellationToken))
            .OrderByDescending(d => d.CreatedAt).FirstOrDefault();
        var assessment = await assessmentRepository.FindAsync(a => a.RequestId == id, cancellationToken) is [var assessed, ..] ? assessed : null;
        var events = await Events.ListForRequestAsync(id, cancellationToken);

        var assignmentDtos = mapper.Map<List<MaintenanceAssignmentResponse>>(assignments);
        var editable = IsResidentOf(scope, actor) && request.Status == MaintenanceRequestStatus.Pending;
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
            ToTimeline(events, attachments),
            assessment is null ? null : mapper.Map<MaintenanceAssessmentResponse>(assessment),
            editable, editable);
    }

    // ---------------------------------------------------------------- UC-48 Update Maintenance Request
    public async Task<MaintenanceRequestDetailResponse> UpdateAsync(MaintenanceActor actor, Guid id, UpdateMaintenanceRequest request,
        CancellationToken cancellationToken)
    {
        var scope = await GetScopeAsync(id, cancellationToken);
        if (!IsResidentOf(scope, actor))
        {
            throw BusinessException.NotFound("maintenance request");
        }
        var category = Required(request.Category, "category", "category", 50);
        var title = Required(request.Title, "title", "title", 200);
        var description = Required(request.Description, "description", "description", 2000);
        var priority = OneOf(request.Priority, MaintenancePriority.All, "priority") ?? MaintenancePriority.Medium;
        var now = Now;
        if (request.PreferredTime is { } preferred && preferred <= now)
        {
            throw Invalid("preferredTime");
        }

        // BR-31: after assignment the content is locked; only technician notes can be added.
        var entity = await GetRequestAsync(id, cancellationToken);
        if (entity.Status != MaintenanceRequestStatus.Pending
            || await assignmentRepository.AnyAsync(a => a.RequestId == id && a.Status == AssignmentStatus.Active, cancellationToken))
        {
            throw new BusinessException(ErrorKind.Conflict, "REQUEST_LOCKED",
                "The request can only be edited while it is Pending and not yet assigned to a technician.");
        }

        entity.UpdateContent(category, title, description, priority, request.PreferredTime, now);
        await AddEventAsync(entity, null, MaintenanceEventAction.Updated, entity.Status, null, actor.UserId, cancellationToken);
        await SaveAsync(cancellationToken);
        return await GetDetailAsync(actor, id, cancellationToken);
    }

    // ---------------------------------------------------------------- UC-49 Cancel Maintenance Request
    public async Task<MaintenanceRequestDetailResponse> CancelAsync(MaintenanceActor actor, Guid id, CancelMaintenanceRequest request,
        CancellationToken cancellationToken)
    {
        var scope = await GetScopeAsync(id, cancellationToken);
        if (!IsResidentOf(scope, actor))
        {
            throw BusinessException.NotFound("maintenance request");
        }
        var reason = Optional(request.Reason, "reason", 300);

        var entity = await GetRequestAsync(id, cancellationToken);
        if (entity.Status != MaintenanceRequestStatus.Pending)
        {
            throw InvalidStatus("cancelled", entity.Status);
        }

        var from = entity.Status;
        entity.Cancel(reason, Now);
        await AddEventAsync(entity, null, MaintenanceEventAction.Cancelled, from, reason, actor.UserId, cancellationToken);
        await NotifyAsync(scope.OwnerId, "Yêu cầu sửa chữa đã hủy",
            $"{entity.RequestNo} - {entity.Title}, phòng {scope.RoomCode} đã được cư dân hủy.", entity.Id, cancellationToken);
        await SaveAsync(cancellationToken);
        return await GetDetailAsync(actor, id, cancellationToken);
    }

    // ---------------------------------------------------------------- helpers
    /// <summary>The active occupancy the request is filed against: the given room, or the only room the resident occupies.</summary>
    private async Task<Occupancy> ResolveOccupancyAsync(Guid userId, Guid? roomId, CancellationToken cancellationToken)
    {
        var residentIds = (await residentRepository.FindAsync(r => r.UserId == userId && r.Status == ActiveStatus.Active, cancellationToken))
            .Select(r => r.Id)
            .ToList();
        var occupancies = residentIds.Count == 0
            ? []
            : await occupancyRepository.FindAsync(o => residentIds.Contains(o.ResidentId) && o.Status == OccupancyStatus.Active, cancellationToken);

        if (roomId is { } id)
        {
            return occupancies.FirstOrDefault(o => o.RoomId == id) ?? throw RoomNotOccupied();
        }
        return occupancies.Count switch
        {
            0 => throw RoomNotOccupied(),
            1 => occupancies[0],
            _ => throw new BusinessException(ErrorKind.Validation, "MSG02", Msg02("room"), "roomId"),
        };
    }

    /// <summary>Next number of the year: YC-2026-0001, YC-2026-0002, …</summary>
    private async Task<string> NextRequestNoAsync(DateTime now, CancellationToken cancellationToken)
    {
        var prefix = $"YC-{now.Year.ToString(CultureInfo.InvariantCulture)}-";
        var last = await Requests.GetLastRequestNoAsync(prefix, cancellationToken);
        var next = last is not null && int.TryParse(last.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var n)
            ? n + 1
            : 1;
        return prefix + next.ToString("D4", CultureInfo.InvariantCulture);
    }

    private async Task<bool> CanViewAsync(MaintenanceRequestScope scope, MaintenanceActor actor,
        IReadOnlyList<MaintenanceAssignmentRow> assignments, CancellationToken cancellationToken)
    {
        switch (actor.Role)
        {
            case AppRoles.Admin:
                return true;
            case AppRoles.Owner:
                return IsOwnerOf(scope, actor);
            case AppRoles.Resident:
                return IsResidentOf(scope, actor);
            case AppRoles.Technician:
                var technician = await technicianRepository.GetByUserIdAsync(actor.UserId, cancellationToken);
                return technician is not null && assignments.Any(a => a.TechnicianId == technician.Id);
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

    private static BusinessException RoomNotOccupied() =>
        new(ErrorKind.Forbidden, "ROOM_NOT_OCCUPIED", "You can only report issues for a room you currently occupy.", "roomId");

    private static BusinessException Forbidden() =>
        new(ErrorKind.Forbidden, "FORBIDDEN", "You do not have permission to perform this action.");
}
