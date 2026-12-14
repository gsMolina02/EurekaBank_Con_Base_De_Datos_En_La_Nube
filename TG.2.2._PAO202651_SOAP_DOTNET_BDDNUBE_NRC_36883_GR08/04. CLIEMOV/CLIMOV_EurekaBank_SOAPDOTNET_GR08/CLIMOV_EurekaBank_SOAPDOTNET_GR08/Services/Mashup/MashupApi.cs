using System.ServiceModel;
using CLIMOV_EurekaBank_SOAPDOTNET_GR08.Models.Mashup;
using MashupServiceRef;

namespace CLIMOV_EurekaBank_SOAPDOTNET_GR08.Services.Mashup
{
    /// <summary>Error de MashupService (SOAP Fault MashupFault: 400/403/404/500) o servidor no disponible (503).</summary>
    public class MashupApiException : Exception
    {
        public int Status { get; }

        public MashupApiException(int status, string mensaje) : base(mensaje)
        {
            Status = status;
        }
    }

    /// <summary>
    /// Cliente del servicio SOAP MashupService.svc del servidor WCF TG.2.2 (proxy generado con dotnet-svcutil
    /// en Connected Services/MashupServiceRef). Usa el mismo servidor que el resto de la app (EurekaBankClient.BaseUrl).
    /// Solo consume las operaciones existentes: la logica de negocio y el importe del pago los decide el servidor.
    /// </summary>
    public sealed class MashupApi
    {
        private static string Url() => (EurekaBankClient.BaseUrl ?? "").Trim().TrimEnd('/') + "/Services/MashupService.svc";

        public Task<PerfilDto> PerfilAsync(string usuario) =>
            Llamar(async c => Map(await c.ObtenerPerfilAsync(usuario)));

        public Task<List<CuentaClienteDto>> CuentasAsync(string usuario) =>
            Llamar(async c => (await c.CuentasClienteAsync(usuario) ?? []).Select(Map).ToList());

        public Task<List<EstablecimientoDto>> EstablecimientosAsync(string usuario, bool soloActivos) =>
            Llamar(async c => (await c.ListarEstablecimientosAsync(usuario, soloActivos) ?? []).Select(Map).ToList());

        public Task<EstablecimientoDto> RegistrarEstablecimientoAsync(string usuario, RegistrarEstablecimientoDatos d) =>
            Llamar(async c => Map(await c.RegistrarEstablecimientoAsync(usuario, new EstablecimientoData
            {
                NombreComercial = d.NombreComercial,
                IdentificacionTributaria = d.IdentificacionTributaria,
                Direccion = d.Direccion,
                Telefono = d.Telefono,
                Correo = d.Correo,
                IdCuentaReceptora = d.IdCuentaReceptora
            })));

        public Task<EstablecimientoDto> CambiarEstadoEstablecimientoAsync(string usuario, long id, bool activo) =>
            Llamar(async c => Map(await c.CambiarEstadoEstablecimientoAsync(usuario, id, activo)));

        public Task<SolicitudDto> CrearSolicitudAsync(string usuario, long idEstablecimiento, decimal importe, string? descripcion) =>
            Llamar(async c => Map(await c.CrearSolicitudAsync(usuario, idEstablecimiento, importe, descripcion)));

        public Task<List<SolicitudDto>> SolicitudesAsync(string usuario) =>
            Llamar(async c => (await c.ListarSolicitudesAsync(usuario) ?? []).Select(Map).ToList());

        public Task<SolicitudDto> ResolverAsync(string usuario, string token) =>
            Llamar(async c => Map(await c.ResolverSolicitudAsync(usuario, token)));

        public Task<SolicitudDto> CancelarSolicitudAsync(string usuario, string token) =>
            Llamar(async c => Map(await c.CancelarSolicitudAsync(usuario, token)));

        /// <summary>El importe NO se envia: el servidor usa el registrado en la solicitud.</summary>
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

        /// <summary>
        /// URL que se codifica en el QR de cobro: la misma del portal web (/PagosQR/Resolver/{token}), para que el QR
        /// generado en la app lo pueda pagar el portal o la app. Portal web TG.2.2 = mismo host en el puerto 5150.
        /// </summary>
        public static string UrlPago(string token)
        {
            string raiz = (EurekaBankClient.BaseUrl ?? "").Trim().TrimEnd('/');
            if (Uri.TryCreate(raiz, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttp && u.Port == 62278)
                raiz = $"{u.Scheme}://{u.Host}:5150";
            return raiz + "/PagosQR/Resolver/" + token;
        }

        // ------------------------------------------------------------------ infraestructura WCF

        private static async Task<T> Llamar<T>(Func<MashupServiceClient, Task<T>> operacion)
        {
            string url = Url();
            var cliente = new MashupServiceClient(CrearBinding(url), new EndpointAddress(url));
            try
            {
                return await operacion(cliente);
            }
            catch (FaultException<MashupFault> ex)
            {
                var f = ex.Detail;
                int codigo = f != null && f.Codigo >= 400 && f.Codigo <= 599 ? f.Codigo : 500;
                throw new MashupApiException(codigo,
                    string.IsNullOrWhiteSpace(f?.Mensaje) ? "No fue posible completar la operación." : f.Mensaje);
            }
            catch (FaultException)
            {
                throw new MashupApiException(500, "No fue posible completar la operación.");
            }
            catch (Exception ex) when (ex is CommunicationException || ex is TimeoutException)
            {
                throw new MashupApiException(503,
                    $"El servidor de EurekaBank ({EurekaBankClient.BaseUrl}) no está disponible. Intente nuevamente.");
            }
            finally
            {
                Cerrar(cliente);
            }
        }

        private static BasicHttpBinding CrearBinding(string url)
        {
            var timeout = TimeSpan.FromSeconds(30);
            var binding = new BasicHttpBinding(url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                ? BasicHttpSecurityMode.Transport : BasicHttpSecurityMode.None)
            {
                MaxBufferSize = int.MaxValue,
                MaxReceivedMessageSize = int.MaxValue,
                ReaderQuotas = System.Xml.XmlDictionaryReaderQuotas.Max,
                SendTimeout = timeout,
                OpenTimeout = timeout,
                ReceiveTimeout = timeout
            };
            return binding;
        }

        private static void Cerrar(ICommunicationObject cliente)
        {
            try
            {
                if (cliente.State == CommunicationState.Faulted) cliente.Abort();
                else cliente.Close();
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

        private static ComprobanteDto Map(ComprobanteData c) => new()
        {
            Referencia = c.Referencia,
            Estado = c.Estado ?? "",
            Importe = c.Importe,
            Moneda = c.Moneda ?? "USD",
            FechaPagoUtc = Utc(c.FechaPagoUtc),
            CuentaOrigen = c.CuentaOrigen ?? "",
            CuentaDestino = c.CuentaDestino ?? "",
            Cliente = c.Cliente ?? "",
            NombreComercial = c.NombreComercial ?? "",
            IdentificacionTributaria = c.IdentificacionTributaria ?? "",
            Descripcion = c.Descripcion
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
}
