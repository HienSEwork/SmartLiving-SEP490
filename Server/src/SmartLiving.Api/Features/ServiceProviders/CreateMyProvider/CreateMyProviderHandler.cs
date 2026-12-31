using AutoMapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;
using ServiceProvider = SmartLiving.Domain.Entities.ServiceProvider;

namespace SmartLiving.Api.Features.ServiceProviders;

public sealed class CreateMyProviderHandler(
    IServiceProviderRepository serviceProviderRepository, IGenericRepository<ProviderInvitation> invitations,
    IUnitOfWork unitOfWork, IMapper mapper, TimeProvider clock)
{
    public async Task<ServiceProviderResponse> HandleAsync(Guid userId, SaveProviderProfileRequest request, CancellationToken cancellationToken)
    {
        ServiceProviderRules.Validate(request);
        if (await serviceProviderRepository.AnyAsync(p => p.UserId == userId, cancellationToken)) throw ServiceProviderRules.Duplicate();
        var now = clock.GetUtcNow().UtcDateTime;
        // A provider registers on its own and is checked by an administrator before anyone sees it. A code from an
        // administrator is optional and only records who referred the provider.
        var code = new string((request.InvitationCode ?? string.Empty).Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
        ProviderInvitation? invitation = null;
        if (code.Length > 0)
        {
            var matches = await invitations.FindAsync(i => i.Code == code, cancellationToken);
            invitation = matches.Count == 0 ? null : await invitations.GetByIdAsync(matches[0].Id, cancellationToken);
            if (invitation is null || !invitation.IsUsable(now))
                throw ServiceProviderRules.Invalid("invitationCode", "Mã mời không đúng, đã được dùng hoặc đã hết hạn.");
        }
        var entity = new ServiceProvider(Guid.NewGuid(), userId, request.BusinessName.Trim(), request.Phone.Trim(),
            request.Address?.Trim() ?? string.Empty, request.Latitude, request.Longitude, now);
        ServiceProviderRules.Apply(entity, request, now);
        if (invitation is not null)
        {
            entity.SetInviter(invitation.InvitedBy);
            invitation.Use(entity.Id, now);
        }
        await serviceProviderRepository.AddAsync(entity, cancellationToken);
        try { await unitOfWork.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        { throw ServiceProviderRules.Duplicate(); }
        return mapper.Map<ServiceProviderResponse>(entity);
    }
}
