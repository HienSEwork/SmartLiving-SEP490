namespace SmartLiving.Domain.Entities;

/// <summary>Administrator-maintained discovery category (FE-18), e.g. pharmacy, laundry.</summary>
public sealed class ServiceCategory
{
    public Guid Id { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Icon { get; private set; }
    public int SortOrder { get; private set; }
    public bool IsActive { get; private set; } = true;

    private ServiceCategory() { }

    public void Update(string code, string name, string? icon, int sortOrder, bool isActive)
    {
        Code = code; Name = name; Icon = icon; SortOrder = sortOrder; IsActive = isActive;
    }

    public ServiceCategory(Guid id, string code, string name, string? icon, int sortOrder)
    {
        Id = id; Code = code; Name = name; Icon = icon; SortOrder = sortOrder;
    }
}
