using CLIWEB_EuBank_SOAPDOTNET_GR08.Services;
using Microsoft.AspNetCore.Mvc;

namespace CLIWEB_EuBank_SOAPDOTNET_GR08.Controllers
{
    public class AuthController : Controller
    {
        private readonly IEurekaBankSoapService _eurekaBankService;

        public AuthController(IEurekaBankSoapService eurekaBankService)
        {
            _eurekaBankService = eurekaBankService;
        }

        public IActionResult Login()
        {
            if (HttpContext.Session.GetString("Usuario") != null)
            {
                return RedirectToAction("Index", "Dashboard");
            }

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(string usuario, string clave)
        {
            try
            {
                string u = (usuario ?? "").Trim();
                string p = (clave ?? "").Trim();

                bool resultado = await _eurekaBankService.LoginAsync(u, p);

                if (resultado)
                {
                    // Obtener cuentas reales directamente desde la BD en AWS RDS
                    var cuentas = (await _eurekaBankService.GetCuentasAsync())?.ToList() ?? new List<MovimientoServiceRef.CuentaData>();
                    string uLower = u.ToLower();
                    var cuentaActiva = cuentas.FirstOrDefault(c =>
                        (!string.IsNullOrEmpty(c.NombreCliente) && c.NombreCliente.ToLower().Contains(uLower)) ||
                        (!string.IsNullOrEmpty(c.EmailCliente) && c.EmailCliente.ToLower().Contains(uLower)))
                        ?? cuentas.FirstOrDefault();

                    string nombreCompleto = cuentaActiva?.NombreCliente ?? u;
                    string cuentaPrincipal = cuentaActiva?.Codigo ?? string.Empty;
                    string moneda = cuentaActiva?.Moneda ?? string.Empty;
                    string cuentasUsuario = !string.IsNullOrEmpty(cuentaPrincipal)
                        ? $"{cuentaPrincipal} ({moneda})"
                        : "Sin cuentas registradas";

                    HttpContext.Session.SetString("Usuario", u);
                    HttpContext.Session.SetString("NombreCompleto", nombreCompleto);
                    HttpContext.Session.SetString("CuentaPrincipal", cuentaPrincipal);
                    HttpContext.Session.SetString("CuentasUsuario", cuentasUsuario);

                    return RedirectToAction("Index", "Dashboard");
                }

                ViewBag.Error = "Usuario o contraseña incorrectos";
                return View();
            }
            catch (Exception ex)
            {
                ViewBag.Error = $"Error al conectar con el servicio: {ex.Message}";
                return View();
            }
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }
}
