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
        // Every new station is vouched for: it needs a one-time code from an administrator or a verified owner.
        var code = new string((request.InvitationCode ?? string.Empty).Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
        if (code.Length == 0) throw ServiceProviderRules.Invalid("invitationCode", "Vui lòng nhập mã mời do chủ trọ hoặc quản trị viên cung cấp.");
        var matches = await invitations.FindAsync(i => i.Code == code, cancellationToken);
        var match = matches.Count == 0 ? null : matches[0];
        var invitation = match is null ? null : await invitations.GetByIdAsync(match.Id, cancellationToken);
        if (invitation is null || !invitation.IsUsable(now))
            throw ServiceProviderRules.Invalid("invitationCode", "Mã mời không đúng, đã được dùng hoặc đã hết hạn.");
        var entity = new ServiceProvider(Guid.NewGuid(), userId, request.BusinessName.Trim(), request.Phone.Trim(),
            request.Address.Trim(), request.Latitude, request.Longitude, now);
        ServiceProviderRules.Apply(entity, request, now);
        entity.SetInviter(invitation.InvitedBy);
        invitation.Use(entity.Id, now);
        await serviceProviderRepository.AddAsync(entity, cancellationToken);
        try { await unitOfWork.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        { throw ServiceProviderRules.Duplicate(); }
        return mapper.Map<ServiceProviderResponse>(entity);
    }
}
