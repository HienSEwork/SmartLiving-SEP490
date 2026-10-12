using System.Globalization;
using AutoMapper;
using SmartLiving.BLL.Constants;
using SmartLiving.BLL.DTOs.Maintenance;
using SmartLiving.BLL.Exceptions;
using SmartLiving.BLL.Services.Interfaces;
using SmartLiving.DAL.Models;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.BLL.Services.Implementations;

/// <summary>FE-13 Maintenance History Management (UC-60 … UC-64).</summary>
public sealed class MaintenanceHistoryService(
    IMaintenanceRequestRepository requestRepository,
    IMaintenanceEventRepository eventRepository,
    INotificationRepository notificationRepository,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    IMaintenanceAssignmentRepository assignmentRepository,
    IMaintenanceAssessmentRepository assessmentRepository,
    ITechnicianRepository technicianRepository,
    IRoomRepository roomRepository,
    IMiniHouseRepository miniHouseRepository,
    IMaintenanceService maintenanceService,
    IMapper mapper)
    : MaintenanceServiceBase(requestRepository, eventRepository, notificationRepository, unitOfWork, clock), IMaintenanceHistoryService
{
    private const decimal MaxAmount = 1_000_000_000_000m;

    // ---------------------------------------------------------------- UC-60 View Maintenance History
    public async Task<IReadOnlyList<MaintenanceHistoryItemResponse>> ListAsync(MaintenanceActor actor,
        MaintenanceHistoryQuery query, CancellationToken cancellationToken)
    {
        var status = OneOf(query.Status, MaintenanceRequestStatus.All, "status");
        if (query.From is { } from && query.To is { } to && from > to)
        {
            throw Invalid("to");
        }
        var filter = new MaintenanceRequestFilter
        {
            OwnerId = actor.Role == AppRoles.Admin ? null : actor.UserId,
            MiniHouseId = query.MiniHouseId,
            RoomId = query.RoomId,
            TechnicianId = query.TechnicianId,
            Statuses = status is null ? null : [status],
            CreatedFrom = query.From?.ToDateTime(TimeOnly.MinValue),
            CreatedBefore = query.To?.AddDays(1).ToDateTime(TimeOnly.MinValue),
        };
        return mapper.Map<List<MaintenanceHistoryItemResponse>>(await Requests.SearchAsync(filter, cancellationToken));
    }

    // ---------------------------------------------------------------- UC-61 View Maintenance Record Details
    public Task<MaintenanceRequestDetailResponse> GetRecordAsync(MaintenanceActor actor, Guid id, CancellationToken cancellationToken) =>
        maintenanceService.GetDetailAsync(actor, id, cancellationToken);

    // ---------------------------------------------------------------- UC-62 View Room and Equipment Maintenance History
    public async Task<IReadOnlyList<MaintenanceHistoryItemResponse>> ListForRoomAsync(MaintenanceActor actor, Guid roomId,
        string? category, CancellationToken cancellationToken)
    {
        var room = await roomRepository.GetByIdAsync(roomId, cancellationToken) ?? throw BusinessException.NotFound("room");
        if (actor.Role != AppRoles.Admin)
        {
            var house = await miniHouseRepository.GetByIdAsync(room.MiniHouseId, cancellationToken);
            if (house is null || house.OwnerId != actor.UserId)
            {
                throw BusinessException.NotFound("room");
            }
        }
        var filter = new MaintenanceRequestFilter { RoomId = roomId, Category = Optional(category, "category", 50) };
        return mapper.Map<List<MaintenanceHistoryItemResponse>>(await Requests.SearchAsync(filter, cancellationToken));
    }

    // ---------------------------------------------------------------- UC-63 View My Maintenance History
    public async Task<IReadOnlyList<MaintenanceHistoryItemResponse>> ListMineAsync(MaintenanceActor actor,
        CancellationToken cancellationToken)
    {
        if (actor.Role != AppRoles.Technician)
        {
            var own = await Requests.SearchAsync(new MaintenanceRequestFilter { ResidentUserId = actor.UserId }, cancellationToken);
            return mapper.Map<List<MaintenanceHistoryItemResponse>>(own);
        }

        var technician = await technicianRepository.GetByUserIdAsync(actor.UserId, cancellationToken);
        if (technician is null)
        {
            return [];
        }
        var items = mapper.Map<List<MaintenanceHistoryItemResponse>>(
            await Requests.SearchAsync(new MaintenanceRequestFilter { TechnicianId = technician.Id }, cancellationToken));

        // A technician sees the outcome of their own work only, not the later work of whoever replaced them.
        var result = new List<MaintenanceHistoryItemResponse>(items.Count);
        foreach (var item in items)
        {
            var own = (await assignmentRepository.ListForRequestAsync(item.Id, cancellationToken))
                .LastOrDefault(a => a.TechnicianId == technician.Id);
            result.Add(own is null || item.TechnicianId == own.TechnicianId
                ? item
                : item with
                {
                    TechnicianId = own.TechnicianId, TechnicianName = own.TechnicianName, TaskProgress = own.TaskProgress,
                    Result = own.Result, FailureReason = own.FailureReason,
                });
        }
        return result;
    }

    // ---------------------------------------------------------------- UC-64 Record Maintenance Assessment
    public async Task<MaintenanceRequestDetailResponse> RecordAssessmentAsync(MaintenanceActor actor, Guid id,
        RecordAssessmentRequest request, CancellationToken cancellationToken)
    {
        var scope = await GetScopeAsync(id, cancellationToken);
        if (!IsOwnerOf(scope, actor))
        {
            throw BusinessException.NotFound("maintenance request");
        }
        var costParty = OneOf(request.CostParty, [CostParty.Owner, CostParty.Resident, CostParty.Shared], "costParty")
                        ?? throw new BusinessException(ErrorKind.Validation, "MSG02", Msg02("cost responsibility"), "costParty");
        if (request.Amount is < 0 or > MaxAmount)
        {
            throw Invalid("amount");
        }
        var note = Optional(request.Note, "note", 300);

        var entity = await GetRequestAsync(id, cancellationToken);
        if (entity.Status != MaintenanceRequestStatus.Completed)
        {
            throw InvalidStatus("assessed", entity.Status);
        }
        if (await assessmentRepository.AnyAsync(a => a.RequestId == id, cancellationToken))     // BR-37
        {
            throw new BusinessException(ErrorKind.Conflict, "MSG04", Msg04);
        }

        // Without an amount, the cost reported by the technician of the completed assignment is used.
        var total = request.Amount ?? await ReportedCostAsync(id, cancellationToken);
        var residentShare = costParty switch
        {
            CostParty.Owner => 0m,
            CostParty.Resident => total,
            _ => SharedPart(request.ResidentShare, total),
        };

        var assessment = new MaintenanceAssessment(Guid.NewGuid(), id, costParty, total, residentShare, note, actor.UserId, Now);
        await assessmentRepository.AddAsync(assessment, cancellationToken);
        var from = entity.Status;
        entity.Close(Now);
        var summary = string.Create(CultureInfo.InvariantCulture,
            $"{costParty}: tổng {total:0.##}, cư dân chịu {residentShare:0.##}");
        await AddEventAsync(entity, null, MaintenanceEventAction.Assessed, from, note is null ? summary : $"{summary}. {note}",
            actor.UserId, cancellationToken);
        if (residentShare > 0)
        {
            await NotifyAsync(scope.ResidentUserId, "Chi phí sửa chữa",
                string.Create(CultureInfo.InvariantCulture,
                    $"{entity.RequestNo} - {entity.Title}: bạn chịu {residentShare:#,0} đ, sẽ được cộng vào kỳ thanh toán."),
                entity.Id, cancellationToken);
        }
        await SaveAsync(cancellationToken);

        return await maintenanceService.GetDetailAsync(actor, id, cancellationToken);
    }

    private async Task<decimal> ReportedCostAsync(Guid requestId, CancellationToken cancellationToken)
    {
        var completed = (await assignmentRepository.ListForRequestAsync(requestId, cancellationToken))
            .LastOrDefault(a => a.Status == AssignmentStatus.Completed);
        return (completed?.MaterialCost ?? 0) + (completed?.LaborCost ?? 0);
    }

    /// <summary>Shared cost: the resident pays part of a non-zero total, never all of it.</summary>
    private static decimal SharedPart(decimal? residentShare, decimal total)
    {
        if (residentShare is null)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", Msg02("resident share"), "residentShare");
        }
        if (total <= 0)
        {
            throw Invalid("amount");
        }
        return residentShare is > 0 && residentShare < total ? residentShare.Value : throw Invalid("residentShare");
    }
}
