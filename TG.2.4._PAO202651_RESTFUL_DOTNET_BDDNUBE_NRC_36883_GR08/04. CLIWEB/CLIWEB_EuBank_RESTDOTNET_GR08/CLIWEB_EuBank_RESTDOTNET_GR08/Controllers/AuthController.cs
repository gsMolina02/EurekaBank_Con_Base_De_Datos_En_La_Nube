using CLIWEB_EuBank_RESTDOTNET_GR08.Services;
using Microsoft.AspNetCore.Mvc;

namespace CLIWEB_EuBank_RESTDOTNET_GR08.Controllers
{
    public class AuthController : Controller
    {
        private readonly IEurekaBankRestService _eurekaBankService;

        public AuthController(IEurekaBankRestService eurekaBankService)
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

                // POST /api/coreBancario/login
                bool resultado = await _eurekaBankService.LoginAsync(u, p);

                if (resultado)
                {
                    // GET /api/coreBancario/cuentas -> cuenta principal del usuario (titular que contiene el usuario)
                    var cuentas = (await _eurekaBankService.GetCuentasAsync()).ToList();
                    string uLower = u.ToLowerInvariant();
                    var cuentaActiva = cuentas.FirstOrDefault(c =>
                        !string.IsNullOrEmpty(c.NombreCliente) && c.NombreCliente.ToLowerInvariant().Contains(uLower))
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
                ViewBag.Error = $"Error al conectar con el servicio REST: {ex.Message}";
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
