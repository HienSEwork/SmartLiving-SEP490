using System.Globalization;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Utilities;

public sealed class ElectricityReadingService(IMeterReadingRepository readings, IRoomRepository rooms,
    IOccupancyRepository occupancies, IUnitOfWork unitOfWork, IMapper mapper, TimeProvider clock, SmartLivingDbContext context,
    IAuditLogRepository auditLogs, IHttpContextAccessor httpContextAccessor)
{
    /// <summary>Audit action of a corrected meter reading (BR-27, BR-44).</summary>
    public const string CorrectedAction = "METER_READING_CORRECTED";

    /// <summary>Audit action of a reading that starts a newly fitted meter (C2).</summary>
    public const string MeterReplacedAction = "METER_REPLACED";

    public static BusinessException Invalid(string message, string? field = null) => new(ErrorKind.Validation, "MSG03", message, field);
    public static BusinessException Conflict(string message) => new(ErrorKind.Conflict, "READING_CONFLICT", message);
    public MeterReadingResponse Response(MeterReading reading) => mapper.Map<MeterReadingResponse>(reading);

    public async Task<Room> RoomAsync(Guid id, Guid owner, CancellationToken ct)
    {
        var room = await rooms.GetByIdAsync(id, ct) ?? throw BusinessException.NotFound("room");
        if (!await rooms.CanManageHouseAsync(room.MiniHouseId, owner, false, ct)) throw BusinessException.NotFound("room");
        return room;
    }

    public async Task<IReadOnlyList<MeterReadingResponse>> ListAsync(Guid owner, Guid? roomId, string? period, CancellationToken ct)
    {
        if (roomId.HasValue) await RoomAsync(roomId.Value, owner, ct);
        if (period is not null) Period(period);
        var houses = await rooms.ListHousesAsync(owner, false, ct);
        var houseIds = houses.Select(h => h.Id).ToHashSet();
        var managedRooms = await rooms.FindAsync(r => houseIds.Contains(r.MiniHouseId), ct);
        var ids = managedRooms.Select(r => r.Id).ToList();
        return (await readings.FindAsync(r => ids.Contains(r.RoomId) && (!roomId.HasValue || r.RoomId == roomId)
            && (period == null || r.PeriodMonth == period), ct))
            .OrderByDescending(r => r.PeriodMonth).ThenByDescending(r => r.RecordedAt).Select(Response).ToList();
    }

    public async Task<MeterReading> GetAsync(Guid id, Guid owner, CancellationToken ct)
    {
        var reading = await readings.GetByIdAsync(id, ct) ?? throw BusinessException.NotFound("meter reading");
        await RoomAsync(reading.RoomId, owner, ct);
        return reading;
    }

    private void Period(string? period)
    {
        if (!DateOnly.TryParseExact(period + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            || date > VietnamTime.DateOf(clock.GetUtcNow().UtcDateTime))
            throw Invalid("Kỳ phải có dạng yyyy-MM và không ở tương lai.", "periodMonth");
    }

    private static void Validate(ElectricityReadingRequest request)
    {
        if (request.PreviousIndex < 0 || request.CurrentIndex < request.PreviousIndex || request.CurrentIndex > 9999999999.99m
            || decimal.Round(request.PreviousIndex, 2) != request.PreviousIndex || decimal.Round(request.CurrentIndex, 2) != request.CurrentIndex)
            throw Invalid("Chỉ số không âm, tối đa 2 chữ số thập phân; số mới phải lớn hơn hoặc bằng số cũ.", "currentIndex");
        if (request.Note?.Length > 300) throw Invalid("Ghi chú tối đa 300 ký tự.", "note");
        if (request.MeterReplaced && string.IsNullOrWhiteSpace(request.Note))
            throw Invalid("Khi thay công tơ, ghi chú phải nêu chỉ số chốt của công tơ cũ và ngày thay.", "note");
        if (request.PhotoUrl is { Length: > 0 } photo && (photo.Length > 500 || !Uri.TryCreate(photo, UriKind.Absolute, out var uri)
            || (uri.Scheme != "http" && uri.Scheme != "https"))) throw Invalid("Ảnh phải là đường dẫn HTTP/HTTPS, tối đa 500 ký tự.", "photoUrl");
    }

    public Task<MeterReadingResponse> SaveAsync(ElectricityReadingRequest request, Guid owner, Guid? id, CancellationToken ct) =>
        SaveAsync(UtilityType.Electricity, request, owner, id, ct);

    public Task<MeterReadingResponse> SaveAsync(string type, ElectricityReadingRequest request, Guid owner, Guid? id, CancellationToken ct) =>
        WriteAsync(() => SaveCoreAsync(type, request, owner, id, ct), ct);

    private async Task<MeterReadingResponse> SaveCoreAsync(string type, ElectricityReadingRequest request, Guid owner, Guid? id, CancellationToken ct)
    {
        Period(request.PeriodMonth);
        Validate(request);
        var room = await RoomAsync(request.RoomId, owner, ct);
        if (room.Status == RoomStatus.Inactive) throw Conflict("Phòng đã ngừng hoạt động.");
        var existing = id.HasValue ? await GetAsync(id.Value, owner, ct) : null;
        if (existing is not null && (existing.UtilityType != type || existing.RoomId != request.RoomId
            || existing.PeriodMonth != request.PeriodMonth)) throw Invalid("Không thể đổi phòng, kỳ hoặc loại tiện ích của bản ghi.");
        if (existing?.IsBilled == true) throw Conflict("Không thể sửa chỉ số đã lập hóa đơn. Vui lòng kiểm tra hóa đơn trước khi điều chỉnh.");
        var kind = existing?.ReadingKind ?? ReadingKind.Periodic;
        await CheckChainAsync(type, request, kind, id, ct);
        var entity = existing ?? new MeterReading(Guid.NewGuid(), request.RoomId, type, request.PeriodMonth,
            kind, request.PreviousIndex, request.CurrentIndex, owner, clock.GetUtcNow().UtcDateTime);
        var before = existing is null ? null : FormattableString.Invariant($"{existing.PreviousIndex:0.##} → {existing.CurrentIndex:0.##}");
        entity.Correct(request.PreviousIndex, request.CurrentIndex, request.PhotoUrl, request.Note?.Trim());
        if (existing is null) await readings.AddAsync(entity, ct);
        else await AuditCorrectionAsync(entity, before!, owner, ct);
        if (request.MeterReplaced) await AuditAsync(MeterReplacedAction, entity, FormattableString.Invariant(
            $"{entity.UtilityType} {entity.PeriodMonth}: công tơ mới bắt đầu {entity.PreviousIndex:0.##}. {request.Note?.Trim()}"), owner, ct);
        await CommitAsync(ct);
        return Response(entity);
    }

    private Task AuditCorrectionAsync(MeterReading reading, string before, Guid actorId, CancellationToken ct) =>
        AuditAsync(CorrectedAction, reading, FormattableString.Invariant(
            $"{reading.UtilityType} {reading.PeriodMonth}: {before} sửa thành {reading.PreviousIndex:0.##} → {reading.CurrentIndex:0.##}"), actorId, ct);

    private Task AuditAsync(string action, MeterReading reading, string detail, Guid actorId, CancellationToken ct)
    {
        var http = httpContextAccessor.HttpContext;
        var trace = http?.TraceIdentifier;
        return auditLogs.AddAsync(new AuditLog(Guid.NewGuid(), actorId, action, nameof(MeterReading), reading.Id.ToString(),
            detail, http?.Connection.RemoteIpAddress?.ToString(), trace is { Length: > 64 } ? trace[..64] : trace,
            clock.GetUtcNow().UtcDateTime), ct);
    }

    private async Task CheckChainAsync(string type, ElectricityReadingRequest request, string kind, Guid? id, CancellationToken ct)
    {
        var history = await readings.FindAsync(r => r.RoomId == request.RoomId && r.UtilityType == type && r.Id != id, ct);
        if (history.Any(r => r.PeriodMonth == request.PeriodMonth && r.ReadingKind == kind)) throw Conflict("Phòng đã có chỉ số loại này trong kỳ.");
        if (kind == ReadingKind.Starting && request.PreviousIndex != request.CurrentIndex) throw Invalid("Chỉ số bắt đầu phải có số cũ bằng số mới.");
        // A starting index is a handover baseline, not consumption charged to the new occupant.
        if (kind == ReadingKind.Starting)
        {
            if (id is null && history.Any(r => r.PeriodMonth == request.PeriodMonth
                && r.ReadingKind != ReadingKind.Starting))
                throw Conflict("Phòng mới đã chốt chỉ số kỳ này. Cần đối chiếu bản ghi trước khi ghi bàn giao.");
            var following = history.Where(r => string.CompareOrdinal(r.PeriodMonth, request.PeriodMonth) >= 0
                && r.ReadingKind != ReadingKind.Starting).OrderBy(r => r.PeriodMonth).ThenBy(r => r.RecordedAt).FirstOrDefault();
            if (following is not null && following.PreviousIndex != request.CurrentIndex)
                throw Conflict("Mốc bàn giao không khớp chỉ số đầu của bản ghi tiếp theo.");
            return;
        }
        var samePeriod = history.Where(r => r.PeriodMonth == request.PeriodMonth).ToList();
        if (samePeriod.Any(r => r.ReadingKind == ReadingKind.Periodic || r.ReadingKind == ReadingKind.Closing))
            throw Conflict("Đã có chỉ số chốt trong kỳ; sửa bản ghi hiện có để tránh tính tiền hai lần.");
        var prior = history.Where(r => string.CompareOrdinal(r.PeriodMonth, request.PeriodMonth) < 0
            || (r.PeriodMonth == request.PeriodMonth && r.ReadingKind == ReadingKind.Starting))
            .OrderByDescending(r => r.PeriodMonth).ThenByDescending(r => r.RecordedAt).FirstOrDefault();
        // A newly fitted meter starts from its own first index, so it does not continue the old meter's chain.
        if (prior is not null && !request.MeterReplaced && prior.CurrentIndex != request.PreviousIndex) throw Invalid($"Số cũ phải bằng chỉ số liền trước: {prior.CurrentIndex}.", "previousIndex");
        var next = history.Where(r => string.CompareOrdinal(r.PeriodMonth, request.PeriodMonth) > 0 && r.ReadingKind != ReadingKind.Starting)
            .OrderBy(r => r.PeriodMonth).ThenBy(r => r.RecordedAt).FirstOrDefault();
        if (next is not null && next.PreviousIndex != request.CurrentIndex) throw Conflict("Chỉ số này đã làm số đầu kỳ sau; cần đối chiếu kỳ sau trước khi sửa.");
    }

    public Task<IReadOnlyList<MeterReadingResponse>> TransferAsync(TransferElectricityRequest request, Guid owner, CancellationToken ct) =>
        TransferAsync(UtilityType.Electricity, request, owner, ct);

    public Task<IReadOnlyList<MeterReadingResponse>> TransferAsync(string type, TransferElectricityRequest request, Guid owner, CancellationToken ct) =>
        WriteAsync(() => TransferCoreAsync(type, request, owner, ct), ct);

    private async Task<IReadOnlyList<MeterReadingResponse>> TransferCoreAsync(string type, TransferElectricityRequest request, Guid owner, CancellationToken ct)
    {
        var destination = await occupancies.GetByIdAsync(request.DestinationOccupancyId, ct) ?? throw BusinessException.NotFound("occupancy");
        await RoomAsync(destination.RoomId, owner, ct);
        var source = destination.TransferredFromId.HasValue ? await occupancies.GetByIdAsync(destination.TransferredFromId.Value, ct) : null;
        if (source is null || source.Status != OccupancyStatus.Transferred || source.ResidentId != destination.ResidentId
            || source.RoomId == destination.RoomId || source.CheckOutDate != destination.CheckInDate)
            throw Invalid("Không tìm thấy thông tin chuyển phòng hợp lệ. Vui lòng kiểm tra lịch sử lưu trú của cư dân.", "destinationOccupancyId");
        await RoomAsync(source.RoomId, owner, ct);
        var period = destination.CheckInDate.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        Period(period);
        var closing = new ElectricityReadingRequest(source.RoomId, period, request.SourcePreviousIndex, request.SourceClosingIndex, Note: request.Note);
        var starting = new ElectricityReadingRequest(destination.RoomId, period, request.DestinationStartingIndex, request.DestinationStartingIndex, Note: request.Note);
        Validate(closing); Validate(starting);
        await CheckChainAsync(type, closing, ReadingKind.Closing, null, ct);
        await CheckChainAsync(type, starting, ReadingKind.Starting, null, ct);
        var result = new List<MeterReading>();
        foreach (var (input, kind) in new[] { (closing, ReadingKind.Closing), (starting, ReadingKind.Starting) })
        {
            var entity = new MeterReading(Guid.NewGuid(), input.RoomId, type, period, kind,
                input.PreviousIndex, input.CurrentIndex, owner, clock.GetUtcNow().UtcDateTime);
            entity.Correct(input.PreviousIndex, input.CurrentIndex, null, input.Note?.Trim());
            await readings.AddAsync(entity, ct);
            result.Add(entity);
        }
        await CommitAsync(ct);
        return result.Select(Response).ToList();
    }

    private Task<T> WriteAsync<T>(Func<Task<T>> work, CancellationToken ct) =>
        context.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            // Serialize history checks and writes: a concurrent Periodic/Closing insert must not both succeed.
            context.ChangeTracker.Clear();
            await using var transaction = await context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
            var result = await work();
            await transaction.CommitAsync(ct);
            return result;
        });

    private async Task CommitAsync(CancellationToken ct)
    {
        try { await unitOfWork.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { throw Conflict("Chỉ số hoặc trạng thái hóa đơn vừa thay đổi. Vui lòng tải lại trước khi lưu."); }
        catch (DbUpdateException e) when ((e.InnerException?.Message ?? e.Message).Contains("UNIQUE", StringComparison.OrdinalIgnoreCase)
            || (e.InnerException?.Message ?? e.Message).Contains("duplicate", StringComparison.OrdinalIgnoreCase))
        { throw Conflict("Chỉ số đã được tạo đồng thời. Vui lòng tải lại."); }
    }
}
