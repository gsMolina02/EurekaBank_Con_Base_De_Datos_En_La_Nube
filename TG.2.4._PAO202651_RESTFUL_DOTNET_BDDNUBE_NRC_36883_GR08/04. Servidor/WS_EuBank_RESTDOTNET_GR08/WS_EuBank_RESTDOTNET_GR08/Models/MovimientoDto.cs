namespace WS_EuBank_RESTDOTNET_GR08.Models
{
    /// <summary>
    /// DTO de un movimiento de cuenta.
    /// JSON: cuenta, nromov, fecha, tipo, accion, importe (igual que TG.2.3).
    /// </summary>
    public class MovimientoDto
    {
        public string Cuenta { get; set; } = "";
        public int Nromov { get; set; }
        public DateTime Fecha { get; set; }
        public string Tipo { get; set; } = "";
        public string Accion { get; set; } = "";
        public decimal Importe { get; set; }
    }
}
