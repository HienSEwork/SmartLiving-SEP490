namespace SmartLiving.Api.Features.Occupancies;

/// <summary>The temporary-residence registration of a current stay; empty clears it.</summary>
public sealed record UpdateTemporaryResidenceRequest(string? Note = null);
