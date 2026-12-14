using System.Net.Http.Json;
using System.Text.Json;
using CLIMOV_EurekaBank_RESTDOTNET_GR08.Models.Mashup;

namespace CLIMOV_EurekaBank_RESTDOTNET_GR08.Services.Mashup
{
    /// <summary>Error de /api/mashup ({ "mensaje": "..." }) o servidor no disponible (Status = 503).</summary>
    public class MashupApiException : Exception
    {
        public int Status { get; }

        public MashupApiException(int status, string mensaje) : base(mensaje)
        {
            Status = status;
        }
    }

    /// <summary>
    /// Cliente del recurso RESTful /api/mashup del servidor TG.2.4 (mismo servidor que /api/coreBancario,
    /// ver EurekaBankClient.BaseUrl). Solo consume las operaciones existentes: la logica de negocio,
    /// la validacion del token y el importe del pago los decide siempre el servidor.
    /// </summary>
    public sealed class MashupApi
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
        private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };

        private static string Raiz() => EurekaBankClient.ServidorRaiz() + "/api/mashup/";
        private static string E(string? v) => Uri.EscapeDataString(v ?? "");

        public Task<PerfilDto> PerfilAsync(string usuario) => Get<PerfilDto>($"perfil/{E(usuario)}");
        public Task<List<CuentaClienteDto>> CuentasAsync(string usuario) => Get<List<CuentaClienteDto>>($"cuentas/{E(usuario)}");

        public Task<List<EstablecimientoDto>> EstablecimientosAsync(string usuario, bool soloActivos) =>
            Get<List<EstablecimientoDto>>($"establecimientos?usuario={E(usuario)}&soloActivos={soloActivos.ToString().ToLowerInvariant()}");

        public Task<EstablecimientoDto> RegistrarEstablecimientoAsync(string usuario, RegistrarEstablecimientoDatos d) =>
            Send<EstablecimientoDto>(HttpMethod.Post, "establecimientos", new
            {
                usuario, d.NombreComercial, d.IdentificacionTributaria, d.Direccion, d.Telefono, d.Correo, d.IdCuentaReceptora
            });

        public Task<EstablecimientoDto> CambiarEstadoEstablecimientoAsync(string usuario, long id, bool activo) =>
            Send<EstablecimientoDto>(HttpMethod.Put, $"establecimientos/{id}/estado", new { usuario, activo });

        public Task<SolicitudDto> CrearSolicitudAsync(string usuario, long idEstablecimiento, decimal importe, string? descripcion) =>
            Send<SolicitudDto>(HttpMethod.Post, "solicitudes", new { usuario, idEstablecimiento, importe, descripcion });

        public Task<List<SolicitudDto>> SolicitudesAsync(string usuario) => Get<List<SolicitudDto>>($"solicitudes?usuario={E(usuario)}");

        public Task<SolicitudDto> ResolverAsync(string usuario, string token) => Get<SolicitudDto>($"solicitudes/{E(token)}?usuario={E(usuario)}");

        public Task<SolicitudDto> CancelarSolicitudAsync(string usuario, string token) =>
            Send<SolicitudDto>(HttpMethod.Post, $"solicitudes/{E(token)}/cancelacion", new { usuario });

        /// <summary>El importe NO se envia: el servidor usa el registrado en la solicitud.</summary>
        public Task<PagoResultadoDto> PagarAsync(string usuario, string token, string cuentaOrigen, string idempotencyKey) =>
            Send<PagoResultadoDto>(HttpMethod.Post, "pagos", new { usuario, token, cuentaOrigen, idempotencyKey });

        public Task<ComprobanteDto> ComprobanteAsync(string usuario, string referencia) =>
            Get<ComprobanteDto>($"pagos/{E(referencia)}?usuario={E(usuario)}");

        public Task<List<ComprobanteDto>> HistorialAsync(string usuario, string? cuenta) =>
            Get<List<ComprobanteDto>>($"pagos?usuario={E(usuario)}" + (string.IsNullOrWhiteSpace(cuenta) ? "" : $"&cuenta={E(cuenta)}"));

        public Task<List<AgenciaDto>> AgenciasAsync() => Get<List<AgenciaDto>>("agencias");

        private Task<T> Get<T>(string ruta) => Send<T>(HttpMethod.Get, ruta, null);

        private static async Task<T> Send<T>(HttpMethod metodo, string ruta, object? cuerpo)
        {
            HttpResponseMessage resp;
            try
            {
                using var req = new HttpRequestMessage(metodo, Raiz() + ruta);
                if (cuerpo != null) req.Content = JsonContent.Create(cuerpo, options: Json);
                resp = await Http.SendAsync(req);
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException)
            {
                throw new MashupApiException(503,
                    $"El servidor de EurekaBank ({EurekaBankClient.BaseUrl}) no está disponible. Intente nuevamente.");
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
                throw new MashupApiException((int)resp.StatusCode, mensaje);
            }
        }

        /// <summary>
        /// URL que se codifica en el QR de cobro: la misma del portal web (/PagosQR/Resolver/{token}),
        /// para que el QR generado en la app lo pueda pagar tanto el portal web como la app movil.
        /// Portal web TG.2.4 = mismo host en el puerto 5250 (o la misma URL https si es un tunel).
        /// </summary>
        public static string UrlPago(string token)
        {
            string raiz = EurekaBankClient.ServidorRaiz();
            if (Uri.TryCreate(raiz, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttp && u.Port == 5000)
                raiz = $"{u.Scheme}://{u.Host}:5250";
            return raiz + "/PagosQR/Resolver/" + token;
        }
    }
}
