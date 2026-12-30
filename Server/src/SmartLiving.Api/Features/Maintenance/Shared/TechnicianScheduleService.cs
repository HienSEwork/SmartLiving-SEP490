using System.Collections.Concurrent;
using System.Globalization;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>
/// A time the technician cannot be booked: an appointment until the work and the rest after it end, or a busy time they
/// entered. Which of the two it is, and why, is not told.
/// </summary>
public sealed record TechnicianBusySlotResponse(DateTime Start, DateTime End);

/// <summary>
/// One technician login can work for several owners, so an appointment taken with one owner blocks that time for all of
/// them. Only work the technician has accepted (or started) counts: it takes the time they gave when accepting it plus
/// <see cref="TakenAppointmentRow.RestGap"/> to travel and rest. Work not accepted yet has no length, so only the shortest
/// possible visit (<see cref="ShortestSpan"/>) has to fit when an owner chooses the time.
/// Times the technician entered as busy block every owner the same way.
/// Appointments start in working hours (Vietnam time); urgent requests may also start in the evening.
/// </summary>
public sealed partial class TechnicianScheduleService(
    IMaintenanceAssignmentRepository assignmentRepository,
    ITechnicianRepository technicianRepository,
    ITechnicianBusyTimeRepository busyTimes,
    MaintenanceWorkflowService workflow,
    ILogger<TechnicianScheduleService> logger)
{
    public static readonly TimeSpan ShortestSpan =
        TimeSpan.FromMinutes(MaintenanceAssignment.MinDurationMinutes) + TakenAppointmentRow.RestGap;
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

    /// <summary>
    /// For an owner choosing the time: TECHNICIAN_TIME_CONFLICT when not even the shortest visit fits between the work the
    /// technician accepted, TECHNICIAN_BUSY when it would overlap a busy time they entered.
    /// </summary>
    public Task EnsureFreeAsync(Guid? technicianUserId, DateTime? scheduledAt, CancellationToken cancellationToken) =>
        EnsureFreeAsync(technicianUserId, scheduledAt, ShortestSpan, null, cancellationToken);

    /// <summary>
    /// For an owner moving <paramref name="assignmentId"/>: accepted work keeps the length its technician gave, so all of it and
    /// the rest after it must fit at the new time. Same errors.
    /// </summary>
    public Task EnsureCanMoveAsync(Guid? technicianUserId, DateTime scheduledAt, int? durationMinutes, Guid assignmentId,
        CancellationToken cancellationToken) =>
        EnsureFreeAsync(technicianUserId, scheduledAt,
            durationMinutes is { } minutes ? TimeSpan.FromMinutes(minutes) + TakenAppointmentRow.RestGap : ShortestSpan,
            assignmentId, cancellationToken);

    private async Task EnsureFreeAsync(Guid? technicianUserId, DateTime? scheduledAt, TimeSpan span, Guid? exceptAssignmentId,
        CancellationToken cancellationToken)
    {
        if (technicianUserId is not { } userId || scheduledAt is not { } at)
        {
            return;
        }
        if ((await assignmentRepository.ListTakenAppointmentsAsync(userId, at, at + span, exceptAssignmentId, cancellationToken)).Count > 0)
        {
            throw new BusinessException(ErrorKind.Conflict, "TECHNICIAN_TIME_CONFLICT",
                "Kỹ thuật viên đã có lịch hẹn khác trong khoảng thời gian này. Vui lòng chọn giờ khác.", "scheduledAt");
        }
        if ((await busyTimes.ListOverlappingAsync(userId, at, at + span, cancellationToken)).Count > 0)
        {
            throw new BusinessException(ErrorKind.Conflict, "TECHNICIAN_BUSY",
                "Giờ hẹn nằm trong lịch bận kỹ thuật viên đã khai.", "scheduledAt");
        }
    }

    /// <summary>
    /// For the technician accepting work of <paramref name="durationMinutes"/>: the same two errors when the work and the rest
    /// after it do not fit, naming the time in the way.
    /// </summary>
    public async Task EnsureFitsAsync(Guid technicianUserId, DateTime? scheduledAt, int durationMinutes, Guid assignmentId,
        CancellationToken cancellationToken)
    {
        if (scheduledAt is not { } at)
        {
            return;
        }
        var until = at.AddMinutes(durationMinutes) + TakenAppointmentRow.RestGap;
        if (await assignmentRepository.ListTakenAppointmentsAsync(technicianUserId, at, until, assignmentId, cancellationToken) is [var taken, ..])
        {
            throw new BusinessException(ErrorKind.Conflict, "TECHNICIAN_TIME_CONFLICT",
                $"Không đủ thời gian: bạn đã nhận việc khác từ {Local(taken.Start)} đến {Local(taken.WorkEnd)}, và giữa hai việc cần 30 phút. "
                + "Hãy giảm thời gian làm hoặc nhờ chủ nhà đổi giờ hẹn.", "durationMinutes");
        }
        if ((await busyTimes.ListOverlappingAsync(technicianUserId, at, until, cancellationToken)).OrderBy(b => b.StartAt).FirstOrDefault() is { } busy)
        {
            throw new BusinessException(ErrorKind.Conflict, "TECHNICIAN_BUSY",
                $"Không đủ thời gian: bạn đã khai bận từ {Local(busy.StartAt)} đến {Local(busy.EndAt)}, và sau khi làm cần 30 phút. "
                + "Hãy giảm thời gian làm hoặc xoá lịch bận này.", "durationMinutes");
        }
    }

    /// <summary>Vietnam time as shown in notes and messages.</summary>
    public static string Local(DateTime utc) => (utc + VietnamOffset).ToString("HH:mm dd/MM/yyyy", CultureInfo.InvariantCulture);

    /// <summary>
    /// After the technician accepted work at <paramref name="scheduledAt"/>: tells the owners of their other bookings that no
    /// longer fit and are still waiting to be accepted (with any owner) to choose another technician or time. Runs after
    /// the acceptance is committed, so a failure is only logged; those requests still show "Trùng lịch".
    /// </summary>
    public Task NotifyDisplacedAsync(Guid technicianUserId, DateTime? scheduledAt, int durationMinutes, Guid acceptedAssignmentId,
        CancellationToken cancellationToken) =>
        scheduledAt is { } at
            ? NotifyOwnersAsync(technicianUserId, at - ShortestSpan, at.AddMinutes(durationMinutes) + TakenAppointmentRow.RestGap,
                acceptedAssignmentId, "đã nhận việc khác trùng giờ hẹn", cancellationToken)
            : Task.CompletedTask;

    /// <summary>After the technician entered a busy time: the same notice for the bookings inside it that are still waiting.</summary>
    public Task NotifyBusyAsync(TechnicianBusyTime busy, CancellationToken cancellationToken) =>
        NotifyOwnersAsync(busy.UserId, busy.StartAt - ShortestSpan, busy.EndAt, Guid.Empty, "báo bận vào giờ hẹn", cancellationToken);

    private async Task NotifyOwnersAsync(Guid technicianUserId, DateTime after, DateTime before, Guid exceptAssignmentId, string reason,
        CancellationToken cancellationToken)
    {
        try
        {
            var displaced = await assignmentRepository.ListWaitingAppointmentsAsync(technicianUserId, after, before,
                exceptAssignmentId, cancellationToken);
            foreach (var booking in displaced)
            {
                var scope = await workflow.GetScopeAsync(booking.RequestId, cancellationToken);
                var request = await workflow.GetRequestAsync(booking.RequestId, cancellationToken);
                await workflow.DeliverAsync(request.Id,
                [
                    new(scope.OwnerId, "Lịch hẹn bị trùng",
                        $"{request.RequestNo} - {request.Title}, phòng {scope.RoomCode}: kỹ thuật viên {booking.TechnicianName} "
                        + $"{reason}. Vui lòng giao cho kỹ thuật viên khác hoặc đổi giờ hẹn."),
                ], cancellationToken);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogDisplacedNoticeFailed(logger, exception, technicianUserId);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning,
        Message = "Could not tell owners about displaced bookings of technician {UserId}; the change itself was committed.")]
    private static partial void LogDisplacedNoticeFailed(ILogger logger, Exception exception, Guid userId);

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

    /// <summary>Requests whose waiting assignment clashes with accepted work or a busy time of its technician ("Trùng lịch").</summary>
    public Task<IReadOnlySet<Guid>> FindClashesAsync(IReadOnlyCollection<Guid> requestIds, CancellationToken cancellationToken) =>
        assignmentRepository.FindScheduleClashesAsync(requestIds, ShortestSpan, cancellationToken);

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
        var taken = await assignmentRepository.ListTakenAppointmentsAsync(userId,
            from.Value.UtcDateTime, to.Value.UtcDateTime, null, cancellationToken);
        var blocked = await busyTimes.ListOverlappingAsync(userId, from.Value.UtcDateTime, to.Value.UtcDateTime, cancellationToken);
        return taken.Select(a => new TechnicianBusySlotResponse(a.Start, a.BlockedUntil))
            .Concat(blocked.Select(b => new TechnicianBusySlotResponse(b.StartAt, b.EndAt)))
            .OrderBy(s => s.Start)
            .ToList();
    }
}
