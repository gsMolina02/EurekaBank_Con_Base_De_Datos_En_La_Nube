namespace WS_EuBank_RESTDOTNET_GR08.Models
{
    /// <summary>
    /// DTO que representa una cuenta bancaria con informacion del cliente y moneda.
    /// JSON: cuenta, cliente, saldo, moneda, estado, contMov (igual que TG.2.3).
    /// </summary>
    public class CuentaDto
    {
        public string Cuenta { get; set; } = "";
        public string Cliente { get; set; } = "";
        public decimal Saldo { get; set; }
        public string Moneda { get; set; } = "";
        public string Estado { get; set; } = "";
        public int ContMov { get; set; }
    }
}
