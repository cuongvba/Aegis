using System.Collections.Generic;
using Aegis.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aegis.API.Controllers;

/// <summary>
/// Exposes "One Core - Two Worlds" runtime capabilities (SOVEREIGN_VAULT vs NANO_LITE)
/// and PII-sanitized 1-for-100 Commons Pack exchange endpoints.
/// </summary>
[ApiController]
[Route("api/system")]
public class SystemCapabilitiesController : ControllerBase
{
    private readonly AegisRuntimeProfile _runtimeProfile;

    public SystemCapabilitiesController(AegisRuntimeProfile runtimeProfile)
    {
        _runtimeProfile = runtimeProfile;
    }

    [HttpGet("capabilities")]
    [AllowAnonymous]
    public ActionResult<SystemCapabilitiesSnapshot> GetCapabilities()
    {
        return Ok(_runtimeProfile.ToSnapshot());
    }

    [HttpPost("commons/sanitize-export")]
    [Authorize]
    public ActionResult<AegisCommonsPack> SanitizeCommonsExport([FromBody] List<CommonsRawItem> items)
    {
        var pack = AegisRuntimeProfile.SanitizeForCommons(items ?? new List<CommonsRawItem>(), _runtimeProfile.WorldProfile.ToString());
        return Ok(pack);
    }

    [HttpPost("commons/import-preview")]
    [Authorize]
    public IActionResult PreviewCommonsImport([FromBody] AegisCommonsPack pack)
    {
        if (pack?.Items == null || pack.Items.Count == 0)
            return BadRequest(new { message = "Commons pack contains no items." });

        return Ok(new
        {
            pack.PackVersion,
            pack.SourceWorld,
            ValidatedCount = pack.Items.Count,
            TargetMode = _runtimeProfile.WorldProfile.ToString(),
            ReadyForOfflineIngest = true
        });
    }
}
