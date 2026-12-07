using CLIWEB_EuBank_RESTDOTNET_GR08.Filters;
using CLIWEB_EuBank_RESTDOTNET_GR08.Models.Mashup;
using Microsoft.AspNetCore.Mvc;

namespace CLIWEB_EuBank_RESTDOTNET_GR08.ViewComponents
{
    /// <summary>Enlaces del MASHUP en la barra superior según el rol (Cliente / Administrador).</summary>
    public class MenuMashupViewComponent : ViewComponent
    {
        public async Task<IViewComponentResult> InvokeAsync()
        {
            PerfilDto? perfil = null;
            try
            {
                perfil = await PerfilSesion.ObtenerAsync(HttpContext);
            }
            catch
            {
                // Si el servidor no responde, se muestran solo los enlaces públicos (divisas y agencias).
            }
            return View(perfil);
        }
    }
}
