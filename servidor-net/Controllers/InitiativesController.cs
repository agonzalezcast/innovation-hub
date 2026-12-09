using InnovationHubApi.Dtos;
using InnovationHubApi.Servicios;
using Microsoft.AspNetCore.Mvc;
namespace InnovationHubApi.Controllers;
[ApiController, Route("api/initiatives")]

public class InitiativesController(InitiativesService service, AuthService auth) : ControllerBase
{
    [HttpGet] public async Task<IActionResult> List([FromQuery] string? type, [FromQuery] string? category, [FromQuery] string? skill, [FromQuery] string? q, [FromQuery] int page=1, [FromQuery] int size=12) => Ok(await service.ListAsync(await auth.CurrentAsync(Request.Headers.Authorization,false),type,category,skill,q,page,size,false));
    [HttpGet("mine")] public async Task<IActionResult> Mine([FromQuery] int page=1, [FromQuery] int size=12) => Ok(await service.ListAsync(await auth.CurrentAsync(Request.Headers.Authorization),null,null,null,null,page,size,true));
    [HttpGet("{id}")] public async Task<IActionResult> Get(string id) => Ok(await service.GetAsync(id,await auth.CurrentAsync(Request.Headers.Authorization,false)));
    [HttpPost] public async Task<IActionResult> Create(InitiativeInput dto) => StatusCode(201,await service.CreateAsync(dto,(await auth.CurrentAsync(Request.Headers.Authorization))!));
    [HttpPut("{id}")] public async Task<IActionResult> Update(string id, InitiativeInput dto) => Ok(await service.UpdateAsync(id,dto,(await auth.CurrentAsync(Request.Headers.Authorization))!));
    [HttpDelete("{id}")] public async Task<IActionResult> Delete(string id) { await service.DeleteAsync(id,(await auth.CurrentAsync(Request.Headers.Authorization))!); return NoContent(); }
}
