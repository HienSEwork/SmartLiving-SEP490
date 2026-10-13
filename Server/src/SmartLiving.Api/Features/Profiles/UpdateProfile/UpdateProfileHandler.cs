using System.Globalization;
using AutoMapper;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Profiles;

public sealed class UpdateProfileHandler(
    IUserRepository userRepository, ProfileStoreService store, IUnitOfWork unitOfWork, TimeProvider clock, IMapper mapper)
{
    private const int MinNameLength = 2;
    private const int MaxNameLength = 150;
    private const int MinAddressLength = 5;
    private const int MaxAddressLength = 300;
    private const int MinAge = 16;
    private const int MaxAge = 120;

    private static readonly HashSet<char> NameSymbols = [' ', '.', ',', '\'', '(', ')', '&', '-'];
    private static readonly string[] Genders = [Gender.Male, Gender.Female, Gender.Other];

    /// <exception cref="BusinessException">MSG02 / MSG03 when a field is missing or invalid (BR-07).</exception>
    public async Task<ProfileResponse> HandleAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        if (request is null)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", "The request body is required.");
        }
        var now = clock.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(now);

        // BR-07: display name 2-150 characters, letters required; digits and . , ' ( ) & - allowed (business names).
        var displayName = ProfileValidation.CollapseSpaces(request.DisplayName);
        if (string.IsNullOrEmpty(displayName))
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", "The display name field is required.", "displayName");
        }
        if (displayName.Length is < MinNameLength or > MaxNameLength)
        {
            throw ProfileValidation.Invalid("displayName", $"Display name must be {MinNameLength}-{MaxNameLength} characters.");
        }
        if (!displayName.All(c => char.IsLetterOrDigit(c) || char.GetUnicodeCategory(c) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark || NameSymbols.Contains(c))
            || !displayName.Any(char.IsLetter))
        {
            throw ProfileValidation.Invalid("displayName", "Display name may only contain letters, digits, spaces and . , ' ( ) & -");
        }

        // BR-07: Vietnamese phone number, 0xxxxxxxxx or +84xxxxxxxxx (spaces, dots and dashes are ignored).
        var phone = ProfileValidation.NormalizePhone(request.Phone);
        if (phone is not null && !ProfileValidation.IsValidPhone(phone))
        {
            throw ProfileValidation.Invalid("phone", "Phone must be a Vietnamese number: 0 or +84 followed by 9 digits.");
        }

        if (request.DateOfBirth is { } dob)
        {
            if (dob > today)
            {
                throw ProfileValidation.Invalid("dateOfBirth", "Date of birth cannot be in the future.");
            }
            if (dob > today.AddYears(-MinAge) || dob < today.AddYears(-MaxAge))
            {
                throw ProfileValidation.Invalid("dateOfBirth", $"Age must be between {MinAge} and {MaxAge} years.");
            }
        }

        var gender = string.IsNullOrWhiteSpace(request.Gender) ? null
            : Genders.FirstOrDefault(g => string.Equals(g, request.Gender.Trim(), StringComparison.OrdinalIgnoreCase))
              ?? throw ProfileValidation.Invalid("gender", "Gender must be Male, Female or Other.");

        var address = ProfileValidation.CollapseSpaces(request.Address);
        if (string.IsNullOrEmpty(address))
        {
            address = null;
        }
        else if (address.Length is < MinAddressLength or > MaxAddressLength)
        {
            throw ProfileValidation.Invalid("address", $"Address must be {MinAddressLength}-{MaxAddressLength} characters.");
        }
        else if (address.Any(c => char.IsControl(c) || c is '<' or '>'))
        {
            throw ProfileValidation.Invalid("address", "Address contains characters that are not allowed.");
        }

        var user = await userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw BusinessException.NotFound("user");
        var profile = await store.GetOrCreateProfileAsync(userId, now, cancellationToken);
        user.UpdateContact(displayName, phone, now);
        profile.Update(profile.AvatarUrl, request.DateOfBirth, gender, address, now);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return mapper.Map<ProfileResponse>(new UserWithProfile(user, profile));
    }
}
