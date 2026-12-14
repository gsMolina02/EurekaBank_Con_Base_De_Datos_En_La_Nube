using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CLIWEB_EuBank_RESTDOTNET_GR08.Models.Mashup;
using QRCoder;

namespace CLIWEB_EuBank_RESTDOTNET_GR08.Services.Mashup
{
    /// <summary>Error devuelto por /api/mashup ({ "mensaje": "..." }) o servidor no disponible (Status = 503).</summary>
    public class MashupApiException : Exception
    {
        public HttpStatusCode Status { get; }

        public MashupApiException(HttpStatusCode status, string mensaje) : base(mensaje)
        {
            Status = status;
        }
    }

    /// <summary>
    /// Cliente HTTP del recurso RESTful /api/mashup del servidor TG.2.4 (misma URL que la API del core:
    /// EUREKABANK_API_URL -> RestServices:BaseUrl (%APPDATA% o appsettings) -> servidor_ip.txt -> localhost:5000).
    /// </summary>
    public class MashupApiClient
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
        private readonly HttpClient _http;

        public MashupApiClient(HttpClient http, IConfiguration configuration)
        {
            string? envUrl = Environment.GetEnvironmentVariable("EUREKABANK_API_URL");
            string? cfgUrl = configuration["RestServices:BaseUrl"];
            string servidor = !string.IsNullOrWhiteSpace(envUrl) ? ServerConfig.Normalizar(envUrl)
                            : !string.IsNullOrWhiteSpace(cfgUrl) ? ServerConfig.Normalizar(cfgUrl)
                            : ServerConfig.ObtenerServidor();
            _http = http;
            _http.BaseAddress = new Uri(servidor + "/api/mashup/");
            _http.Timeout = TimeSpan.FromSeconds(30);
        }

        private static string E(string? v) => Uri.EscapeDataString(v ?? "");

        public Task<PerfilDto> PerfilAsync(string usuario) => Get<PerfilDto>($"perfil/{E(usuario)}");
        public Task<List<CuentaClienteDto>> CuentasAsync(string usuario) => Get<List<CuentaClienteDto>>($"cuentas/{E(usuario)}");

        public Task<List<EstablecimientoDto>> EstablecimientosAsync(string usuario, bool soloActivos) =>
            Get<List<EstablecimientoDto>>($"establecimientos?usuario={E(usuario)}&soloActivos={soloActivos.ToString().ToLowerInvariant()}");
        public Task<EstablecimientoDto> RegistrarEstablecimientoAsync(string usuario, RegistrarEstablecimientoViewModel m) =>
            Send<EstablecimientoDto>(HttpMethod.Post, "establecimientos", new
            {
                usuario, m.NombreComercial, m.IdentificacionTributaria, m.Direccion, m.Telefono, m.Correo, m.IdCuentaReceptora
            });
        public Task<EstablecimientoDto> CambiarEstadoEstablecimientoAsync(string usuario, long id, bool activo) =>
            Send<EstablecimientoDto>(HttpMethod.Put, $"establecimientos/{id}/estado", new { usuario, activo });

        public Task<SolicitudDto> CrearSolicitudAsync(string usuario, CrearSolicitudQRViewModel m) =>
            Send<SolicitudDto>(HttpMethod.Post, "solicitudes", new { usuario, m.IdEstablecimiento, m.Importe, m.Descripcion });
        public Task<List<SolicitudDto>> SolicitudesAsync(string usuario) => Get<List<SolicitudDto>>($"solicitudes?usuario={E(usuario)}");
        public Task<SolicitudDto> ResolverAsync(string usuario, string token) => Get<SolicitudDto>($"solicitudes/{E(token)}?usuario={E(usuario)}");
        public Task<SolicitudDto> CancelarSolicitudAsync(string usuario, string token) =>
            Send<SolicitudDto>(HttpMethod.Post, $"solicitudes/{E(token)}/cancelacion", new { usuario });

        /// <summary>El importe NO se envía: el servidor usa el registrado en la solicitud.</summary>
        public Task<PagoResultadoDto> PagarAsync(string usuario, string token, string cuentaOrigen, string idempotencyKey) =>
            Send<PagoResultadoDto>(HttpMethod.Post, "pagos", new { usuario, token, cuentaOrigen, idempotencyKey });
        public Task<ComprobanteDto> ComprobanteAsync(string usuario, string referencia) =>
            Get<ComprobanteDto>($"pagos/{E(referencia)}?usuario={E(usuario)}");
        public Task<List<ComprobanteDto>> HistorialAsync(string usuario, string? cuenta) =>
            Get<List<ComprobanteDto>>($"pagos?usuario={E(usuario)}" + (string.IsNullOrWhiteSpace(cuenta) ? "" : $"&cuenta={E(cuenta)}"));

        public Task<List<AgenciaDto>> AgenciasAsync() => Get<List<AgenciaDto>>("agencias");

        private Task<T> Get<T>(string ruta) => Send<T>(HttpMethod.Get, ruta, null);

        private async Task<T> Send<T>(HttpMethod metodo, string ruta, object? cuerpo)
        {
            HttpResponseMessage resp;
            try
            {
                using var req = new HttpRequestMessage(metodo, ruta);
                if (cuerpo != null) req.Content = JsonContent.Create(cuerpo, options: Json);
                resp = await _http.SendAsync(req);
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException)
            {
                throw new MashupApiException(HttpStatusCode.ServiceUnavailable,
                    "El servidor de EurekaBank no está disponible. Intente nuevamente en unos minutos.");
            }

            using (resp)
            {
                if (resp.IsSuccessStatusCode)
                    return (await resp.Content.ReadFromJsonAsync<T>(Json))!;

                string mensaje = "No fue posible completar la operación.";
                try
                {
                    var error = await resp.Content.ReadFromJsonAsync<Dictionary<string, string>>(Json);
                    if (error != null && error.TryGetValue("mensaje", out var m) && !string.IsNullOrWhiteSpace(m))
                        mensaje = m;
                }
                catch { /* cuerpo no JSON */ }
                throw new MashupApiException(resp.StatusCode, mensaje);
            }
        }
    }

    /// <summary>Consulta de tipos de cambio en Frankfurter API v2 (taller, Parte V).</summary>
    public class TipoCambioService
    {
        public static readonly string[] Monedas = { "USD", "EUR", "GBP", "JPY", "CAD", "CHF", "COP", "PEN", "MXN", "BRL" };

        private readonly HttpClient _http;

        public TipoCambioService(HttpClient http)
        {
            _http = http;
            _http.Timeout = TimeSpan.FromSeconds(15);
        }

        public sealed record Cotizacion(decimal Tasa, string Fecha);

        public async Task<Cotizacion> ObtenerTasaAsync(string origen, string destino)
        {
            if (!Monedas.Contains(origen) || !Monedas.Contains(destino))
                throw new ArgumentException("Moneda no soportada.");
            if (origen == destino)
                return new Cotizacion(1m, DateTime.Today.ToString("yyyy-MM-dd"));

            var respuesta = await _http.GetFromJsonAsync<TipoCambioRespuesta>(
                $"https://api.frankfurter.dev/v2/rate/{origen}/{destino}");
            if (respuesta == null || respuesta.Rate <= 0)
                throw new InvalidOperationException("No se obtuvo una cotización válida.");
            return new Cotizacion(respuesta.Rate, respuesta.Date ?? "");
        }

        public async Task<decimal> ConvertirAsync(decimal cantidad, string origen, string destino)
        {
            if (cantidad <= 0)
                throw new ArgumentException("La cantidad debe ser positiva.");
            var c = await ObtenerTasaAsync(origen, destino);
            return cantidad * c.Tasa;
        }

        private class TipoCambioRespuesta
        {
            public string? Date { get; set; }
            public decimal Rate { get; set; }
        }
    }

    /// <summary>Genera la imagen PNG del código QR con QRCoder (taller, sección 13).</summary>
    public class QRGeneratorService
    {
        public byte[] GenerarQR(string contenido)
        {
            using var qrGenerator = new QRCodeGenerator();
            using var qrData = qrGenerator.CreateQrCode(contenido, QRCodeGenerator.ECCLevel.Q);
            var png = new PngByteQRCode(qrData);
            return png.GetGraphic(20);
        }
    }
}
