using System.Globalization;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

public sealed class SubmitMaintenanceRequestHandler(
    IMaintenanceRequestRepository requestRepository,
    IAiDiagnosisRepository aiDiagnosisRepository,
    IResidentRepository residentRepository,
    IOccupancyRepository occupancyRepository,
    IRoomRepository roomRepository,
    IMiniHouseRepository miniHouseRepository,
    MaintenanceWorkflowService workflow,
    MaintenanceDetailService details)
{
    /// <summary>
    /// Taking the next number and saving the request happen one at a time, so two residents reporting at the same moment
    /// never get the same number. The lock lives in this API process, which matches the single API instance deployed.
    /// </summary>
    private static readonly SemaphoreSlim NumberGate = new(1, 1);

    /// <exception cref="BusinessException">MSG02/MSG03 invalid input, ROOM_NOT_OCCUPIED (403), NOT_FOUND diagnosis, MSG04 diagnosis already linked.</exception>
    public async Task<MaintenanceRequestDetailResponse> HandleAsync(Actor actor, CreateMaintenanceRequest request,
        IReadOnlyList<UploadedFile> images, CancellationToken cancellationToken)
    {
        var category = MaintenanceRules.Required(request.Category, "category", "category", 50);
        var title = MaintenanceRules.Required(request.Title, "title", "title", 200);
        var description = MaintenanceRules.Required(request.Description, "description", "description", 2000);
        var priority = MaintenanceRules.OneOf(request.Priority, MaintenancePriority.Choices, "priority") ?? MaintenancePriority.Medium;
        var now = workflow.Now;
        if (request.PreferredTime is { } preferred && preferred <= now)
        {
            throw MaintenanceRules.Invalid("preferredTime");
        }
        MaintenanceRules.ValidateImages(images, "images");

        // BR-31: only a room the resident currently occupies.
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
                throw new BusinessException(ErrorKind.Conflict, "MSG04", MaintenanceRules.Msg04, "aiDiagnosisId");
            }
        }

        var requestId = Guid.NewGuid();
        await workflow.StoreImagesAsync(images, requestId, AttachmentStage.Report, actor.UserId, null, cancellationToken);
        diagnosis?.LinkRequest(requestId);
        MaintenanceRequest entity;
        bool alert;
        await NumberGate.WaitAsync(cancellationToken);
        try
        {
            entity = new MaintenanceRequest(requestId, await NextRequestNoAsync(now, cancellationToken), room.Id,
                occupancy.ResidentId, category, title, description, priority, request.PreferredTime, now);
            alert = entity.TakeUrgentAlert();
            await requestRepository.AddAsync(entity, cancellationToken);
            await workflow.AddEventAsync(entity, null, MaintenanceEventAction.Created, null, null, actor.UserId, cancellationToken);
            await workflow.SaveAsync(cancellationToken);
        }
        finally
        {
            NumberGate.Release();
        }

        // CR12: the request is committed first; a notification failure is only logged.
        await workflow.DeliverAsync(entity.Id,
            [new(house.OwnerId, "Yêu cầu sửa chữa mới", $"{entity.RequestNo} - {entity.Title}, phòng {room.RoomCode}.")],
            cancellationToken);
        if (alert)
        {
            await workflow.AlertUrgentAsync(entity, house.Name, room.RoomCode, cancellationToken);
        }

        return await details.GetAsync(actor, entity.Id, cancellationToken);
    }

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
            _ => throw new BusinessException(ErrorKind.Validation, "MSG02", MaintenanceRules.Msg02("room"), "roomId"),
        };
    }

    /// <summary>Next number of the year: YC-2026-0001, YC-2026-0002, …</summary>
    private async Task<string> NextRequestNoAsync(DateTime now, CancellationToken cancellationToken)
    {
        var prefix = $"YC-{now.Year.ToString(CultureInfo.InvariantCulture)}-";
        var last = await requestRepository.GetLastRequestNoAsync(prefix, cancellationToken);
        var next = last is not null && int.TryParse(last.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var n)
            ? n + 1
            : 1;
        return prefix + next.ToString("D4", CultureInfo.InvariantCulture);
    }

    private static BusinessException RoomNotOccupied() =>
        new(ErrorKind.Forbidden, "ROOM_NOT_OCCUPIED", "You can only report issues for a room you currently occupy.", "roomId");
}
