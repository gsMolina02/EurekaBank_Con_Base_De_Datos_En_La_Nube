using System.Net;
using System.Text.Json;
using CLIWEB_EuBank_SOAPDOTNET_GR08.Models.Mashup;
using CLIWEB_EuBank_SOAPDOTNET_GR08.Services.Mashup;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace CLIWEB_EuBank_SOAPDOTNET_GR08.Filters
{
    /// <summary>Roles del MASHUP (los decide el servidor a partir del usuario de la sesión).</summary>
    public static class RolMashup
    {
        public const string Cliente = "CLIENTE";
        public const string Administrador = "ADMIN";
    }

    /// <summary>Perfil del usuario de la sesión, consultado una vez a MashupService.ObtenerPerfil y guardado en sesión.</summary>
    public static class PerfilSesion
    {
        private const string Clave = "Mashup.Perfil";

        public static async Task<PerfilDto?> ObtenerAsync(HttpContext http)
        {
            string? usuario = http.Session.GetString("Usuario");
            if (string.IsNullOrEmpty(usuario)) return null;

            string? json = http.Session.GetString(Clave);
            if (!string.IsNullOrEmpty(json))
            {
                var guardado = JsonSerializer.Deserialize<PerfilDto>(json);
                if (guardado != null && string.Equals(guardado.Usuario, usuario, StringComparison.OrdinalIgnoreCase))
                    return guardado;
            }

            var api = http.RequestServices.GetRequiredService<MashupApiClient>();
            var perfil = await api.PerfilAsync(usuario);
            http.Session.SetString(Clave, JsonSerializer.Serialize(perfil));
            return perfil;
        }
    }

    /// <summary>
    /// Exige sesión iniciada en el portal (login existente con la tabla Usuario) y, opcionalmente, un rol
    /// del MASHUP. Equivale al [Authorize] del taller sin cambiar el inicio de sesión existente.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
    public class SesionRequeridaAttribute : Attribute, IAsyncActionFilter
    {
        private readonly string[] _roles;

        public SesionRequeridaAttribute(params string[] roles)
        {
            _roles = roles;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var http = context.HttpContext;
            if (string.IsNullOrEmpty(http.Session.GetString("Usuario")))
            {
                context.Result = new RedirectToActionResult("Login", "Auth", null);
                return;
            }

            PerfilDto? perfil;
            try
            {
                perfil = await PerfilSesion.ObtenerAsync(http);
            }
            catch (MashupApiException ex)
            {
                context.Result = Error(context, ex.Status == HttpStatusCode.Forbidden ? 403 : 503,
                    ex.Status == HttpStatusCode.Forbidden ? "Acceso denegado" : "Servicio no disponible", ex.Message);
                return;
            }

            bool permitido = _roles.Length == 0 || _roles.Any(r =>
                (r == RolMashup.Cliente && perfil!.EsCliente) || (r == RolMashup.Administrador && perfil!.EsAdministrador));
            if (!permitido)
            {
                string requerido = _roles.Contains(RolMashup.Administrador) && !_roles.Contains(RolMashup.Cliente)
                    ? "Esta opción está reservada al Administrador del establecimiento."
                    : "Esta opción requiere un usuario con cuentas de cliente en EurekaBank.";
                context.Result = Error(context, 403, "Acceso denegado", requerido);
                return;
            }

            http.Items["MashupPerfil"] = perfil;
            await next();
        }

        public static IActionResult Error(ActionContext context, int status, string titulo, string mensaje)
        {
            var viewData = new ViewDataDictionary(new Microsoft.AspNetCore.Mvc.ModelBinding.EmptyModelMetadataProvider(),
                context.ModelState);
            viewData["Title"] = titulo;
            viewData["Titulo"] = titulo;
            viewData["Mensaje"] = mensaje;
            return new ViewResult
            {
                ViewName = "~/Views/Shared/ErrorMashup.cshtml",
                ViewData = viewData,
                StatusCode = status
            };
        }
    }
}
