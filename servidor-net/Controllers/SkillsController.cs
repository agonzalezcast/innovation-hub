using InnovationHubApi.Servicios;
using Microsoft.AspNetCore.Mvc;

namespace InnovationHubApi.Controllers;
[ApiController]
[Route("api/skills")]
public class SkillsController(SkillsService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        if (Request.Query["q"].Count > 1)
            return BadRequest(new { error = new { code = "VALIDATION_ERROR", message = "La búsqueda no es válida" } });
        return Ok(await service.ListarAsync(Request.Query["q"].FirstOrDefault(), cancellationToken));
    }
}
