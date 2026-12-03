using Microsoft.AspNetCore.Mvc;
using WS_EuBank_RESTDOTNET_GR08.Models;
using WS_EuBank_RESTDOTNET_GR08.Services;

namespace WS_EuBank_RESTDOTNET_GR08.Controllers
{
    /// <summary>
    /// Recurso RESTful CoreBancarioController (/api/coreBancario).
    /// Mismo contrato JSON que CoreBancarioResource de TG.2.3 (RESTful Java).
    /// Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
    /// </summary>
    [ApiController]
    [Route("api/coreBancario")]
    [Produces("application/json")]
    public class CoreBancarioController : ControllerBase
    {
        private readonly EurekaService _service;
        private readonly ILogger<CoreBancarioController> _logger;

        public CoreBancarioController(EurekaService service, ILogger<CoreBancarioController> logger)
        {
            _service = service;
            _logger = logger;
        }

        /// <summary>POST /api/coreBancario/login  { "usuario": "...", "clave": "..." }</summary>
        [HttpPost("login")]
        public async Task<IActionResult> ValidarIngreso([FromBody] LoginRequest? request)
        {
            bool exito;
            try
            {
                string? clave = !string.IsNullOrEmpty(request?.Clave) ? request.Clave : request?.Password;
                exito = await _service.ValidarIngresoAsync(request?.Usuario, clave);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en login");
                exito = false;
            }
            return Ok(new
            {
                success = exito,
                message = exito ? "Inicio de sesión correcto" : "Credenciales inválidas"
            });
        }

        /// <summary>GET /api/coreBancario/cuentas</summary>
        [HttpGet("cuentas")]
        public async Task<IActionResult> GetCuentas()
        {
            try
            {
                return Ok(await _service.ListarCuentasAsync());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al listar cuentas");
                return Ok(Array.Empty<CuentaDto>());
            }
        }

        /// <summary>GET /api/coreBancario/cuenta/{cuenta}</summary>
        [HttpGet("cuenta/{cuenta}")]
        public async Task<IActionResult> GetCuenta(string cuenta)
        {
            try
            {
                CuentaDto? dto = await _service.ObtenerCuentaAsync(cuenta);
                if (dto != null) return Ok(dto);
                return NotFound(new { error = "Cuenta no encontrada" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener cuenta {Cuenta}", cuenta);
                return StatusCode(StatusCodes.Status500InternalServerError, new { error = ex.Message });
            }
        }

        /// <summary>GET /api/coreBancario/movimientos/{cuenta}</summary>
        [HttpGet("movimientos/{cuenta}")]
        public async Task<IActionResult> GetMovimientos(string cuenta)
        {
            try
            {
                return Ok(await _service.LeerMovimientosAsync(cuenta));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al leer movimientos de {Cuenta}", cuenta);
                return Ok(Array.Empty<MovimientoDto>());
            }
        }

        /// <summary>POST /api/coreBancario/deposito  { "cuenta": "...", "importe": 100.0, "codEmp": "0001" }</summary>
        [HttpPost("deposito")]
        public async Task<IActionResult> RegistrarDeposito([FromBody] OperacionRequest? request)
        {
            if (request == null) return Ok(ErrorCuerpo("DEPOSITO", "Error en depósito"));
            return Ok(await _service.RegistrarDepositoAsync(request.Cuenta, request.Importe, request.CodEmp));
        }

        /// <summary>POST /api/coreBancario/retiro  { "cuenta": "...", "importe": 50.0, "codEmp": "0001" }</summary>
        [HttpPost("retiro")]
        public async Task<IActionResult> RegistrarRetiro([FromBody] OperacionRequest? request)
        {
            if (request == null) return Ok(ErrorCuerpo("RETIRO", "Error en retiro"));
            return Ok(await _service.RegistrarRetiroAsync(request.Cuenta, request.Importe, request.CodEmp));
        }

        /// <summary>POST /api/coreBancario/transferencia  { "cuentaOrigen": "...", "cuentaDestino": "...", "importe": 25.0, "codEmp": "0001" }</summary>
        [HttpPost("transferencia")]
        public async Task<IActionResult> RegistrarTransferencia([FromBody] TransferenciaRequest? request)
        {
            if (request == null) return Ok(ErrorCuerpo("TRANSFERENCIA", "Error en transferencia"));
            return Ok(await _service.RegistrarTransferenciaAsync(
                request.CuentaOrigen, request.CuentaDestino, request.Importe, request.CodEmp));
        }

        private static OperationResult ErrorCuerpo(string tipo, string prefijo) => new OperationResult
        {
            Success = false,
            TipoOperacion = tipo,
            Message = $"{prefijo}: el cuerpo JSON es inválido o está vacío."
        };
    }
}
