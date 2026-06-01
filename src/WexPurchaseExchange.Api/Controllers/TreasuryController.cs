using Microsoft.AspNetCore.Mvc;
using WexPurchaseExchange.Api.Contracts;
using WexPurchaseExchange.Api.External;

namespace WexPurchaseExchange.Api.Controllers;

[ApiController]
[Route("api/treasury")]
[Produces("application/json")]
public sealed class TreasuryController : ControllerBase
{
    private readonly ITreasuryExchangeRateClient client;

    public TreasuryController(ITreasuryExchangeRateClient client)
    {
        this.client = client;
    }

    [HttpGet("countries", Name = "GetTreasuryCountries")]
    [ProducesResponseType<IReadOnlyList<TreasuryCountryResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TreasuryCountryResponse>>> GetCountriesAsync(
        CancellationToken cancellationToken)
    {
        var countries = await client.GetCountriesAsync(cancellationToken);
        return Ok(countries
            .Select(country => new TreasuryCountryResponse(country.Country, country.Currency))
            .ToArray());
    }
}
