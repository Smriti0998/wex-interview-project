using Microsoft.AspNetCore.Mvc;
using WexPurchaseExchange.Api.Contracts;
using WexPurchaseExchange.Api.Services;

namespace WexPurchaseExchange.Api.Controllers;

[ApiController]
[Route("api/purchases")]
[Produces("application/json")]
public sealed class PurchasesController : ControllerBase
{
    private readonly IPurchaseService purchaseService;
    private readonly IConversionService conversionService;

    public PurchasesController(IPurchaseService purchaseService, IConversionService conversionService)
    {
        this.purchaseService = purchaseService;
        this.conversionService = conversionService;
    }

    [HttpPost(Name = "CreatePurchase")]
    [ProducesResponseType<PurchaseResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PurchaseResponse>> CreatePurchaseAsync(
        CreatePurchaseRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var purchase = await purchaseService.CreateAsync(request, cancellationToken);
            return CreatedAtRoute("GetPurchase", new { id = purchase.Id }, purchase);
        }
        catch (PurchaseValidationException exception)
        {
            return BadRequest(new ValidationProblemDetails(exception.Errors)
            {
                Title = "Invalid purchase transaction.",
                Status = StatusCodes.Status400BadRequest
            });
        }
    }

    [HttpGet("search", Name = "SearchPurchases")]
    [ProducesResponseType<IReadOnlyList<PurchaseResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PurchaseResponse>>> SearchPurchasesAsync(
        [FromQuery] string? description,
        [FromQuery] DateOnly? transactionDate,
        CancellationToken cancellationToken)
    {
        var purchases = await purchaseService.SearchAsync(description, transactionDate, cancellationToken);
        return Ok(purchases);
    }

    [HttpGet("{id}", Name = "GetPurchase")]
    [ProducesResponseType<PurchaseResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PurchaseResponse>> GetPurchaseAsync(
        string id,
        CancellationToken cancellationToken)
    {
        var purchase = await purchaseService.GetAsync(id, cancellationToken);
        if (purchase is null)
        {
            return PurchaseNotFound(id);
        }

        return Ok(purchase);
    }

    [HttpPut("{id}", Name = "UpdatePurchase")]
    [ProducesResponseType<PurchaseResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PurchaseResponse>> UpdatePurchaseAsync(
        string id,
        UpdatePurchaseRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var purchase = await purchaseService.UpdateAsync(id, request, cancellationToken);
            if (purchase is null)
            {
                return PurchaseNotFound(id);
            }

            return Ok(purchase);
        }
        catch (PurchaseValidationException exception)
        {
            return BadRequest(new ValidationProblemDetails(exception.Errors)
            {
                Title = "Invalid purchase transaction.",
                Status = StatusCodes.Status400BadRequest
            });
        }
    }

    [HttpDelete("{id}", Name = "DeletePurchase")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeletePurchaseAsync(
        string id,
        CancellationToken cancellationToken)
    {
        var deleted = await purchaseService.DeleteAsync(id, cancellationToken);
        if (!deleted)
        {
            return PurchaseNotFound(id);
        }

        return NoContent();
    }

    [HttpGet("{id}/conversion", Name = "ConvertPurchase")]
    [ProducesResponseType<ConvertedPurchaseResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ConvertedPurchaseResponse>> ConvertPurchaseAsync(
        string id,
        [FromQuery] string country,
        CancellationToken cancellationToken)
    {
        try
        {
            var converted = await conversionService.ConvertAsync(id, country, cancellationToken);
            if (converted is null)
            {
                return PurchaseNotFound(id);
            }

            return Ok(converted);
        }
        catch (ConversionUnavailableException exception)
        {
            return Problem(
                title: "Purchase cannot be converted.",
                detail: exception.Message,
                statusCode: StatusCodes.Status422UnprocessableEntity,
                extensions: new Dictionary<string, object?> { ["code"] = ProblemCodes.ConversionUnavailable });
        }
    }

    private ActionResult PurchaseNotFound(string id)
    {
        return Problem(
            title: "Purchase not found.",
            detail: $"No purchase exists with identifier {id}.",
            statusCode: StatusCodes.Status404NotFound,
            extensions: new Dictionary<string, object?> { ["code"] = ProblemCodes.PurchaseNotFound });
    }
}
