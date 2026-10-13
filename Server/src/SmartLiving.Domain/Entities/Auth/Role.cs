namespace SmartLiving.Domain.Entities;

/// <summary>RBAC reference data (FE-20). <see cref="User.Role"/> references <see cref="Code"/>.</summary>
public sealed class Role
{
    public Guid Id { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }

    private Role() { }

    public Role(Guid id, string code, string name, string? description)
    {
        Id = id; Code = code; Name = name; Description = description;
    }
}
