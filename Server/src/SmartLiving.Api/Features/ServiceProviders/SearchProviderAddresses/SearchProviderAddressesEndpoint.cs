using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.ServiceProviders;

/// <summary>Explicit address lookup for provider location entry, using the shared Maps adapter.</summary>
[ApiController]
[Tags("ServiceProviders")]
[Route("api/v1/providers/addresses")]
[Authorize(Roles = AppRoles.Provider + "," + AppRoles.Admin)]
[Produces("application/json")]
public sealed class SearchProviderAddressesEndpoint(SearchProviderAddressesHandler handler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ProviderAddressResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Handle([FromQuery] string? query, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(query, cancellationToken);
        return result.Available ? Ok(ApiResponse.Ok(result.Addresses)) : StatusCode(StatusCodes.Status503ServiceUnavailable,
            ErrorResponse.From("ADDRESS_SEARCH_UNAVAILABLE", "Chưa tìm được địa chỉ lúc này. Bạn vẫn có thể nhập địa chỉ chi tiết và chọn điểm trên bản đồ."));
    }
}
