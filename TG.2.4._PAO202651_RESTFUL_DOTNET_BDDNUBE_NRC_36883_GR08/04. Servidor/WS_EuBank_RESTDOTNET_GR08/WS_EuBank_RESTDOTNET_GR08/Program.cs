using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WS_EuBank_RESTDOTNET_GR08.Data;
using WS_EuBank_RESTDOTNET_GR08.DB;
using WS_EuBank_RESTDOTNET_GR08.Services;
using WS_EuBank_RESTDOTNET_GR08.Services.Mashup;

// ============================================================================
//  WS_EuBank_RESTDOTNET_GR08 - Servicio Web RESTful EurekaBank (ASP.NET Core Web API)
//  Kestrel en el puerto 5000 -> Microsoft SQL Server 2019 Express (AWS RDS)
//  Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883 - PAO 202651
// ============================================================================

var builder = WebApplication.CreateBuilder(args);

// Escuchar en todas las interfaces para que otras PCs / celulares de la LAN puedan consumir la API.
// Se puede sobreescribir con la variable ASPNETCORE_URLS o el argumento --urls.
if (string.IsNullOrWhiteSpace(builder.Configuration["urls"]))
{
    builder.WebHost.UseUrls("http://0.0.0.0:5000");
}

AccesoDB.ConfiguredConnectionString = builder.Configuration.GetConnectionString("EurekaBankDB");

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(o =>
    {
        // Igual que TG.2.3: un cuerpo invalido devuelve 200 con success=false (lo resuelve el controlador).
        o.SuppressModelStateInvalidFilter = true;
    });
// System.Text.Json con camelCase (comportamiento por defecto de ASP.NET Core).

builder.Services.AddScoped<EurekaService>();

// MASHUP (pagos QR y agencias): Entity Framework Core con el proveedor Microsoft.EntityFrameworkCore.SqlServer.
// Misma cadena de conexion que AccesoDB (variable EUREKABANK_AWS_CONNECTION_STRING -> appsettings -> respaldo).
builder.Services.AddDbContext<EurekaBankContext>(options =>
    options.UseSqlServer(AccesoDB.ObtenerConnectionString()));
builder.Services.AddScoped<PerfilService>();
builder.Services.AddScoped<EstablecimientoService>();
builder.Services.AddScoped<SolicitudQRService>();
builder.Services.AddScoped<PagoQRService>();
builder.Services.AddScoped<AgenciaService>();

builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

app.UseCors();

app.MapGet("/", () => Results.Ok(new
{
    servicio = "EurekaBank RESTful .NET - WS_EuBank_RESTDOTNET_GR08",
    grupo = "GR08 - NRC 36883 (Gustavo Molina / Daniela Tituaña)",
    baseUri = "/api/coreBancario",
    baseDatos = AccesoDB.ObtenerHost(),
    endpoints = new[]
    {
        "POST /api/coreBancario/login",
        "GET  /api/coreBancario/cuentas",
        "GET  /api/coreBancario/cuenta/{cuenta}",
        "GET  /api/coreBancario/movimientos/{cuenta}",
        "POST /api/coreBancario/deposito",
        "POST /api/coreBancario/retiro",
        "POST /api/coreBancario/transferencia"
    },
    mashup = new[]
    {
        "GET  /api/mashup/perfil/{usuario}",
        "GET  /api/mashup/cuentas/{usuario}",
        "GET  /api/mashup/establecimientos?usuario=",
        "POST /api/mashup/establecimientos",
        "PUT  /api/mashup/establecimientos/{id}/estado",
        "POST /api/mashup/solicitudes",
        "GET  /api/mashup/solicitudes?usuario=",
        "GET  /api/mashup/solicitudes/{token}?usuario=",
        "POST /api/mashup/solicitudes/{token}/cancelacion",
        "POST /api/mashup/pagos",
        "GET  /api/mashup/pagos/{referencia}?usuario=",
        "GET  /api/mashup/pagos?usuario=&cuenta=",
        "GET  /api/mashup/agencias"
    }
}));

app.MapControllers();

app.Logger.LogInformation("Base de datos configurada: {Host}", AccesoDB.ObtenerHost());

app.Run();
