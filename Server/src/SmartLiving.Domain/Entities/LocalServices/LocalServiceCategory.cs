namespace SmartLiving.Domain.Entities;

/// <summary>A category a service belongs to besides its main one (FE-18).</summary>
public sealed class LocalServiceCategory
{
    public Guid CategoryId { get; private set; }

    private LocalServiceCategory() { }

    public LocalServiceCategory(Guid categoryId) => CategoryId = categoryId;
}
