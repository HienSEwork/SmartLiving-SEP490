namespace SmartLiving.Domain.Entities;

public static class Gender
{
    public const string Male = "Male";
    public const string Female = "Female";
    public const string Other = "Other";
}

/// <summary>FE-02 personal profile, 1–1 with <see cref="User"/>. Display name and phone stay on Users (used by auth).</summary>
public sealed class UserProfile
{
    public Guid UserId { get; private set; }
    public string? AvatarUrl { get; private set; }
    public DateOnly? DateOfBirth { get; private set; }
    public string? Gender { get; private set; }
    public string? Address { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private UserProfile() { }

    public UserProfile(Guid userId, DateTime now)
    {
        UserId = userId; UpdatedAt = now;
    }

    public void Update(string? avatarUrl, DateOnly? dateOfBirth, string? gender, string? address, DateTime now)
    {
        AvatarUrl = avatarUrl; DateOfBirth = dateOfBirth; Gender = gender; Address = address; UpdatedAt = now;
    }
}
