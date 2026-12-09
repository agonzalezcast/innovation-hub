using InnovationHubApi.Datos;
using InnovationHubApi.Servicios;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("InnovationHub")
    ?? throw new InvalidOperationException("Configure ConnectionStrings:InnovationHub con User Secrets.");
var clientOrigin = builder.Configuration["ClientOrigin"] ?? "http://localhost:5173";
builder.Services.AddDbContext<InnovationHubContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddScoped<SkillsService>();
builder.Services.AddControllers();
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy.WithOrigins(clientOrigin)
    .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE").WithHeaders("Content-Type", "Authorization")));
var app = builder.Build();
app.UseExceptionHandler(handler => handler.Run(async context =>
{
    context.Response.StatusCode = 500;
    await context.Response.WriteAsJsonAsync(new { error = new { code = "INTERNAL_ERROR", message = "Ocurrió un error interno." } });
}));
app.UseCors();
app.MapControllers();
app.Run();
