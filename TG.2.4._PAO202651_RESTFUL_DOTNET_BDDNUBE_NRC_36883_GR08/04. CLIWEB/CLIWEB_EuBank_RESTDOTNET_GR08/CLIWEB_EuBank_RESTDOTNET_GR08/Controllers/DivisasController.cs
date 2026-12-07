using CLIWEB_EuBank_RESTDOTNET_GR08.Filters;
using CLIWEB_EuBank_RESTDOTNET_GR08.Models.Mashup;
using CLIWEB_EuBank_RESTDOTNET_GR08.Services.Mashup;
using Microsoft.AspNetCore.Mvc;

namespace CLIWEB_EuBank_RESTDOTNET_GR08.Controllers
{
    /// <summary>
    /// Conversión monetaria informativa (taller, Parte V): saldo de una cuenta propia o una cantidad,
    /// con la tasa de Frankfurter API. No modifica saldos ni registra movimientos.
    /// </summary>
    [SesionRequerida]
    public class DivisasController : Controller
    {
        private readonly TipoCambioService _tipoCambio;
        private readonly MashupApiClient _api;

        public DivisasController(TipoCambioService tipoCambio, MashupApiClient api)
        {
            _tipoCambio = tipoCambio;
            _api = api;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = new ConversionViewModel { Cuentas = await CuentasAsync() };
            model.Cuenta = model.Cuentas.FirstOrDefault()?.Cuenta;
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Convertir(string? cuenta, decimal? cantidad, string origen, string destino)
        {
            var model = new ConversionViewModel
            {
                Cuentas = await CuentasAsync(),
                Cuenta = cuenta,
                Cantidad = cantidad,
                Origen = (origen ?? "USD").ToUpperInvariant(),
                Destino = (destino ?? "EUR").ToUpperInvariant()
            };

            if (!string.IsNullOrWhiteSpace(cuenta))
            {
                // El saldo se toma del servidor y solo de una cuenta del cliente autenticado (USD).
                var propia = model.Cuentas.FirstOrDefault(c => c.Cuenta == cuenta);
                if (propia == null)
                {
                    model.Error = "La cuenta seleccionada no pertenece al cliente.";
                    return View("Index", model);
                }
                model.Cantidad = propia.Saldo;
                model.Origen = "USD";
            }

            if (model.Cantidad is not > 0)
            {
                model.Error = "Ingrese una cantidad mayor que cero o seleccione una cuenta.";
                return View("Index", model);
            }

            try
            {
                var cotizacion = await _tipoCambio.ObtenerTasaAsync(model.Origen, model.Destino);
                model.Tasa = cotizacion.Tasa;
                model.FechaTasa = cotizacion.Fecha;
                model.Resultado = Math.Round(model.Cantidad.Value * cotizacion.Tasa, 2);
            }
            catch (ArgumentException ex)
            {
                model.Error = ex.Message;
            }
            catch (Exception)
            {
                model.Error = "No fue posible consultar el servicio de tipos de cambio (Frankfurter). Intente más tarde.";
            }
            return View("Index", model);
        }

        private async Task<List<CuentaClienteDto>> CuentasAsync()
        {
            var perfil = HttpContext.Items["MashupPerfil"] as PerfilDto;
            if (perfil == null || !perfil.EsCliente) return new List<CuentaClienteDto>();
            try
            {
                return await _api.CuentasAsync(HttpContext.Session.GetString("Usuario") ?? "");
            }
            catch (MashupApiException)
            {
                return new List<CuentaClienteDto>();
            }
        }
    }
}
