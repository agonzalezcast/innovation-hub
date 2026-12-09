using InnovationHubApi.Dtos;
using InnovationHubApi.Servicios;
using Microsoft.AspNetCore.Mvc;
namespace InnovationHubApi.Controllers;
[ApiController]
public class RequestsController(RequestsService service, AuthService auth) : ControllerBase
{
    [HttpPost("api/requests")] public async Task<IActionResult> Create(RequestCreateDto dto) => StatusCode(201,await service.Create(dto,(await auth.CurrentAsync(Request.Headers.Authorization))!));
    [HttpGet("api/requests/mine")] public async Task<IActionResult> Mine([FromQuery] string? status,[FromQuery] int page=1,[FromQuery] int size=12) => Ok(await service.Mine((await auth.CurrentAsync(Request.Headers.Authorization))!,status,page,size));
    [HttpGet("api/initiatives/{id}/requests")] public async Task<IActionResult> Received(string id,[FromQuery] string? status,[FromQuery] int page=1,[FromQuery] int size=12) => Ok(await service.Received(id,(await auth.CurrentAsync(Request.Headers.Authorization))!,status,page,size));
    [HttpGet("api/requests/{id}")] public async Task<IActionResult> Get(string id) => Ok(await service.Get(id,(await auth.CurrentAsync(Request.Headers.Authorization))!));
    [HttpPut("api/requests/{id}")] public async Task<IActionResult> Update(string id, RequestUpdateDto dto) => Ok(await service.Update(id,dto,(await auth.CurrentAsync(Request.Headers.Authorization))!));
    [HttpPatch("api/requests/{id}/{operation}")] public async Task<IActionResult> Transition(string id,string operation) => Ok(await service.Transition(id,operation,(await auth.CurrentAsync(Request.Headers.Authorization))!));
}
