using CLIWEB_EuBank_RESTDOTNET_GR08.Services;

// ============================================================================
//  CLIWEB_EuBank_RESTDOTNET_GR08 - Portal Web ASP.NET Core MVC (puerto 5250)
//  Consume la API RESTful EurekaBank (/api/coreBancario) con HttpClient + JSON.
//  Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
// ============================================================================

var builder = WebApplication.CreateBuilder(args);

// Configuracion por equipo, fuera de git (%APPDATA%\EurekaBankGR08\portal_TG24_REST_DOTNET.json): la escribe
// CONFIGURAR_IP_CLIENTES.ps1 con RestServices:BaseUrl y ProxyTarget cuando este portal usa el servidor REST de otro
// equipo de la red local. Si no existe, se usa appsettings.json (localhost:5000), que queda igual en el repositorio.
string carpetaUsuario = Environment.GetEnvironmentVariable("APPDATA") is { Length: > 0 } appData
    ? appData : Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
builder.Configuration.AddJsonFile(
    Path.Combine(carpetaUsuario, "EurekaBankGR08", "portal_TG24_REST_DOTNET.json"),
    optional: true, reloadOnChange: false);

builder.Services.AddControllersWithViews();
// Singleton: un unico HttpClient reutilizado para todas las peticiones a la API REST
builder.Services.AddSingleton<IEurekaBankRestService, EurekaBankRestService>();

// MASHUP: cliente de /api/mashup, Frankfurter (tipos de cambio) y QRCoder (imagen del QR)
builder.Services.AddHttpClient<CLIWEB_EuBank_RESTDOTNET_GR08.Services.Mashup.MashupApiClient>();
builder.Services.AddHttpClient<CLIWEB_EuBank_RESTDOTNET_GR08.Services.Mashup.TipoCambioService>();
builder.Services.AddSingleton<CLIWEB_EuBank_RESTDOTNET_GR08.Services.Mashup.QRGeneratorService>();
// Importes de formularios MASHUP: <input type="number"> envia "25.50" (cultura invariante)
builder.Services.Configure<Microsoft.AspNetCore.Mvc.MvcOptions>(o =>
    o.ModelBinderProviders.Insert(0, new CLIWEB_EuBank_RESTDOTNET_GR08.Filters.DecimalInvarianteModelBinderProvider()));

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy => policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

// Sesiones (usuario autenticado y cuenta principal)
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddHttpClient("RestProxy").ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();

// Proxy transparente hacia la API REST (/api/coreBancario y /api/mashup -> servidor Kestrel :5000).
// Permite que el cliente movil (incluido su MASHUP) use la URL del portal: tunel Cloudflare o http://IP:5250.
string proxyTarget = (app.Configuration["RestServices:ProxyTarget"] ?? "http://localhost:5000").TrimEnd('/');
app.Use(async (context, next) =>
{
    if (!context.Request.Path.StartsWithSegments("/api/coreBancario") && !context.Request.Path.StartsWithSegments("/api/mashup"))
    {
        await next();
        return;
    }

    var client = context.RequestServices.GetRequiredService<IHttpClientFactory>().CreateClient("RestProxy");
    var targetUri = new Uri($"{proxyTarget}{context.Request.Path}{context.Request.QueryString}");
    using var requestMessage = new HttpRequestMessage(new HttpMethod(context.Request.Method), targetUri);

    if (context.Request.ContentLength > 0 || !string.IsNullOrEmpty(context.Request.ContentType))
    {
        requestMessage.Content = new StreamContent(context.Request.Body);
        if (!string.IsNullOrEmpty(context.Request.ContentType))
        {
            requestMessage.Content.Headers.TryAddWithoutValidation("Content-Type", context.Request.ContentType);
        }
    }

    try
    {
        using var responseMessage = await client.SendAsync(requestMessage, HttpCompletionOption.ResponseHeadersRead, context.RequestAborted);
        context.Response.StatusCode = (int)responseMessage.StatusCode;
        if (responseMessage.Content.Headers.ContentType != null)
        {
            context.Response.ContentType = responseMessage.Content.Headers.ContentType.ToString();
        }
        await responseMessage.Content.CopyToAsync(context.Response.Body);
    }
    catch (HttpRequestException ex)
    {
        context.Response.StatusCode = StatusCodes.Status502BadGateway;
        await context.Response.WriteAsJsonAsync(new { error = $"Servidor REST no disponible en {proxyTarget}: {ex.Message}" });
    }
});

app.UseRouting();
app.UseCors("AllowAll");
app.UseSession();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Auth}/{action=Login}/{id?}");

app.Logger.LogInformation("API REST configurada: {Url}", app.Services.GetRequiredService<IEurekaBankRestService>().CurrentServerUrl);

app.Run();
