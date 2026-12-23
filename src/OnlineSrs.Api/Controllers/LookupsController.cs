using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Services;

namespace OnlineSrs.Api.Controllers;

/// <summary>Reference lists for forms. Any signed-in user can read them.</summary>
[ApiController]
[Route("api/lookups")]
[Authorize]
public class LookupsController(ILookupService lookups) : ControllerBase
{
    /// <summary>Lists the regions (US-03).</summary>
    [HttpGet("regions")]
    [ProducesResponseType(typeof(IReadOnlyList<RegionResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RegionResponse>>> Regions(CancellationToken ct) =>
        Ok(await lookups.RegionsAsync(ct));

    /// <summary>Lists the zones of one region (US-03).</summary>
    /// <response code="404">The region does not exist.</response>
    [HttpGet("regions/{regionId:range(0,255)}/zones")]
    [ProducesResponseType(typeof(IReadOnlyList<ZoneResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ZoneResponse>>> Zones(byte regionId, CancellationToken ct) =>
        Ok(await lookups.ZonesAsync(regionId, ct));

    /// <summary>Lists the document types (US-06, US-18).</summary>
    [HttpGet("document-types")]
    [ProducesResponseType(typeof(IReadOnlyList<DocumentTypeResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DocumentTypeResponse>>> DocumentTypes(CancellationToken ct) =>
        Ok(await lookups.DocumentTypesAsync(ct));
}
