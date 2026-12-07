using System.ComponentModel.DataAnnotations;

namespace CLIWEB_EuBank_SOAPDOTNET_GR08.Models.Mashup
{
    // =========================================================================
    // DTOs del MASHUP (mapeados desde el proxy SOAP MashupServiceRef) y ViewModels de las vistas.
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

    /// <summary>Formulario del establecimiento para generar un QR dinámico (taller, sección 14).</summary>
    public class CrearSolicitudQRViewModel
    {
        [Required(ErrorMessage = "Seleccione el establecimiento.")]
        [Range(1, long.MaxValue, ErrorMessage = "Seleccione el establecimiento.")]
        public long IdEstablecimiento { get; set; }

        [Range(0.01, 100000, ErrorMessage = "El importe debe estar entre 0,01 y 100.000,00.")]
        public decimal Importe { get; set; }

        [StringLength(100)]
        public string? Descripcion { get; set; }
    }

    /// <summary>Vista QRGenerado: imagen PNG (QRCoder) de la URL /PagosQR/Resolver/{token}.</summary>
    public class QRGeneradoViewModel
    {
        public SolicitudDto Solicitud { get; set; } = new();
        public string UrlPago { get; set; } = "";
        public string QRBase64 { get; set; } = "";
    }

    /// <summary>Vista ConfirmarPago: datos de la solicitud (del servidor) y cuentas propias del cliente.</summary>
    public class ConfirmarPagoViewModel
    {
        public SolicitudDto Solicitud { get; set; } = new();
        public List<CuentaClienteDto> Cuentas { get; set; } = new();
        public string IdempotencyKey { get; set; } = "";
    }

    public class RegistrarEstablecimientoViewModel
    {
        [Required(ErrorMessage = "El nombre comercial es obligatorio."), StringLength(120)]
        public string NombreComercial { get; set; } = "";

        [Required(ErrorMessage = "La identificación tributaria es obligatoria.")]
        [RegularExpression("^[0-9]{13}$", ErrorMessage = "El RUC debe tener 13 dígitos.")]
        public string IdentificacionTributaria { get; set; } = "";

        [StringLength(200)]
        public string? Direccion { get; set; }

        [StringLength(20)]
        public string? Telefono { get; set; }

        [EmailAddress(ErrorMessage = "El correo no es válido."), StringLength(120)]
        public string? Correo { get; set; }

        [Required(ErrorMessage = "La cuenta receptora es obligatoria.")]
        [RegularExpression("^[0-9]{8}$", ErrorMessage = "La cuenta tiene 8 dígitos.")]
        public string IdCuentaReceptora { get; set; } = "";
    }

    /// <summary>Conversión monetaria informativa (Frankfurter): no modifica saldos.</summary>
    public class ConversionViewModel
    {
        public List<CuentaClienteDto> Cuentas { get; set; } = new();
        public string? Cuenta { get; set; }
        public decimal? Cantidad { get; set; }
        public string Origen { get; set; } = "USD";
        public string Destino { get; set; } = "EUR";
        public decimal? Tasa { get; set; }
        public decimal? Resultado { get; set; }
        public string? FechaTasa { get; set; }
        public string? Error { get; set; }
    }
}
