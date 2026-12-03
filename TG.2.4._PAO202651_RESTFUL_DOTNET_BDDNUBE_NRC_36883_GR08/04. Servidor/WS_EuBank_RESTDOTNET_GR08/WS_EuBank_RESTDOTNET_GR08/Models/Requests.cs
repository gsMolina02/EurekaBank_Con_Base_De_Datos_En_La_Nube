namespace WS_EuBank_RESTDOTNET_GR08.Models
{
    /// <summary>Cuerpo de POST /login: { "usuario": "...", "clave": "..." } (acepta "password" como alias).</summary>
    public class LoginRequest
    {
        public string? Usuario { get; set; }
        public string? Clave { get; set; }
        public string? Password { get; set; }
    }

    /// <summary>Cuerpo de POST /deposito y /retiro: { "cuenta": "...", "importe": 0.0, "codEmp": "0001" }.</summary>
    public class OperacionRequest
    {
        public string? Cuenta { get; set; }
        public decimal Importe { get; set; }
        public string? CodEmp { get; set; }
    }

    /// <summary>Cuerpo de POST /transferencia: { "cuentaOrigen": "...", "cuentaDestino": "...", "importe": 0.0, "codEmp": "0001" }.</summary>
    public class TransferenciaRequest
    {
        public string? CuentaOrigen { get; set; }
        public string? CuentaDestino { get; set; }
        public decimal Importe { get; set; }
        public string? CodEmp { get; set; }
    }
}
