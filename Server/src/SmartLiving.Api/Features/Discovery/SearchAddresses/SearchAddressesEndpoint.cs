using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Discovery;

/// <summary>Explicit address lookup in Vietnam using the configured OpenStreetMap geocoder; no autocomplete.</summary>
[ApiController]
[Tags("Discovery")]
[Route("api/v1/discovery/addresses")]
[Authorize(Roles = AppRoles.Resident + "," + AppRoles.Owner + "," + AppRoles.Admin)]
[Produces("application/json")]
public sealed class SearchAddressesEndpoint(SearchAddressesHandler handler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<DiscoveryAddressResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Handle([FromQuery] string? query, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(query, cancellationToken);
        return result.Available ? Ok(ApiResponse.Ok(result.Addresses)) : StatusCode(StatusCodes.Status503ServiceUnavailable,
            ErrorResponse.From("ADDRESS_SEARCH_UNAVAILABLE", "Chưa tìm được địa chỉ lúc này. Bạn có thể chọn điểm trên bản đồ hoặc dùng vị trí của mình."));
    }
}
