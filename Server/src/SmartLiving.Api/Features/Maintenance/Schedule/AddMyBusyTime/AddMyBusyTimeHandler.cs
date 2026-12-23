using System.Globalization;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>A whole day is sent as midnight to midnight (Vietnam time). <see cref="Note"/> is only shown to the technician.</summary>
public sealed record AddBusyTimeRequest(DateTimeOffset? Start, DateTimeOffset? End, string? Note);

public sealed class AddMyBusyTimeHandler(
    ITechnicianBusyTimeRepository busyTimes,
    IMaintenanceAssignmentRepository assignmentRepository,
    TechnicianScheduleService schedule,
    MaintenanceWorkflowService workflow)
{
    public static readonly TimeSpan MinLength = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan MaxLength = TimeSpan.FromDays(31);
    public static readonly TimeSpan MaxAhead = TimeSpan.FromDays(180);

    /// <summary>
    /// Work already accepted keeps its appointment, so the technician has to settle it with the owner first. Bookings still
    /// waiting to be accepted are only marked "Trùng lịch", and their owners are told to choose another technician or time.
    /// </summary>
    /// <exception cref="BusinessException">
    /// MSG02/MSG03 missing or invalid range, BUSY_TIME_OVERLAP with another busy time, BUSY_TIME_HAS_APPOINTMENT with accepted work.
    /// </exception>
    public async Task<MyBusyTimeResponse> HandleAsync(Actor actor, AddBusyTimeRequest request, CancellationToken cancellationToken)
    {
        var start = Required(request.Start, "start");
        var end = Required(request.End, "end");
        var now = workflow.Now;
        if (end <= start)
        {
            throw Invalid("Giờ kết thúc phải sau giờ bắt đầu.", "end");
        }
        if (end <= now)
        {
            throw Invalid("Khoảng thời gian này đã qua. Vui lòng chọn thời gian sắp tới.", "end");
        }
        if (end - start < MinLength || end - start > MaxLength)
        {
            throw Invalid("Mỗi lịch bận dài từ 30 phút đến 31 ngày.", "end");
        }
        if (start > now + MaxAhead)
        {
            throw Invalid("Chỉ khai lịch bận trong vòng 180 ngày tới.", "start");
        }
        var note = MaintenanceRules.Optional(request.Note, "note", 200);

        TechnicianBusyTime entity;
        // Same lock as assigning and accepting, so no appointment slips in between the check and the save.
        using (await TechnicianScheduleService.LockAsync(actor.UserId, cancellationToken))
        {
            if ((await busyTimes.ListOverlappingAsync(actor.UserId, start, end, cancellationToken)).Count > 0)
            {
                throw new BusinessException(ErrorKind.Conflict, "BUSY_TIME_OVERLAP",
                    "Khoảng thời gian này trùng với lịch bận bạn đã khai. Hãy xoá lịch cũ hoặc chọn giờ khác.", "start");
            }
            var taken = await assignmentRepository.ListTakenAppointmentsAsync(actor.UserId, start, end, null, cancellationToken);
            if (taken.Count > 0)
            {
                var at = taken[0].Start.AddHours(7).ToString("HH:mm dd/MM/yyyy", CultureInfo.InvariantCulture);
                throw new BusinessException(ErrorKind.Conflict, "BUSY_TIME_HAS_APPOINTMENT",
                    $"Bạn đã nhận việc hẹn lúc {at}. Hãy liên hệ chủ nhà để đổi lịch trước khi khai bận.", "start");
            }
            entity = new TechnicianBusyTime(Guid.NewGuid(), actor.UserId, start, end, note, now);
            await busyTimes.AddAsync(entity, cancellationToken);
            await workflow.SaveAsync(cancellationToken);
        }

        await schedule.NotifyBusyAsync(entity, cancellationToken);
        return MyBusyTimeResponse.Of(entity);
    }

    private static DateTime Required(DateTimeOffset? value, string field) =>
        value?.UtcDateTime ?? throw new BusinessException(ErrorKind.Validation, "MSG02", "Vui lòng chọn thời gian bận.", field);

    private static BusinessException Invalid(string message, string field) => new(ErrorKind.Validation, "MSG03", message, field);
}
