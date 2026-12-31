using AutoMapper;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Profiles;

public sealed class UpdateProfileHandler(
    IUserRepository userRepository, ProfileStoreService store, IUnitOfWork unitOfWork, TimeProvider clock, IMapper mapper)
{
    private const int MaxSpecialtyLength = 80;
    private const int MinAddressLength = 5;
    private const int MaxAddressLength = 300;
    private const int MinAge = 16;
    private const int MaxAge = 120;

    private static readonly string[] Genders = [Gender.Male, Gender.Female, Gender.Other];

    /// <exception cref="BusinessException">MSG02 / MSG03 when a field is missing or invalid (UC-08).</exception>
    public async Task<ProfileResponse> HandleAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        if (request is null)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", "Thiếu dữ liệu gửi lên.");
        }
        var now = clock.GetUtcNow().UtcDateTime;
        var today = VietnamTime.DateOf(now);

        // display name 2-150 characters, letters required; digits and . , ' ( ) & - allowed (business names).
        var displayName = ProfileValidation.CollapseSpaces(request.DisplayName);
        if (string.IsNullOrEmpty(displayName))
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", "Vui lòng nhập tên hiển thị.", "displayName");
        }
        if (PersonInfoRules.NameProblem(displayName, "Tên hiển thị") is { } nameProblem)
        {
            throw ProfileValidation.Invalid("displayName", nameProblem);
        }

        // Vietnamese phone number, 0xxxxxxxxx or +84xxxxxxxxx (spaces, dots and dashes are ignored).
        var phone = ProfileValidation.NormalizePhone(request.Phone);
        if (phone is not null && !ProfileValidation.IsValidPhone(phone))
        {
            throw ProfileValidation.Invalid("phone", PersonInfoRules.InvalidPhoneMessage);
        }

        if (request.DateOfBirth is { } dob)
        {
            if (dob > today)
            {
                throw ProfileValidation.Invalid("dateOfBirth", "Ngày sinh không được ở tương lai.");
            }
            if (dob > today.AddYears(-MinAge) || dob < today.AddYears(-MaxAge))
            {
                throw ProfileValidation.Invalid("dateOfBirth", $"Tuổi phải từ {MinAge} đến {MaxAge}.");
            }
        }

        var gender = string.IsNullOrWhiteSpace(request.Gender) ? null
            : Genders.FirstOrDefault(g => string.Equals(g, request.Gender.Trim(), StringComparison.OrdinalIgnoreCase))
              ?? throw ProfileValidation.Invalid("gender", "Giới tính phải là Nam, Nữ hoặc Khác.");

        var address = ProfileValidation.CollapseSpaces(request.Address);
        if (string.IsNullOrEmpty(address))
        {
            address = null;
        }
        else if (address.Length is < MinAddressLength or > MaxAddressLength)
        {
            throw ProfileValidation.Invalid("address", $"Địa chỉ thường trú phải dài {MinAddressLength}-{MaxAddressLength} ký tự.");
        }
        else if (address.Any(c => char.IsControl(c) || c is '<' or '>'))
        {
            throw ProfileValidation.Invalid("address", "Địa chỉ thường trú chứa ký tự không được phép.");
        }

        var user = await userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw BusinessException.NotFound("user");
        var profile = await store.GetOrCreateProfileAsync(userId, now, cancellationToken);
        // FE-14: a technician's name, phone and specialty are shown to every owner they work for, so their roster entries change
        // with the account, and the phone cannot be removed (owners call them about the work).
        var rosterEntries = await store.RosterEntriesAsync(user, cancellationToken);
        var specialty = rosterEntries is [var first, ..] ? first.Specialty : null;
        if (rosterEntries.Count > 0)
        {
            if (phone is null)
            {
                throw new BusinessException(ErrorKind.Validation, "MSG02", "Vui lòng nhập số điện thoại.", "phone");
            }
            var requested = ProfileValidation.CollapseSpaces(request.Specialty);
            if (!string.IsNullOrEmpty(requested))
            {
                specialty = requested.Length <= MaxSpecialtyLength
                    ? requested
                    : throw ProfileValidation.Invalid("specialty", $"Chuyên môn tối đa {MaxSpecialtyLength} ký tự.");
            }
        }
        user.UpdateContact(displayName, phone, now);
        foreach (var entry in rosterEntries)
        {
            entry.UpdateInfo(displayName, phone!, specialty!, now);
        }
        profile.Update(profile.AvatarUrl, request.DateOfBirth, gender, address, now);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return mapper.Map<ProfileResponse>(new UserWithProfile(user, profile, specialty));
    }
}
