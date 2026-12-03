namespace WS_EuBank_RESTDOTNET_GR08.Models
{
    /// <summary>
    /// Resultado detallado de una operacion bancaria (Deposito, Retiro, Transferencia).
    /// JSON: success, message, tipoOperacion, cuenta, cuentaDestino, importe, nuevoSaldo, nromov, titular.
    /// </summary>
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
}
