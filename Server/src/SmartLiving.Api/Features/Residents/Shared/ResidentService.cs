using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SmartLiving.Api.Common;
using SmartLiving.Api.Features.Notifications;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Residents;

/// <summary>
/// Validated values of <see cref="SaveResidentRequest"/>, trimmed, with the sign-in email resolved: either an existing
/// Resident account (<see cref="AccountId"/>) or an email that has no account yet (<see cref="NewAccountEmail"/>).
/// </summary>
public sealed record ResidentInput(
    string FullName, string IdentityNo, string? Phone, string? Email, DateOnly? DateOfBirth, string? Gender,
    string? HometownAddress, string? EmergencyContactName, string? EmergencyContactPhone, Guid? AccountId,
    string? NewAccountEmail);

/// <summary>
/// Shared by the FE-05 use cases: owner scope (BR-05, BR-16), input rules, identity-number uniqueness per owner
/// (MSG04), account linking and the "where does the resident live now" summary.
/// </summary>
public sealed partial class ResidentService(
    SmartLivingDbContext context,
    IUserRepository users,
    INotificationService notifications,
    AuditTrail audit,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    private static readonly HashSet<string> Genders = [Gender.Male, Gender.Female, Gender.Other];
    private static readonly string[] CurrentStay = [OccupancyStatus.Assigned, OccupancyStatus.Active];
    private static readonly string[] OpenContract = [ContractStatus.Active, ContractStatus.Draft];

    public DateTime Now => clock.GetUtcNow().UtcDateTime;

    /// <summary>BR-05 / BR-16: residents belong to the owner who created them.</summary>
    public async Task<Resident> GetManagedAsync(Guid id, Guid ownerId, CancellationToken cancellationToken)
    {
        var resident = await context.Set<Resident>().FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw BusinessException.NotFound("resident");
        if (resident.OwnerId != ownerId)
        {
            throw new BusinessException(ErrorKind.Forbidden, "RESIDENT_ACCESS_DENIED", "Cư dân này không thuộc nhà trọ của bạn.");
        }
        return resident;
    }

    public async Task<ResidentInput> ValidateAsync(SaveResidentRequest request, Guid ownerId, Guid? excludeId, CancellationToken cancellationToken)
    {
        var fullName = Clean(request.FullName);
        if (fullName is null) throw Required("fullName", "họ và tên");
        if (fullName.Length > 150) throw Invalid("fullName", "Họ và tên tối đa 150 ký tự.");

        var identityNo = Clean(request.IdentityNo)?.ToUpperInvariant();
        if (identityNo is null) throw Required("identityNo", "số CCCD/CMND/hộ chiếu");
        if (!IdentityPattern().IsMatch(identityNo))
        {
            throw Invalid("identityNo", "Số CCCD gồm 12 chữ số (CMND cũ 9 chữ số); hộ chiếu gồm 6–9 chữ và số, có ít nhất một chữ cái.");
        }

        var phone = Clean(request.Phone);
        if (phone is not null && !PhonePattern().IsMatch(phone)) throw Invalid("phone", "Số điện thoại không hợp lệ.");
        var email = Clean(request.Email)?.ToLowerInvariant();
        if (email is not null && (email.Length > 254 || !EmailPattern().IsMatch(email))) throw Invalid("email", "Email không hợp lệ.");
        if (request.DateOfBirth is { } dob && dob > VietnamTime.DateOf(Now)) throw Invalid("dateOfBirth", "Ngày sinh không được sau hôm nay.");
        var gender = Clean(request.Gender);
        if (gender is not null && !Genders.Contains(gender)) throw Invalid("gender", "Giới tính không hợp lệ.");
        var hometown = Clean(request.HometownAddress);
        if (hometown?.Length > 300) throw Invalid("hometownAddress", "Quê quán tối đa 300 ký tự.");
        var emergencyName = Clean(request.EmergencyContactName);
        if (emergencyName?.Length > 150) throw Invalid("emergencyContactName", "Tên người liên hệ tối đa 150 ký tự.");
        var emergencyPhone = Clean(request.EmergencyContactPhone);
        if (emergencyPhone is not null && !PhonePattern().IsMatch(emergencyPhone)) throw Invalid("emergencyContactPhone", "Số điện thoại không hợp lệ.");

        if (await context.Set<Resident>().AnyAsync(r => r.OwnerId == ownerId && r.IdentityNo == identityNo
                && (!excludeId.HasValue || r.Id != excludeId.Value), cancellationToken))
        {
            throw Duplicate("identityNo", "Số CCCD/CMND này đã có trong danh sách cư dân của bạn.");
        }

        Guid? userId = null;
        string? newAccountEmail = null;
        if (ParseSignInEmail(request.AccountEmail, "accountEmail") is { } signIn)
        {
            var account = await users.GetByEmailAsync(signIn, cancellationToken);
            if (account is null)
            {
                newAccountEmail = signIn;
            }
            else
            {
                if (account.Role != UserRoles.Resident)
                {
                    throw Invalid("accountEmail", "Email này đang dùng cho một tài khoản không phải cư dân. Hãy nhập email khác của cư dân.");
                }
                if (await context.Set<Resident>().AnyAsync(r => r.OwnerId == ownerId && (r.UserId == account.Id || r.PendingUserId == account.Id)
                        && r.Status == ActiveStatus.Active && (!excludeId.HasValue || r.Id != excludeId.Value), cancellationToken))
                {
                    throw Duplicate("accountEmail", "Tài khoản này đã được liên kết với một cư dân khác của bạn.");
                }
                userId = account.Id;
            }
        }

        return new ResidentInput(fullName, identityNo, phone, email, request.DateOfBirth, gender, hometown,
            emergencyName, emergencyPhone, userId, newAccountEmail);
    }

    /// <summary>
    /// One resident, one sign-in: an email without an account (often a typing mistake) never adds a second account that
    /// would cut the resident off from the one they already use.
    /// </summary>
    public static void EnsureNoSecondAccount(Resident? resident, ResidentInput input)
    {
        if (resident?.UserId is not null && input.NewAccountEmail is not null)
        {
            throw new BusinessException(ErrorKind.Conflict, "RESIDENT_HAS_ACCOUNT",
                "Cư dân đã có tài khoản đăng nhập, không tạo thêm tài khoản khác. Hãy kiểm tra lại email.", "accountEmail");
        }
    }

    /// <summary>
    /// BR-05 / BR-09: naming an app account only asks its holder to accept; until then the account sees nothing of this
    /// tenancy and the owner nothing of the account's identity documents. The holder is told in the app.
    /// </summary>
    public async Task RequestAccountLinkAsync(Resident resident, Guid? accountId, Room? room, CancellationToken cancellationToken)
    {
        var linkedBefore = resident.UserId;
        var requested = resident.RequestAccountLink(accountId, Now);
        var ownerName = await context.Set<User>().AsNoTracking().Where(u => u.Id == resident.OwnerId)
            .Select(u => u.DisplayName).FirstOrDefaultAsync(cancellationToken);
        if (linkedBefore is { } former && resident.UserId is null)
        {
            // The account stops seeing the tenancy, its bills included: its holder is told why.
            await RecordAsync(ResidentHistory.LinkRemoved, resident, null, cancellationToken);
            await notifications.EnqueueSystemAsync(former, "Chủ trọ đã gỡ liên kết tài khoản",
                $"Chủ trọ {ownerName} đã gỡ tài khoản của bạn khỏi hồ sơ cư dân {resident.FullName}. "
                + "Bạn không còn thấy phòng, hợp đồng và khoản thu của hồ sơ này. Nếu bạn vẫn đang thuê, hãy liên hệ chủ trọ.",
                AccountLinkReference, resident.Id, cancellationToken);
        }
        if (!requested || accountId is not { } userId)
        {
            return;
        }
        await RecordAsync(ResidentHistory.LinkRequested, resident, null, cancellationToken);
        var place = room is null ? string.Empty : $" (phòng {room.RoomCode})";
        await notifications.EnqueueSystemAsync(userId, "Yêu cầu liên kết tài khoản cư dân",
            $"Chủ trọ {ownerName} muốn liên kết tài khoản của bạn với hồ sơ cư dân {resident.FullName}{place}. "
            + "Chủ trọ chỉ xem được giấy tờ của bạn và bạn chỉ thấy phòng, hợp đồng, khoản thu sau khi bạn đồng ý. "
            + "Nếu không quen chủ trọ này, hãy từ chối.", AccountLinkReference, resident.Id, cancellationToken);
    }

    /// <summary>
    /// A former tenant is back: the account they accepted earlier follows the record, so its holder is told at once
    /// and can remove the link if it is not them.
    /// </summary>
    public async Task NotifyReturnAsync(Resident resident, Room room, CancellationToken cancellationToken)
    {
        if (resident.UserId is { } userId)
        {
            await notifications.EnqueueSystemAsync(userId, "Bạn được thêm lại vào phòng trọ",
                $"Chủ trọ đã thêm bạn trở lại phòng {room.RoomCode}. Tài khoản và lịch sử thuê trước đây được dùng tiếp.",
                AccountLinkReference, resident.Id, cancellationToken);
        }
    }

    /// <summary>Tells the account holder, if any, about a change of their stay; saved with the caller's unit of work.</summary>
    public Task TellAsync(Resident resident, Guid occupancyId, string title, string content, CancellationToken cancellationToken) =>
        resident.UserId is { } userId
            ? notifications.EnqueueSystemAsync(userId, title, content, nameof(Occupancy), occupancyId, cancellationToken)
            : Task.CompletedTask;

    /// <summary>Adds an entry to the resident's history; saved with the caller's unit of work.</summary>
    public Task RecordAsync(string action, Resident resident, string? detail, CancellationToken cancellationToken) =>
        audit.AddAsync(action, ResidentHistory.EntityName, resident.Id, detail, resident.OwnerId, cancellationToken);

    /// <summary>Stays of one person never overlap: someone who rented before moves in on or after their last move-out.</summary>
    public async Task EnsureAfterLastStayAsync(Guid residentId, DateOnly checkInDate, CancellationToken cancellationToken)
    {
        var leftOn = await context.Set<Occupancy>().Where(o => o.ResidentId == residentId).MaxAsync(o => o.CheckOutDate, cancellationToken);
        if (leftOn is { } left && checkInDate < left)
        {
            throw Invalid("checkInDate", $"Cư dân trả phòng lần trước ngày {left:dd/MM/yyyy}. Ngày vào ở không được trước ngày này.");
        }
    }

    /// <summary>A sign-in email typed by the owner, normalised; null when none was given.</summary>
    public static string? ParseSignInEmail(string? value, string field)
    {
        if (Clean(value) is not { } text) return null;
        var email = User.NormalizeEmail(text);
        return email.Length <= 254 && EmailPattern().IsMatch(email) ? email : throw Invalid(field, "Email không hợp lệ.");
    }

    /// <summary>"Phòng B201 · Nhà trọ An Cư", as written in the history.</summary>
    public async Task<string> DescribeRoomAsync(Guid roomId, CancellationToken cancellationToken)
    {
        var place = await (from room in context.Set<Room>().AsNoTracking()
                join house in context.Set<MiniHouse>().AsNoTracking() on room.MiniHouseId equals house.Id
                where room.Id == roomId
                select new { room.RoomCode, house.Name })
            .FirstAsync(cancellationToken);
        return $"{place.RoomCode} · {place.Name}";
    }

    /// <summary>Reference type of account-link notifications (the resident record).</summary>
    public const string AccountLinkReference = "ResidentAccountLink";

    /// <summary>The room a new resident moves into: in one of the owner's houses, in use and not full.</summary>
    public async Task<Room> GetRoomForNewResidentAsync(Guid roomId, Guid ownerId, CancellationToken cancellationToken)
    {
        if (roomId == Guid.Empty) throw Required("roomId", "phòng ở");
        var found = await (
                from room in context.Set<Room>()
                join house in context.Set<MiniHouse>() on room.MiniHouseId equals house.Id
                where room.Id == roomId
                select new { Room = room, house.OwnerId, HouseStatus = house.Status })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw BusinessException.NotFound("room");
        if (found.OwnerId != ownerId)
        {
            throw new BusinessException(ErrorKind.Forbidden, "ROOM_ACCESS_DENIED", "Phòng này không thuộc nhà trọ của bạn.", "roomId");
        }
        if (found.Room.Status == RoomStatus.Inactive || found.HouseStatus != ActiveStatus.Active)
        {
            throw new BusinessException(ErrorKind.Conflict, "ROOM_INACTIVE", "Phòng đã ngưng hoạt động, không thể xếp cư dân.", "roomId");
        }
        if (found.Room.Status == RoomStatus.Maintenance)
        {
            throw new BusinessException(ErrorKind.Conflict, "ROOM_UNDER_MAINTENANCE",
                $"Phòng {found.Room.RoomCode} đang bảo trì, chưa thể xếp người vào ở.", "roomId");
        }
        if (await CountOccupantsAsync(found.Room.Id, cancellationToken) >= found.Room.Capacity)
        {
            throw new BusinessException(ErrorKind.Conflict, "ROOM_CAPACITY_EXCEEDED",
                $"Phòng {found.Room.RoomCode} đã đủ {found.Room.Capacity} người.", "roomId");
        }
        return found.Room;
    }

    /// <summary>A former tenant of this owner, removed earlier, with the same identity number.</summary>
    public async Task<Resident?> FindInactiveAsync(Guid ownerId, string? identityNo, CancellationToken cancellationToken)
    {
        var identity = Clean(identityNo)?.ToUpperInvariant();
        return identity is null ? null : await context.Set<Resident>().FirstOrDefaultAsync(r => r.OwnerId == ownerId
            && r.IdentityNo == identity && r.Status == ActiveStatus.Inactive, cancellationToken);
    }

    /// <summary>BR-23: one representative per room; the first person in an empty room becomes it.</summary>
    public async Task<bool> ResolveRepresentativeAsync(Room room, bool requested, CancellationToken cancellationToken)
    {
        var hasRepresentative = await context.Set<Occupancy>().AnyAsync(o => o.RoomId == room.Id && o.IsRepresentative
            && CurrentStay.Contains(o.Status), cancellationToken);
        if (requested && hasRepresentative)
        {
            throw new BusinessException(ErrorKind.Conflict, "REPRESENTATIVE_ALREADY_EXISTS",
                $"Phòng {room.RoomCode} đã có người đại diện.", "isRepresentative");
        }
        return !hasRepresentative;
    }

    public Task<int> CountOccupantsAsync(Guid roomId, CancellationToken cancellationToken) =>
        context.Set<Occupancy>().CountAsync(o => o.RoomId == roomId && CurrentStay.Contains(o.Status), cancellationToken);

    public Task SaveAsync(CancellationToken cancellationToken) =>
        MapConflictsAsync(() => unitOfWork.SaveChangesAsync(cancellationToken));

    /// <summary>
    /// Saves the pending "release" before <paramref name="claim"/>, in one transaction: at most one representative per
    /// room is enforced by a unique index (UX_Occupancies_Representative).
    /// </summary>
    public Task SaveInOrderAsync(Action claim, CancellationToken cancellationToken) =>
        MapConflictsAsync(() => unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await unitOfWork.SaveChangesAsync(ct);
            claim();
            await unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken));

    private static async Task MapConflictsAsync(Func<Task> save)
    {
        try
        {
            await save();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new BusinessException(ErrorKind.Conflict, "CONCURRENCY_CONFLICT",
                "Thông tin cư dân vừa được thay đổi ở nơi khác. Vui lòng tải lại và thử lại.");
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 } sql)
        {
            // The email got an account between the check and the save: saving again asks its holder to accept.
            if (sql.Message.Contains("IX_Users_Email", StringComparison.OrdinalIgnoreCase))
            {
                throw Duplicate("accountEmail", "Email này vừa có tài khoản. Hãy bấm lưu lại để gửi yêu cầu liên kết.");
            }
            throw Duplicate("identityNo", "Số CCCD/CMND này đã có trong danh sách cư dân của bạn.");
        }
    }

    /// <summary>One query for the current stay, open contract and account email of each resident.</summary>
    public async Task<IReadOnlyList<ResidentResponse>> ToResponsesAsync(IReadOnlyList<Resident> residents, CancellationToken cancellationToken)
    {
        var ids = residents.Select(r => r.Id).ToList();
        var userIds = residents.Select(r => r.UserId ?? r.PendingUserId).OfType<Guid>().ToList();

        var stays = await (
                from o in context.Set<Occupancy>().AsNoTracking()
                join room in context.Set<Room>().AsNoTracking() on o.RoomId equals room.Id
                join house in context.Set<MiniHouse>().AsNoTracking() on room.MiniHouseId equals house.Id
                where ids.Contains(o.ResidentId) && CurrentStay.Contains(o.Status)
                select new { o.ResidentId, room.Id, room.RoomCode, HouseName = house.Name, o.Status })
            .ToListAsync(cancellationToken);
        var contracts = await context.Set<RentalContract>().AsNoTracking()
            .Where(c => ids.Contains(c.ResidentId) && OpenContract.Contains(c.Status))
            .Select(c => new { c.ResidentId, c.ContractNo, c.Status })
            .ToListAsync(cancellationToken);
        var emails = await context.Set<User>().AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => new { u.Email, u.MustChangePassword }, cancellationToken);

        return residents.Select(r =>
        {
            var stay = stays.FirstOrDefault(s => s.ResidentId == r.Id);
            var contract = contracts.OrderBy(c => c.Status == ContractStatus.Active ? 0 : 1).FirstOrDefault(c => c.ResidentId == r.Id);
            var account = (r.UserId ?? r.PendingUserId) is { } uid ? emails.GetValueOrDefault(uid) : null;
            return new ResidentResponse(r.Id, r.UserId, account?.Email,
                r.FullName, r.IdentityNo, r.Phone, r.Email, r.DateOfBirth, r.Gender, r.HometownAddress,
                r.EmergencyContactName, r.EmergencyContactPhone, r.Status, stay?.Id, stay?.RoomCode, stay?.HouseName,
                stay?.Status, contract?.ContractNo, contract?.Status, r.CreatedAt, r.UpdatedAt,
                r.UserId is not null ? AccountLinkStatus.Linked : r.PendingUserId is not null ? AccountLinkStatus.Pending : null,
                AwaitingFirstSignIn: r.UserId is not null && account?.MustChangePassword == true);
        }).ToList();
    }

    public async Task<ResidentResponse> ToResponseAsync(Resident resident, CancellationToken cancellationToken) =>
        (await ToResponsesAsync([resident], cancellationToken))[0];

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static BusinessException Required(string field, string label) =>
        new(ErrorKind.Validation, "MSG02", $"Vui lòng nhập {label}.", field);

    private static BusinessException Invalid(string field, string message) => new(ErrorKind.Validation, "MSG03", message, field);

    private static BusinessException Duplicate(string field, string message) => new(ErrorKind.Conflict, "MSG04", message, field);

    // CCCD (12 digits), old CMND (9 digits), or a passport number of a foreign tenant (6-9 letters/digits, one letter at least).
    [GeneratedRegex(@"^(\d{9}|\d{12}|(?=[A-Z0-9]*[A-Z])[A-Z0-9]{6,9})$")]
    private static partial Regex IdentityPattern();

    [GeneratedRegex(@"^(0|\+84)\d{9,10}$")]
    private static partial Regex PhonePattern();

    [GeneratedRegex(@"^[^\s@]+@[^\s@]+\.[^\s@]+$")]
    private static partial Regex EmailPattern();
}
