using InnovationHubApi.Datos;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var cadenaConexion = builder.Configuration
    .GetConnectionString("InnovationHub");

builder.Services.AddDbContext<InnovationHubContext>(opciones =>
    opciones.UseSqlServer(cadenaConexion));

var app = builder.Build();

app.MapGet("/", () => "Hello World!");

app.Run();