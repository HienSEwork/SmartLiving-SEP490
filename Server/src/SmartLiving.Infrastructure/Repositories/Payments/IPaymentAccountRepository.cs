using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-23 data access for <see cref="PaymentAccount"/> (key: Mini-House id).</summary>
public interface IPaymentAccountRepository : IGenericRepository<PaymentAccount>
{
    /// <summary>The active Mini-Houses of <paramref name="ownerId"/> with their receiving account, if any (not tracked).</summary>
    Task<IReadOnlyList<PaymentAccountRow>> ListForOwnerAsync(Guid ownerId, CancellationToken cancellationToken);

    /// <summary>Receiving account of a Mini-House, or null when the owner has not set one (not tracked).</summary>
    Task<PaymentAccount?> FindForMiniHouseAsync(Guid miniHouseId, CancellationToken cancellationToken);
}

/// <summary>A Mini-House and its receiving account (null when not set yet).</summary>
public sealed record PaymentAccountRow(Guid MiniHouseId, string MiniHouseName, PaymentAccount? Account);
