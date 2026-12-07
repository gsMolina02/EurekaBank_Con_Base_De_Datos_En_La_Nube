using Microsoft.AspNetCore.Mvc;
using WS_EuBank_RESTDOTNET_GR08.Models.Mashup;
using WS_EuBank_RESTDOTNET_GR08.Services.Mashup;

namespace WS_EuBank_RESTDOTNET_GR08.Controllers
{
    /// <summary>
    /// Recurso RESTful del MASHUP EurekaBank (/api/mashup): pagos con QR dinámico y agencias,
    /// persistidos con Entity Framework Core. El portal web lo combina con servicios externos
    /// (Frankfurter, OpenStreetMap, OSRM, QRCoder, html5-qrcode).
    ///
    /// Errores: 400 datos o regla de negocio no válidos, 403 operación no permitida al usuario,
    /// 404 recurso inexistente, 500 error interno (sin detalles). Cuerpo: { "mensaje": "..." }.
    /// Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
    /// </summary>
    [ApiController]
    [Route("api/mashup")]
    [Produces("application/json")]
    public class MashupController : ControllerBase
    {
        private readonly PerfilService _perfiles;
        private readonly EstablecimientoService _establecimientos;
        private readonly SolicitudQRService _solicitudes;
        private readonly PagoQRService _pagos;
        private readonly AgenciaService _agencias;
        private readonly ILogger<MashupController> _logger;

        public MashupController(PerfilService perfiles, EstablecimientoService establecimientos,
            SolicitudQRService solicitudes, PagoQRService pagos, AgenciaService agencias,
            ILogger<MashupController> logger)
        {
            _perfiles = perfiles;
            _establecimientos = establecimientos;
            _solicitudes = solicitudes;
            _pagos = pagos;
            _agencias = agencias;
            _logger = logger;
        }

        // ---------------------------------------------------------------- Perfil

        /// <summary>GET /api/mashup/perfil/{usuario}: rol (Cliente / Administrador) y cliente asociado.</summary>
        [HttpGet("perfil/{usuario}")]
        public Task<IActionResult> Perfil(string usuario) => Responder(() => _perfiles.ComoDtoAsync(usuario));

        /// <summary>GET /api/mashup/cuentas/{usuario}: cuentas propias del cliente.</summary>
        [HttpGet("cuentas/{usuario}")]
        public Task<IActionResult> Cuentas(string usuario) => Responder(() => _perfiles.CuentasClienteAsync(usuario));

        // ---------------------------------------------------------- Establecimientos (Administrador)

        /// <summary>GET /api/mashup/establecimientos?usuario=&amp;soloActivos=</summary>
        [HttpGet("establecimientos")]
        public Task<IActionResult> Establecimientos([FromQuery] string? usuario, [FromQuery] bool soloActivos = false) =>
            Responder(() => _establecimientos.ListarAsync(usuario, soloActivos));

        /// <summary>POST /api/mashup/establecimientos</summary>
        [HttpPost("establecimientos")]
        public Task<IActionResult> RegistrarEstablecimiento([FromBody] RegistrarEstablecimientoRequest? r) =>
            Responder(() => _establecimientos.RegistrarAsync(r ?? new RegistrarEstablecimientoRequest()));

        /// <summary>PUT /api/mashup/establecimientos/{id}/estado  { "usuario": "...", "activo": false }</summary>
        [HttpPut("establecimientos/{id:long}/estado")]
        public Task<IActionResult> CambiarEstado(long id, [FromBody] CambiarEstadoRequest? r) =>
            Responder(() => _establecimientos.CambiarEstadoAsync(id, r ?? new CambiarEstadoRequest()));

        // ---------------------------------------------------------- Solicitudes de pago QR (QR dinámico)

        /// <summary>POST /api/mashup/solicitudes  { usuario, idEstablecimiento, importe, descripcion } (Administrador)</summary>
        [HttpPost("solicitudes")]
        public Task<IActionResult> CrearSolicitud([FromBody] CrearSolicitudRequest? r) =>
            Responder(() => _solicitudes.CrearAsync(r ?? new CrearSolicitudRequest()));

        /// <summary>GET /api/mashup/solicitudes?usuario= : solicitudes recientes (Administrador)</summary>
        [HttpGet("solicitudes")]
        public Task<IActionResult> Solicitudes([FromQuery] string? usuario) =>
            Responder(() => _solicitudes.ListarAsync(usuario));

        /// <summary>GET /api/mashup/solicitudes/{token}?usuario= : resolver el QR escaneado (Cliente)</summary>
        [HttpGet("solicitudes/{token}")]
        public Task<IActionResult> Resolver(string token, [FromQuery] string? usuario) =>
            Responder(() => _solicitudes.ResolverAsync(usuario, token));

        /// <summary>POST /api/mashup/solicitudes/{token}/cancelacion  { usuario } (Administrador)</summary>
        [HttpPost("solicitudes/{token}/cancelacion")]
        public Task<IActionResult> Cancelar(string token, [FromBody] UsuarioRequest? r) =>
            Responder(() => _solicitudes.CancelarAsync(r?.Usuario, token));

        // ---------------------------------------------------------- Pagos

        /// <summary>POST /api/mashup/pagos  { usuario, token, cuentaOrigen, idempotencyKey } (sin importe)</summary>
        [HttpPost("pagos")]
        public Task<IActionResult> Pagar([FromBody] PagarRequest? r) =>
            Responder(async () => new PagoResultadoDto
            {
                Referencia = await _pagos.PagarAsync(r ?? new PagarRequest()),
                Mensaje = "Pago QR confirmado."
            });

        /// <summary>GET /api/mashup/pagos/{referencia}?usuario= : comprobante</summary>
        [HttpGet("pagos/{referencia}")]
        public Task<IActionResult> Comprobante(string referencia, [FromQuery] string? usuario) =>
            Responder(() => _pagos.ComprobanteAsync(usuario, referencia));

        /// <summary>GET /api/mashup/pagos?usuario=&amp;cuenta= : historial del cliente</summary>
        [HttpGet("pagos")]
        public Task<IActionResult> Historial([FromQuery] string? usuario, [FromQuery] string? cuenta) =>
            Responder(() => _pagos.HistorialAsync(usuario, cuenta));

        // ---------------------------------------------------------- Agencias

        /// <summary>GET /api/mashup/agencias : agencias activas con coordenadas</summary>
        [HttpGet("agencias")]
        public Task<IActionResult> Agencias() => Responder(() => _agencias.ListarActivasAsync());

        // ----------------------------------------------------------------------

        private async Task<IActionResult> Responder<T>(Func<Task<T>> accion)
        {
            try
            {
                return Ok(await accion());
            }
            catch (ReglaNegocioException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
            catch (AccesoDenegadoException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { mensaje = ex.Message });
            }
            catch (NoEncontradoException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error interno en /api/mashup");
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new { mensaje = "Error interno del servidor. La operación no se realizó." });
            }
        }
    }
}
