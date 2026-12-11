using System.Collections.Concurrent;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>A time the technician is already booked: from the appointment until the work and the rest after it end.</summary>
public sealed record TechnicianBusySlotResponse(DateTime Start, DateTime End);

/// <summary>
/// One technician login can work for several owners, so an appointment taken with one owner blocks that time for all of
/// them. Only work the technician has accepted (or started) counts. Each appointment takes <see cref="AppointmentLength"/>
/// of work plus <see cref="RestGap"/> to travel and rest, so two appointments must start <see cref="BookedSpan"/> apart.
/// Appointments start in working hours (Vietnam time); urgent requests may also start in the evening.
/// </summary>
public sealed partial class TechnicianScheduleService(
    IMaintenanceAssignmentRepository assignmentRepository,
    ITechnicianRepository technicianRepository,
    MaintenanceWorkflowService workflow,
    ILogger<TechnicianScheduleService> logger)
{
    public static readonly TimeSpan AppointmentLength = TimeSpan.FromHours(2);
    public static readonly TimeSpan RestGap = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan BookedSpan = AppointmentLength + RestGap;
    public static readonly TimeSpan FirstStart = new(7, 0, 0);
    public static readonly TimeSpan LastStart = new(19, 30, 0);
    /// <summary>Urgent requests only: evening appointments up to this start; nothing is booked during the night.</summary>
    public static readonly TimeSpan LastUrgentStart = new(21, 30, 0);
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);
    private static readonly TimeSpan MaxRange = TimeSpan.FromDays(31);

    /// <summary>
    /// SCHEDULE_OUTSIDE_HOURS unless the appointment starts between <see cref="FirstStart"/> and <see cref="LastStart"/>
    /// (Vietnam time), or until <see cref="LastUrgentStart"/> for an urgent request.
    /// </summary>
    public static void EnsureWorkingHours(DateTime? scheduledAt, string priority)
    {
        if (scheduledAt is not { } at)
        {
            return;
        }
        var time = (at + VietnamOffset).TimeOfDay;
        var last = priority == MaintenancePriority.Urgent ? LastUrgentStart : LastStart;
        if (time < FirstStart || time > last)
        {
            throw new BusinessException(ErrorKind.Validation, "SCHEDULE_OUTSIDE_HOURS",
                priority == MaintenancePriority.Urgent
                    ? "Lịch hẹn cho việc khẩn cấp phải bắt đầu trong khoảng 07:00–21:30."
                    : "Lịch hẹn phải bắt đầu trong giờ làm việc 07:00–19:30. Chỉ việc khẩn cấp mới được hẹn buổi tối.",
                "scheduledAt");
        }
    }

    /// <summary>TECHNICIAN_TIME_CONFLICT when the time is closer than <see cref="BookedSpan"/> to a taken appointment.</summary>
    public async Task EnsureFreeAsync(Guid? technicianUserId, DateTime? scheduledAt, Guid? exceptAssignmentId,
        CancellationToken cancellationToken)
    {
        if (technicianUserId is not { } userId || scheduledAt is not { } at)
        {
            return;
        }
        var taken = await assignmentRepository.ListTakenAppointmentsAsync(userId, at - BookedSpan, at + BookedSpan,
            exceptAssignmentId, cancellationToken);
        if (taken.Count > 0)
        {
            throw new BusinessException(ErrorKind.Conflict, "TECHNICIAN_TIME_CONFLICT",
                "Kỹ thuật viên đã có lịch hẹn khác trong khoảng thời gian này. Vui lòng chọn giờ khác.", "scheduledAt");
        }
    }

    /// <summary>
    /// After the technician accepted work at <paramref name="scheduledAt"/>: tells the owners of their other bookings near
    /// that time that are still waiting to be accepted (with any owner) to choose another technician or time. Runs after
    /// the acceptance is committed, so a failure is only logged; those requests still show "Trùng lịch".
    /// </summary>
    public async Task NotifyDisplacedAsync(Guid technicianUserId, DateTime? scheduledAt, Guid acceptedAssignmentId,
        CancellationToken cancellationToken)
    {
        if (scheduledAt is not { } at)
        {
            return;
        }
        try
        {
            var displaced = await assignmentRepository.ListWaitingAppointmentsAsync(technicianUserId, at - BookedSpan,
                at + BookedSpan, acceptedAssignmentId, cancellationToken);
            foreach (var booking in displaced)
            {
                var scope = await workflow.GetScopeAsync(booking.RequestId, cancellationToken);
                var request = await workflow.GetRequestAsync(booking.RequestId, cancellationToken);
                await workflow.DeliverAsync(request.Id,
                [
                    new(scope.OwnerId, "Lịch hẹn bị trùng",
                        $"{request.RequestNo} - {request.Title}, phòng {scope.RoomCode}: kỹ thuật viên {booking.TechnicianName} "
                        + "đã nhận việc khác trùng giờ hẹn. Vui lòng giao cho kỹ thuật viên khác hoặc huỷ phân công để hẹn lại giờ."),
                ], cancellationToken);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogDisplacedNoticeFailed(logger, exception, acceptedAssignmentId);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning,
        Message = "Could not tell owners about bookings displaced by assignment {AssignmentId}; the acceptance was committed.")]
    private static partial void LogDisplacedNoticeFailed(ILogger logger, Exception exception, Guid assignmentId);

    private static readonly ConcurrentDictionary<Guid, SemaphoreSlim> BookingGates = new();

    /// <summary>
    /// One booking change at a time per technician login: checking the schedule and saving happen under this lock, so two
    /// requests at the same moment (two tabs, two owners) cannot both pass the check. Dispose to release.
    /// The lock lives in this API process, which matches the single API instance of the deployment.
    /// </summary>
    public static async Task<IDisposable> LockAsync(Guid? technicianUserId, CancellationToken cancellationToken)
    {
        if (technicianUserId is not { } userId)
        {
            return new Gate(null);
        }
        var gate = BookingGates.GetOrAdd(userId, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken);
        return new Gate(gate);
    }

    private sealed class Gate(SemaphoreSlim? gate) : IDisposable
    {
        private SemaphoreSlim? _gate = gate;

        public void Dispose() => Interlocked.Exchange(ref _gate, null)?.Release();
    }

    /// <summary>Requests whose waiting assignment clashes with work its technician has already accepted ("Trùng lịch").</summary>
    public Task<IReadOnlySet<Guid>> FindClashesAsync(IReadOnlyCollection<Guid> requestIds, CancellationToken cancellationToken) =>
        assignmentRepository.FindScheduleClashesAsync(requestIds, BookedSpan, cancellationToken);

    /// <summary>
    /// Busy times of one of the owner's technicians between two moments, without saying which owner or request they belong
    /// to. NOT_FOUND outside the owner's roster; MSG03 for a range that is reversed or longer than 31 days.
    /// </summary>
    public async Task<IReadOnlyList<TechnicianBusySlotResponse>> ListBusyAsync(Actor actor, Guid technicianId,
        DateTimeOffset? from, DateTimeOffset? to, CancellationToken cancellationToken)
    {
        var technician = await technicianRepository.GetByIdAsync(technicianId, cancellationToken);
        if (technician is null || technician.OwnerId != actor.UserId)
        {
            throw BusinessException.NotFound("technician");
        }
        if (from is null || to is null || to <= from || to - from > MaxRange)
        {
            throw MaintenanceRules.Invalid(from is null ? "from" : "to");
        }
        if (technician.UserId is not { } userId)
        {
            return [];
        }
        // An appointment that starts shortly before the range still overlaps its start.
        var taken = await assignmentRepository.ListTakenAppointmentsAsync(userId,
            from.Value.UtcDateTime - BookedSpan, to.Value.UtcDateTime, null, cancellationToken);
        return taken.Select(start => new TechnicianBusySlotResponse(start, start + BookedSpan)).ToList();
    }
}
