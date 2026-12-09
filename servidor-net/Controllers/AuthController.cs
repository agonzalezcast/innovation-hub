using InnovationHubApi.Dtos;
using InnovationHubApi.Servicios;
using Microsoft.AspNetCore.Mvc;
namespace InnovationHubApi.Controllers;
[ApiController, Route("api/auth")]

public class AuthController(AuthService auth) : ControllerBase
{
    [HttpPost("register")] public async Task<IActionResult> Register(RegisterDto dto) => StatusCode(201, await auth.RegisterAsync(dto));
    [HttpPost("login")] public async Task<IActionResult> Login(LoginDto dto) => Ok(await auth.LoginAsync(dto));
    [HttpGet("me")] public async Task<IActionResult> Me() => Ok(await auth.RepresentAsync((await auth.CurrentAsync(Request.Headers.Authorization))!));
    [HttpPost("logout")] public async Task<IActionResult> Logout() { await auth.LogoutAsync(Request.Headers.Authorization); return NoContent(); }
}
