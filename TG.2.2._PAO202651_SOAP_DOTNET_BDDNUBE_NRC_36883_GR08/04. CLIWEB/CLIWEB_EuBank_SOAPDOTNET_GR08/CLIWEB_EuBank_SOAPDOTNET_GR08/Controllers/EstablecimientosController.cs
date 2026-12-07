using System.Net;
using CLIWEB_EuBank_SOAPDOTNET_GR08.Filters;
using CLIWEB_EuBank_SOAPDOTNET_GR08.Models.Mashup;
using CLIWEB_EuBank_SOAPDOTNET_GR08.Services.Mashup;
using Microsoft.AspNetCore.Mvc;

namespace CLIWEB_EuBank_SOAPDOTNET_GR08.Controllers
{
    /// <summary>Registro de establecimientos comerciales y su estado (solo Administrador).</summary>
    [SesionRequerida(RolMashup.Administrador)]
    public class EstablecimientosController : Controller
    {
        private readonly MashupApiClient _api;

        public EstablecimientosController(MashupApiClient api)
        {
            _api = api;
        }

        private string Usuario => HttpContext.Session.GetString("Usuario") ?? "";

        [HttpGet]
        public Task<IActionResult> Index() => Mostrar(new RegistrarEstablecimientoViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Registrar(RegistrarEstablecimientoViewModel model)
        {
            if (!ModelState.IsValid)
                return await Mostrar(model);
            try
            {
                var e = await _api.RegistrarEstablecimientoAsync(Usuario, model);
                TempData["Mensaje"] = $"Establecimiento \"{e.NombreComercial}\" registrado.";
                return RedirectToAction(nameof(Index));
            }
            catch (MashupApiException ex) when (ex.Status == HttpStatusCode.BadRequest)
            {
                ModelState.AddModelError("", ex.Message);
                return await Mostrar(model);
            }
            catch (MashupApiException ex)
            {
                return SesionRequeridaAttribute.Error(ControllerContext, 503, "Servicio no disponible", ex.Message);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado(long id, bool activo)
        {
            try
            {
                var e = await _api.CambiarEstadoEstablecimientoAsync(Usuario, id, activo);
                TempData["Mensaje"] = $"\"{e.NombreComercial}\" ahora está {(e.Activo ? "ACTIVO" : "INACTIVO")}.";
            }
            catch (MashupApiException ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }

        private async Task<IActionResult> Mostrar(RegistrarEstablecimientoViewModel model)
        {
            try
            {
                ViewBag.Establecimientos = await _api.EstablecimientosAsync(Usuario, soloActivos: false);
                return View("Index", model);
            }
            catch (MashupApiException ex)
            {
                return SesionRequeridaAttribute.Error(ControllerContext, 503, "Servicio no disponible", ex.Message);
            }
        }
    }
}
