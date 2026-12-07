namespace WS_EuBank_RESTDOTNET_GR08.Models.Mashup
{
    // =========================================================================
    // Contrato JSON de /api/mashup (System.Text.Json, camelCase).
    // Ningún request de pago incluye el importe: siempre se toma del servidor.
    // =========================================================================

    public class PerfilDto
    {
        public string Usuario { get; set; } = "";
        public bool EsAdministrador { get; set; }
        public bool EsCliente { get; set; }
        public string? IdCliente { get; set; }
        public string? NombreCliente { get; set; }
    }

    public class CuentaClienteDto
    {
        public string Cuenta { get; set; } = "";
        public decimal Saldo { get; set; }
        public string Moneda { get; set; } = "USD";
        public string Estado { get; set; } = "";
    }

    public class EstablecimientoDto
    {
        public long IdEstablecimiento { get; set; }
        public string NombreComercial { get; set; } = "";
        public string IdentificacionTributaria { get; set; } = "";
        public string? Direccion { get; set; }
        public string? Telefono { get; set; }
        public string? Correo { get; set; }
        public string IdCuentaReceptora { get; set; } = "";
        public bool Activo { get; set; }
    }

    public class RegistrarEstablecimientoRequest
    {
        public string? Usuario { get; set; }
        public string? NombreComercial { get; set; }
        public string? IdentificacionTributaria { get; set; }
        public string? Direccion { get; set; }
        public string? Telefono { get; set; }
        public string? Correo { get; set; }
        public string? IdCuentaReceptora { get; set; }
    }

    public class CambiarEstadoRequest
    {
        public string? Usuario { get; set; }
        public bool Activo { get; set; }
    }

    public class UsuarioRequest
    {
        public string? Usuario { get; set; }
    }

    public class CrearSolicitudRequest
    {
        public string? Usuario { get; set; }
        public long IdEstablecimiento { get; set; }
        public decimal Importe { get; set; }
        public string? Descripcion { get; set; }
    }

    public class SolicitudDto
    {
        public string Token { get; set; } = "";
        public long IdEstablecimiento { get; set; }
        public string NombreComercial { get; set; } = "";
        public decimal Importe { get; set; }
        public string Moneda { get; set; } = "USD";
        public string? Descripcion { get; set; }
        public DateTime FechaCreacionUtc { get; set; }
        public DateTime FechaExpiracionUtc { get; set; }
        public bool Pagada { get; set; }
        public string Estado { get; set; } = "";
        public string? ReferenciaPago { get; set; }
    }

    /// <summary>POST /pagos: token de la solicitud, cuenta propia y clave de idempotencia (sin importe).</summary>
    public class PagarRequest
    {
        public string? Usuario { get; set; }
        public string? Token { get; set; }
        public string? CuentaOrigen { get; set; }
        public string? IdempotencyKey { get; set; }
    }

    public class PagoResultadoDto
    {
        public Guid Referencia { get; set; }
        public string Mensaje { get; set; } = "";
    }

    public class ComprobanteDto
    {
        public Guid Referencia { get; set; }
        public string Estado { get; set; } = "";
        public decimal Importe { get; set; }
        public string Moneda { get; set; } = "USD";
        public DateTime FechaPagoUtc { get; set; }
        public string CuentaOrigen { get; set; } = "";
        public string CuentaDestino { get; set; } = "";
        public string Cliente { get; set; } = "";
        public string NombreComercial { get; set; } = "";
        public string IdentificacionTributaria { get; set; } = "";
        public string? Descripcion { get; set; }
    }

    public class AgenciaDto
    {
        public long IdAgencia { get; set; }
        public string Codigo { get; set; } = "";
        public string Nombre { get; set; } = "";
        public string Direccion { get; set; } = "";
        public string Ciudad { get; set; } = "";
        public string? Telefono { get; set; }
        public string? Horario { get; set; }
        public decimal Latitud { get; set; }
        public decimal Longitud { get; set; }
    }
}
