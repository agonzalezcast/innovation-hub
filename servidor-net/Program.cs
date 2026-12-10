using InnovationHubApi.Datos;
using InnovationHubApi.Servicios;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("InnovationHub")
    ?? throw new InvalidOperationException("Configure ConnectionStrings:InnovationHub con User Secrets.");
var clientOrigin = builder.Configuration["ClientOrigin"] ?? "http://localhost:5173";

builder.Services.AddDbContext<InnovationHubContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddScoped<SkillsService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<InitiativesService>();
builder.Services.AddScoped<RequestsService>();
builder.Services.AddControllers().ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = _ => new BadRequestObjectResult(new { error = new { code = "VALIDATION_ERROR", message = "Los datos enviados no son válidos" } }));
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy.WithOrigins(clientOrigin)
    .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE").WithHeaders("Content-Type", "Authorization")));


var app = builder.Build();
app.UseExceptionHandler(handler => handler.Run(async context =>
{
    var error = context.Features.Get<IExceptionHandlerFeature>()?.Error as ApiException;
    var cause = context.Features.Get<IExceptionHandlerFeature>()?.Error;
    var duplicate = cause is DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 } };
    context.Response.StatusCode = error?.Status ?? (duplicate ? 409 : 500);
    await context.Response.WriteAsJsonAsync(new { error = new { code = error?.Code ?? (duplicate ? "CONFLICT" : "INTERNAL_ERROR"), message = error?.Message ?? (duplicate ? "El registro ya existe." : "Ocurrió un error interno.") } });
}));
app.UseCors();
app.MapControllers();
app.Run();
