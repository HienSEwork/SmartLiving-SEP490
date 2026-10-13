namespace SmartLiving.Api.Common;

/// <summary>Signed-in user performing an action (id from the <c>sub</c> claim, role from the <c>role</c> claim).</summary>
public sealed record Actor(Guid UserId, string Role);
