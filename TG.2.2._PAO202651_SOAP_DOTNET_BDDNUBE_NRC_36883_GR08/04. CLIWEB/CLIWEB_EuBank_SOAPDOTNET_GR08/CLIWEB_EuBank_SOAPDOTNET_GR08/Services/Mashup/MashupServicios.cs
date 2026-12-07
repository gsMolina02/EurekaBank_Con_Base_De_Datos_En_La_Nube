using System.Net;
using System.Net.Http.Json;
using System.ServiceModel;
using System.ServiceModel.Channels;
using CLIWEB_EuBank_SOAPDOTNET_GR08.Models.Mashup;
using MashupServiceRef;
using QRCoder;

namespace CLIWEB_EuBank_SOAPDOTNET_GR08.Services.Mashup
{
    /// <summary>
    /// Error devuelto por MashupService (SOAP Fault MashupFault: 400/403/404/500)
    /// o servidor no disponible (Status = 503).
    /// </summary>
    public class MashupApiException : Exception
    {
        public HttpStatusCode Status { get; }

        public MashupApiException(HttpStatusCode status, string mensaje) : base(mensaje)
        {
            Status = status;
        }
    }

    /// <summary>
    /// Cliente del servicio SOAP MashupService.svc (servidor WCF TG.2.2), generado con dotnet-svcutil
    /// en Connected Services/MashupServiceRef. Usa la misma URL base que el resto del portal
    /// (EUREKABANK_SOAP_URL -> servidor_ip.txt -> appsettings SoapServices:BaseUrl -> localhost:62278).
    /// Convierte los DataContracts SOAP en los DTOs que usan las vistas.
    /// </summary>
    public class MashupApiClient
    {
        private readonly string _url;

        public MashupApiClient(IEurekaBankSoapService soap)
        {
            _url = soap.CurrentServerUrl.TrimEnd('/') + "/Services/MashupService.svc";
        }

        public Task<PerfilDto> PerfilAsync(string usuario) =>
            Llamar(async c => Map(await c.ObtenerPerfilAsync(usuario)));

        public Task<List<CuentaClienteDto>> CuentasAsync(string usuario) =>
            Llamar(async c => (await c.CuentasClienteAsync(usuario) ?? []).Select(Map).ToList());

        public Task<List<EstablecimientoDto>> EstablecimientosAsync(string usuario, bool soloActivos) =>
            Llamar(async c => (await c.ListarEstablecimientosAsync(usuario, soloActivos) ?? []).Select(Map).ToList());

        public Task<EstablecimientoDto> RegistrarEstablecimientoAsync(string usuario, RegistrarEstablecimientoViewModel m) =>
            Llamar(async c => Map(await c.RegistrarEstablecimientoAsync(usuario, new EstablecimientoData
            {
                NombreComercial = m.NombreComercial,
                IdentificacionTributaria = m.IdentificacionTributaria,
                Direccion = m.Direccion,
                Telefono = m.Telefono,
                Correo = m.Correo,
                IdCuentaReceptora = m.IdCuentaReceptora
            })));

        public Task<EstablecimientoDto> CambiarEstadoEstablecimientoAsync(string usuario, long id, bool activo) =>
            Llamar(async c => Map(await c.CambiarEstadoEstablecimientoAsync(usuario, id, activo)));

        public Task<SolicitudDto> CrearSolicitudAsync(string usuario, CrearSolicitudQRViewModel m) =>
            Llamar(async c => Map(await c.CrearSolicitudAsync(usuario, m.IdEstablecimiento, m.Importe, m.Descripcion)));

        public Task<List<SolicitudDto>> SolicitudesAsync(string usuario) =>
            Llamar(async c => (await c.ListarSolicitudesAsync(usuario) ?? []).Select(Map).ToList());

        public Task<SolicitudDto> ResolverAsync(string usuario, string token) =>
            Llamar(async c => Map(await c.ResolverSolicitudAsync(usuario, token)));

        public Task<SolicitudDto> CancelarSolicitudAsync(string usuario, string token) =>
            Llamar(async c => Map(await c.CancelarSolicitudAsync(usuario, token)));

        /// <summary>El importe NO se envía: el servidor usa el registrado en la solicitud.</summary>
        public Task<PagoResultadoDto> PagarAsync(string usuario, string token, string cuentaOrigen, string idempotencyKey) =>
            Llamar(async c =>
            {
                var r = await c.PagarQRAsync(usuario, token, cuentaOrigen, idempotencyKey);
                return new PagoResultadoDto { Referencia = r.Referencia, Mensaje = r.Mensaje ?? "" };
            });

        public Task<ComprobanteDto> ComprobanteAsync(string usuario, string referencia) =>
            Llamar(async c => Map(await c.ObtenerComprobanteAsync(usuario, referencia)));

        public Task<List<ComprobanteDto>> HistorialAsync(string usuario, string? cuenta) =>
            Llamar(async c => (await c.HistorialPagosAsync(usuario, cuenta ?? "") ?? []).Select(Map).ToList());

        public Task<List<AgenciaDto>> AgenciasAsync() =>
            Llamar(async c => (await c.ListarAgenciasAsync() ?? []).Select(Map).ToList());

        // ------------------------------------------------------------------ infraestructura WCF

        private async Task<T> Llamar<T>(Func<MashupServiceClient, Task<T>> operacion)
        {
            var cliente = new MashupServiceClient(CrearBinding(_url), new EndpointAddress(_url));
            try
            {
                return await operacion(cliente);
            }
            catch (FaultException<MashupFault> ex)
            {
                var f = ex.Detail;
                int codigo = f != null && f.Codigo >= 400 && f.Codigo <= 599 ? f.Codigo : 500;
                throw new MashupApiException((HttpStatusCode)codigo,
                    string.IsNullOrWhiteSpace(f?.Mensaje) ? "No fue posible completar la operación." : f.Mensaje);
            }
            catch (FaultException)
            {
                throw new MashupApiException(HttpStatusCode.InternalServerError, "No fue posible completar la operación.");
            }
            catch (Exception ex) when (ex is CommunicationException || ex is TimeoutException)
            {
                throw new MashupApiException(HttpStatusCode.ServiceUnavailable,
                    "El servidor de EurekaBank no está disponible. Intente nuevamente en unos minutos.");
            }
            finally
            {
                await CerrarAsync(cliente);
            }
        }

        private static Binding CrearBinding(string url)
        {
            var timeout = TimeSpan.FromSeconds(30);
            if (url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return new BasicHttpsBinding(BasicHttpsSecurityMode.Transport)
                {
                    MaxBufferSize = int.MaxValue,
                    MaxReceivedMessageSize = int.MaxValue,
                    ReaderQuotas = System.Xml.XmlDictionaryReaderQuotas.Max,
                    SendTimeout = timeout,
                    OpenTimeout = timeout
                };
            }
            return new BasicHttpBinding(BasicHttpSecurityMode.None)
            {
                MaxBufferSize = int.MaxValue,
                MaxReceivedMessageSize = int.MaxValue,
                ReaderQuotas = System.Xml.XmlDictionaryReaderQuotas.Max,
                SendTimeout = timeout,
                OpenTimeout = timeout
            };
        }

        private static async Task CerrarAsync(ICommunicationObject cliente)
        {
            try
            {
                if (cliente.State == CommunicationState.Faulted)
                {
                    cliente.Abort();
                    return;
                }
                await Task.Factory.FromAsync(cliente.BeginClose(null, null), cliente.EndClose);
            }
            catch
            {
                cliente.Abort();
            }
        }

        // ------------------------------------------------------------------ mapeo DataContract -> DTO

        private static DateTime Utc(DateTime d) =>
            d.Kind == DateTimeKind.Utc ? d : d.Kind == DateTimeKind.Local ? d.ToUniversalTime() : DateTime.SpecifyKind(d, DateTimeKind.Utc);

        private static PerfilDto Map(PerfilData p) => new()
        {
            Usuario = p.Usuario ?? "",
            EsAdministrador = p.EsAdministrador,
            EsCliente = p.EsCliente,
            IdCliente = p.IdCliente,
            NombreCliente = p.NombreCliente
        };

        private static CuentaClienteDto Map(CuentaClienteData c) => new()
        {
            Cuenta = c.Cuenta ?? "",
            Saldo = c.Saldo,
            Moneda = c.Moneda ?? "USD",
            Estado = c.Estado ?? ""
        };

        private static EstablecimientoDto Map(EstablecimientoData e) => new()
        {
            IdEstablecimiento = e.IdEstablecimiento,
            NombreComercial = e.NombreComercial ?? "",
            IdentificacionTributaria = e.IdentificacionTributaria ?? "",
            Direccion = e.Direccion,
            Telefono = e.Telefono,
            Correo = e.Correo,
            IdCuentaReceptora = e.IdCuentaReceptora ?? "",
            Activo = e.Activo
        };

        private static SolicitudDto Map(SolicitudData s) => new()
        {
            Token = s.Token ?? "",
            IdEstablecimiento = s.IdEstablecimiento,
            NombreComercial = s.NombreComercial ?? "",
            Importe = s.Importe,
            Moneda = s.Moneda ?? "USD",
            Descripcion = s.Descripcion,
            FechaCreacionUtc = Utc(s.FechaCreacionUtc),
            FechaExpiracionUtc = Utc(s.FechaExpiracionUtc),
            Pagada = s.Pagada,
            Estado = s.Estado ?? "",
            ReferenciaPago = s.ReferenciaPago
        };

        private static ComprobanteDto Map(ComprobanteData p) => new()
        {
            Referencia = p.Referencia,
            Estado = p.Estado ?? "",
            Importe = p.Importe,
            Moneda = p.Moneda ?? "USD",
            FechaPagoUtc = Utc(p.FechaPagoUtc),
            CuentaOrigen = p.CuentaOrigen ?? "",
            CuentaDestino = p.CuentaDestino ?? "",
            Cliente = p.Cliente ?? "",
            NombreComercial = p.NombreComercial ?? "",
            IdentificacionTributaria = p.IdentificacionTributaria ?? "",
            Descripcion = p.Descripcion
        };

        private static AgenciaDto Map(AgenciaData a) => new()
        {
            IdAgencia = a.IdAgencia,
            Codigo = a.Codigo ?? "",
            Nombre = a.Nombre ?? "",
            Direccion = a.Direccion ?? "",
            Ciudad = a.Ciudad ?? "",
            Telefono = a.Telefono,
            Horario = a.Horario,
            Latitud = a.Latitud,
            Longitud = a.Longitud
        };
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
