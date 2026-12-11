using SmartLiving.Api.Common;

namespace SmartLiving.Api.Features.Technicians;

public sealed class GetMyTechnicianProfileHandler(MyTechnicianProfileService profiles)
{
    /// <summary>An account that is not in any roster yet gets an empty team list, so it can still see its invitations.</summary>
    public Task<MyTechnicianProfileResponse> HandleAsync(Actor actor, CancellationToken cancellationToken) =>
        profiles.ReadAsync(actor, cancellationToken);
}
