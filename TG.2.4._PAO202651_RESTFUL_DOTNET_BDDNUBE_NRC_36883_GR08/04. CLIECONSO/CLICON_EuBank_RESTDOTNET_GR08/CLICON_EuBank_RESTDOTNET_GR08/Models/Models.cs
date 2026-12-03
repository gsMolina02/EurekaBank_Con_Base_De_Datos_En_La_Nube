namespace CLICON_EuBank_RESTDOTNET_GR08.Models
{
    // ======================================================================
    // DTOs del contrato JSON de la API /api/coreBancario (System.Text.Json, camelCase)
    // ======================================================================

    /// <summary>Respuesta de GET /cuentas y /cuenta/{cuenta}.</summary>
    public class CuentaDto
    {
        public string Cuenta { get; set; } = "";
        public string Cliente { get; set; } = "";
        public decimal Saldo { get; set; }
        public string Moneda { get; set; } = "";
        public string Estado { get; set; } = "";
        public int ContMov { get; set; }
    }

    /// <summary>Respuesta de GET /movimientos/{cuenta}.</summary>
    public class MovimientoDto
    {
        public string Cuenta { get; set; } = "";
        public int Nromov { get; set; }
        public DateTime Fecha { get; set; }
        public string Tipo { get; set; } = "";
        public string Accion { get; set; } = "";
        public decimal Importe { get; set; }
    }

    /// <summary>Respuesta de POST /login.</summary>
    public class LoginResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = "";
    }

    /// <summary>Respuesta de POST /deposito, /retiro y /transferencia.</summary>
    public class OperationResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = "";
        public string? TipoOperacion { get; set; }
        public string? Cuenta { get; set; }
        public string? CuentaDestino { get; set; }
        public decimal Importe { get; set; }
        public decimal NuevoSaldo { get; set; }
        public int Nromov { get; set; }
        public string? Titular { get; set; }
    }

    // ======================================================================
    // Modelos de presentacion del cliente
    // ======================================================================

    public class Account
    {
        public string Codigo { get; set; } = "";
        public string NombreCliente { get; set; } = "";
        public string Moneda { get; set; } = "";
        public decimal Saldo { get; set; }
        public string Estado { get; set; } = "";
        public int ContMov { get; set; }
    }

    public class Movement
    {
        public int Numero { get; set; }
        public DateTime Fecha { get; set; }
        public string Tipo { get; set; } = "";
        /// <summary>Importe con signo: positivo si es INGRESO, negativo si es SALIDA.</summary>
        public decimal Importe { get; set; }
        public string? Referencia { get; set; }
        public string CodigoCuenta { get; set; } = "";
        public string NombreCliente { get; set; } = "";
        public decimal SaldoActual { get; set; }
        public string Accion { get; set; } = "";
    }

    public class MovementRequest
    {
        public string Tipo { get; set; } = "";          // DEPOSITO | RETIRO | TRANSFERENCIA
        public string CuentaOrigen { get; set; } = "";
        public string? CuentaDestino { get; set; }
        public decimal Importe { get; set; }
    }
}
