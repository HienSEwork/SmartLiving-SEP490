namespace SmartLiving.Domain.Entities;

/// <summary>
/// A time the technician says they are not free (a personal errand, a day off). It belongs to the login, so it blocks that
/// time for every owner they work for. <see cref="Note"/> is for the technician only; owners just see the time as busy.
/// </summary>
public sealed class TechnicianBusyTime
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public DateTime StartAt { get; private set; }
    public DateTime EndAt { get; private set; }
    public string? Note { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private TechnicianBusyTime() { }

    public TechnicianBusyTime(Guid id, Guid userId, DateTime startAt, DateTime endAt, string? note, DateTime now)
    {
        Id = id; UserId = userId; StartAt = startAt; EndAt = endAt; Note = note; CreatedAt = now;
    }
}
