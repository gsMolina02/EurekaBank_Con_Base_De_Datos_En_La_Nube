using System.Net;
using CLIWEB_EuBank_SOAPDOTNET_GR08.Filters;
using CLIWEB_EuBank_SOAPDOTNET_GR08.Models.Mashup;
using CLIWEB_EuBank_SOAPDOTNET_GR08.Services.Mashup;
using Microsoft.AspNetCore.Mvc;

namespace CLIWEB_EuBank_SOAPDOTNET_GR08.Controllers
{
    /// <summary>
    /// Pagos con QR dinámico (taller, Parte Práctica Dos):
    /// - Establecimiento (Administrador): Crear solicitud -> QRGenerado (QRCoder), Solicitudes, Cancelar.
    /// - Cliente: Escanear (html5-qrcode) -> Resolver/{token} -> ConfirmarPago -> Confirmar -> Comprobante, Historial.
    /// Toda la lógica de negocio y la transacción están en el servidor SOAP (MashupService.svc).
    /// </summary>
    public class PagosQRController : Controller
    {
        private const string PrefijoClave = "Mashup.Idem.";

        private readonly MashupApiClient _api;
        private readonly QRGeneratorService _qrService;

        public PagosQRController(MashupApiClient api, QRGeneratorService qrService)
        {
            _api = api;
            _qrService = qrService;
        }

        private string Usuario => HttpContext.Session.GetString("Usuario") ?? "";

        // ================================================================ Establecimiento

        [HttpGet]
        [SesionRequerida(RolMashup.Administrador)]
        public async Task<IActionResult> Crear()
        {
            try
            {
                await CargarEstablecimientosAsync();
                return View(new CrearSolicitudQRViewModel());
            }
            catch (MashupApiException ex)
            {
                return ErrorPago(ex);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SesionRequerida(RolMashup.Administrador)]
        public async Task<IActionResult> Crear(CrearSolicitudQRViewModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    await CargarEstablecimientosAsync();
                    return View(model);
                }

                var solicitud = await _api.CrearSolicitudAsync(Usuario, model);
                string urlPago = UrlPago(solicitud.Token);
                return View("QRGenerado", new QRGeneradoViewModel
                {
                    Solicitud = solicitud,
                    UrlPago = urlPago,
                    QRBase64 = Convert.ToBase64String(_qrService.GenerarQR(urlPago))
                });
            }
            catch (MashupApiException ex) when (ex.Status == HttpStatusCode.BadRequest)
            {
                ModelState.AddModelError("", ex.Message);
                await CargarEstablecimientosAsync();
                return View(model);
            }
            catch (MashupApiException ex)
            {
                return ErrorPago(ex);
            }
        }

        [HttpGet]
        [SesionRequerida(RolMashup.Administrador)]
        public async Task<IActionResult> Solicitudes()
        {
            try
            {
                return View(await _api.SolicitudesAsync(Usuario));
            }
            catch (MashupApiException ex)
            {
                return ErrorPago(ex);
            }
        }

        /// <summary>Imagen PNG del QR de una solicitud (para volver a mostrarlo en la caja del comercio).</summary>
        [HttpGet]
        [SesionRequerida(RolMashup.Administrador)]
        public IActionResult Imagen(string token)
        {
            if (string.IsNullOrWhiteSpace(token) || token.Length != 64 || !token.All(Uri.IsHexDigit))
                return NotFound();
            return File(_qrService.GenerarQR(UrlPago(token)), "image/png");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SesionRequerida(RolMashup.Administrador)]
        public async Task<IActionResult> Cancelar(string token)
        {
            try
            {
                await _api.CancelarSolicitudAsync(Usuario, token);
                TempData["Mensaje"] = "Solicitud cancelada.";
            }
            catch (MashupApiException ex) when (ex.Status != HttpStatusCode.ServiceUnavailable)
            {
                TempData["Error"] = ex.Message;
            }
            catch (MashupApiException ex)
            {
                return ErrorPago(ex);
            }
            return RedirectToAction(nameof(Solicitudes));
        }

        // ================================================================ Cliente

        [HttpGet]
        [SesionRequerida(RolMashup.Cliente)]
        public IActionResult Escanear() => View();

        /// <summary>URL contenida en el QR. Solo presenta la solicitud: nunca ejecuta el débito.</summary>
        [HttpGet("PagosQR/Resolver/{token}")]
        [SesionRequerida(RolMashup.Cliente)]
        public async Task<IActionResult> Resolver(string token)
        {
            try
            {
                var solicitud = await _api.ResolverAsync(Usuario, token);
                var cuentas = (await _api.CuentasAsync(Usuario)).Where(c => c.Estado == "ACTIVO").ToList();

                // Clave de idempotencia por operación: se reutiliza si el formulario se envía otra vez.
                string clave = HttpContext.Session.GetString(PrefijoClave + solicitud.Token) ?? Guid.NewGuid().ToString();
                HttpContext.Session.SetString(PrefijoClave + solicitud.Token, clave);

                return View("ConfirmarPago", new ConfirmarPagoViewModel
                {
                    Solicitud = solicitud,
                    Cuentas = cuentas,
                    IdempotencyKey = clave
                });
            }
            catch (MashupApiException ex)
            {
                return ErrorPago(ex);
            }
        }

        /// <summary>Ejecuta el pago. El importe no viaja en el formulario: lo toma el servidor de la solicitud.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        [SesionRequerida(RolMashup.Cliente)]
        public async Task<IActionResult> Confirmar(string token, string idCuentaOrigen, string idempotencyKey)
        {
            token = (token ?? "").Trim();
            string? claveSesion = HttpContext.Session.GetString(PrefijoClave + token.ToUpperInvariant())
                                  ?? HttpContext.Session.GetString(PrefijoClave + token);
            if (claveSesion == null || claveSesion != idempotencyKey)
            {
                return ErrorPago(new MashupApiException(HttpStatusCode.BadRequest,
                    "La operación de pago no es válida o su sesión expiró. Escanee nuevamente el código QR."));
            }

            try
            {
                var resultado = await _api.PagarAsync(Usuario, token, idCuentaOrigen ?? "", claveSesion);
                return RedirectToAction(nameof(Comprobante), new { referencia = resultado.Referencia });
            }
            catch (MashupApiException ex)
            {
                return ErrorPago(ex);
            }
        }

        [HttpGet]
        [SesionRequerida(RolMashup.Cliente, RolMashup.Administrador)]
        public async Task<IActionResult> Comprobante(Guid referencia)
        {
            try
            {
                return View(await _api.ComprobanteAsync(Usuario, referencia.ToString()));
            }
            catch (MashupApiException ex)
            {
                return ErrorPago(ex);
            }
        }

        [HttpGet]
        [SesionRequerida(RolMashup.Cliente)]
        public async Task<IActionResult> Historial(string? cuenta)
        {
            try
            {
                ViewBag.Cuentas = await _api.CuentasAsync(Usuario);
                ViewBag.Cuenta = cuenta;
                return View(await _api.HistorialAsync(Usuario, cuenta));
            }
            catch (MashupApiException ex)
            {
                return ErrorPago(ex);
            }
        }

        // ================================================================ Auxiliares

        private string UrlPago(string token) =>
            Url.Action(nameof(Resolver), "PagosQR", new { token }, Request.Scheme)!;

        private async Task CargarEstablecimientosAsync()
        {
            ViewBag.Establecimientos = await _api.EstablecimientosAsync(Usuario, soloActivos: false);
        }

        private IActionResult ErrorPago(MashupApiException ex)
        {
            Response.StatusCode = ex.Status switch
            {
                HttpStatusCode.NotFound => 404,
                HttpStatusCode.Forbidden => 403,
                HttpStatusCode.BadRequest => 400,
                HttpStatusCode.ServiceUnavailable => 503,
                _ => 500
            };
            ViewBag.Mensaje = ex.Message;
            return View("ErrorPago");
        }
    }
}
