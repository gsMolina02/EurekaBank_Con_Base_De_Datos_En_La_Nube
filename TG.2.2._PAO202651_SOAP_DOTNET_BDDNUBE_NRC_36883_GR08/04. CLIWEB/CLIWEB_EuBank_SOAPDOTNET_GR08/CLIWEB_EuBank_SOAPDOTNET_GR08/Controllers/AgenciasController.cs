using CLIWEB_EuBank_SOAPDOTNET_GR08.Filters;
using CLIWEB_EuBank_SOAPDOTNET_GR08.Services.Mashup;
using Microsoft.AspNetCore.Mvc;

namespace CLIWEB_EuBank_SOAPDOTNET_GR08.Controllers
{
    /// <summary>
    /// "Encuentra tu agencia" (taller, Parte Práctica Tres): Leaflet + OpenStreetMap + geolocalización
    /// del navegador + OSRM (Table para la agencia más conveniente, Route para rutas alternativas).
    /// Las agencias vienen de MySQL a través del servidor SOAP; el navegador nunca accede a la base.
    /// </summary>
    public class AgenciasController : Controller
    {
        private readonly MashupApiClient _api;

        public AgenciasController(MashupApiClient api)
        {
            _api = api;
        }

        [HttpGet]
        [SesionRequerida]
        public IActionResult Index() => View();

        /// <summary>GET /api/agencias: agencias activas en JSON (idAgencia, codigo, nombre, ..., latitud, longitud).</summary>
        [HttpGet("/api/agencias")]
        public async Task<IActionResult> ObtenerAgencias()
        {
            try
            {
                return Ok(await _api.AgenciasAsync());
            }
            catch (MashupApiException ex)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new { mensaje = ex.Message });
            }
        }
    }
}
