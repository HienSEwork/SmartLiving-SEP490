using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Maps;

namespace SmartLiving.Api.Features.ServiceProviders;

public sealed record ProviderAddressResponse(string Id, string Label, double Latitude, double Longitude);
public sealed record ProviderAddressSearchOutcome(bool Available, IReadOnlyList<ProviderAddressResponse> Addresses);

public sealed class SearchProviderAddressesHandler(IAddressSearchClient addresses)
{
    public async Task<ProviderAddressSearchOutcome> HandleAsync(string? query, CancellationToken cancellationToken)
    {
        var text = string.Join(' ', (query ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (text.Length is < 3 or > 180)
            throw new BusinessException(ErrorKind.Validation, "INVALID_ADDRESS_QUERY", "Nhập địa chỉ từ 3 đến 180 ký tự.", "query");
        var result = await addresses.SearchAsync(text, cancellationToken);
        return new(result.Available, result.Addresses.Select(address => new ProviderAddressResponse(
            address.Id, address.Label, address.Latitude, address.Longitude)).ToArray());
    }
}
