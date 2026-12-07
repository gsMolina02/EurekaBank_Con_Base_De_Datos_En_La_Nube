using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WS_EuBank_RESTDOTNET_GR08.Models.Mashup
{
    // =========================================================================
    // Entidades del MASHUP (Entity Framework Core) mapeadas al esquema SQL Server
    // `eurekabank`. Las tablas del core bancario conservan exactamente los nombres
    // de Crea_BD.sql (Cuenta, Cliente, Movimiento...). Las cuentas son CHAR(8) y
    // los clientes CHAR(5).
    // Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
    // =========================================================================

    /// <summary>Cliente del banco (tabla Cliente).</summary>
    [Table("Cliente")]
    public class Cliente
    {
        [Key, Column("chr_cliecodigo"), StringLength(5)]
        public string IdCliente { get; set; } = "";

        [Column("vch_cliepaterno")]
        public string Paterno { get; set; } = "";

        [Column("vch_cliematerno")]
        public string Materno { get; set; } = "";

        [Column("vch_clienombre")]
        public string Nombre { get; set; } = "";

        [NotMapped]
        public string NombreCompleto => $"{Nombre} {Paterno} {Materno}".Trim();

        public ICollection<Cuenta> Cuentas { get; set; } = new List<Cuenta>();
    }

    /// <summary>Cuenta bancaria (tabla Cuenta). El saldo solo cambia con Debitar/Acreditar.</summary>
    [Table("Cuenta")]
    public class Cuenta
    {
        [Key, Column("chr_cuencodigo"), StringLength(8)]
        public string IdCuenta { get; set; } = "";

        [Column("chr_cliecodigo")]
        public string IdCliente { get; set; } = "";

        [Column("chr_monecodigo")]
        public string IdMoneda { get; set; } = "";

        [Column("dec_cuensaldo", TypeName = "decimal(12,2)")]
        public decimal Saldo { get; private set; }

        [Column("vch_cuenestado")]
        public string Estado { get; set; } = "";

        [Column("int_cuencontmov")]
        public int ContadorMovimientos { get; private set; }

        public Cliente? Cliente { get; set; }

        [NotMapped]
        public bool Activa => string.Equals(Estado, "ACTIVO", StringComparison.OrdinalIgnoreCase);

        /// <summary>Encapsulamiento: valida el saldo y devuelve el número del nuevo movimiento.</summary>
        public int Debitar(decimal importe)
        {
            if (importe <= 0) throw new ReglaNegocioException("El importe debe ser mayor que cero.");
            if (Saldo < importe) throw new ReglaNegocioException("Saldo insuficiente.");
            Saldo -= importe;
            return ++ContadorMovimientos;
        }

        public int Acreditar(decimal importe)
        {
            if (importe <= 0) throw new ReglaNegocioException("El importe debe ser mayor que cero.");
            Saldo += importe;
            return ++ContadorMovimientos;
        }
    }

    /// <summary>Movimiento de una cuenta (tabla Movimiento, PK compuesta cuenta + número).</summary>
    [Table("Movimiento")]
    public class Movimiento
    {
        [Column("chr_cuencodigo")]
        public string IdCuenta { get; set; } = "";

        [Column("int_movinumero")]
        public int Numero { get; set; }

        [Column("dtt_movifecha", TypeName = "date")]
        public DateTime Fecha { get; set; }

        [Column("chr_emplcodigo")]
        public string IdEmpleado { get; set; } = "";

        [Column("chr_tipocodigo")]
        public string Tipo { get; set; } = "";

        [Column("dec_moviimporte", TypeName = "decimal(12,2)")]
        public decimal Importe { get; set; }

        [Column("chr_cuenreferencia")]
        public string? CuentaReferencia { get; set; }
    }

    /// <summary>Credenciales de acceso (tabla Usuario; cada usuario es un empleado).</summary>
    [Table("Usuario")]
    public class Usuario
    {
        [Key, Column("chr_emplcodigo")]
        public string IdEmpleado { get; set; } = "";

        [Column("vch_emplusuario")]
        public string Nombre { get; set; } = "";

        [Column("vch_emplestado")]
        public string? Estado { get; set; }

        public Empleado? Empleado { get; set; }
    }

    [Table("Empleado")]
    public class Empleado
    {
        [Key, Column("chr_emplcodigo")]
        public string IdEmpleado { get; set; } = "";

        [Column("vch_emplpaterno")]
        public string Paterno { get; set; } = "";

        [Column("vch_emplmaterno")]
        public string Materno { get; set; } = "";

        [Column("vch_emplnombre")]
        public string Nombre { get; set; } = "";
    }

    /// <summary>Permiso de un usuario sobre un módulo (el módulo 2 "Tablas" identifica al Administrador).</summary>
    [Table("Permiso")]
    public class Permiso
    {
        public const int ModuloTablas = 2;

        [Column("chr_emplcodigo")]
        public string IdEmpleado { get; set; } = "";

        [Column("int_moducodigo")]
        public int Modulo { get; set; }

        [Column("vch_permestado")]
        public string Estado { get; set; } = "";
    }

    /// <summary>Establecimiento comercial que cobra con QR (tabla establecimientos).</summary>
    [Table("establecimientos")]
    public class Establecimiento
    {
        [Key, Column("id_establecimiento")]
        public long IdEstablecimiento { get; set; }

        [Required, StringLength(120), Column("nombre")]
        public string NombreComercial { get; set; } = "";

        [Required, StringLength(13), Column("ruc")]
        public string IdentificacionTributaria { get; set; } = "";

        [StringLength(200), Column("direccion")]
        public string? Direccion { get; set; }

        [StringLength(20), Column("telefono")]
        public string? Telefono { get; set; }

        [StringLength(120), Column("correo")]
        public string? Correo { get; set; }

        /// <summary>Cuenta receptora de los pagos.</summary>
        [Required, Column("id_cuenta_receptora")]
        public string IdCuentaReceptora { get; set; } = "";

        [Column("estado")]
        public string Estado { get; set; } = "ACTIVO";

        public Cuenta? CuentaReceptora { get; set; }

        [NotMapped]
        public bool Activo
        {
            get => string.Equals(Estado, "ACTIVO", StringComparison.OrdinalIgnoreCase);
            set => Estado = value ? "ACTIVO" : "INACTIVO";
        }
    }

    /// <summary>Estados de solicitudes y pagos QR (tabla 26 del taller).</summary>
    public static class EstadoPagoQR
    {
        public const string Pendiente = "PENDIENTE";
        public const string Confirmado = "CONFIRMADO";
        public const string Rechazado = "RECHAZADO";
        public const string Expirado = "EXPIRADO";
        public const string Cancelado = "CANCELADO";
    }

    /// <summary>QR dinámico: solicitud de cobro con token aleatorio, importe y vencimiento.</summary>
    [Table("solicitudes_pago_qr")]
    public class SolicitudPagoQR
    {
        [Key, Column("id_solicitud")]
        public long IdSolicitud { get; set; }

        /// <summary>Token aleatorio, único y no predecible (64 caracteres hexadecimales).</summary>
        [Required, StringLength(64), Column("token")]
        public string Token { get; set; } = "";

        [Column("id_establecimiento")]
        public long IdEstablecimiento { get; set; }

        [Column("importe", TypeName = "decimal(15,2)")]
        public decimal Importe { get; set; }

        [StringLength(3), Column("moneda")]
        public string Moneda { get; set; } = "USD";

        [StringLength(100), Column("descripcion")]
        public string? Descripcion { get; set; }

        [Column("fecha_creacion_utc")]
        public DateTime FechaCreacionUtc { get; set; }

        [Column("fecha_expiracion_utc")]
        public DateTime FechaExpiracionUtc { get; set; }

        [Column("pagada")]
        public bool Pagada { get; set; }

        [Column("id_pago")]
        public long? IdPago { get; set; }

        [Column("estado")]
        public string Estado { get; set; } = EstadoPagoQR.Pendiente;

        [Column("usuario_creacion")]
        public string? UsuarioCreacion { get; set; }

        public bool Vencida(DateTime ahoraUtc) => FechaExpiracionUtc <= ahoraUtc;

        /// <summary>Estado que se muestra: una solicitud pendiente y vencida se presenta como EXPIRADO.</summary>
        public string EstadoVigente(DateTime ahoraUtc) =>
            Estado == EstadoPagoQR.Pendiente && Vencida(ahoraUtc) ? EstadoPagoQR.Expirado : Estado;
    }

    /// <summary>Pago QR confirmado (uno por solicitud). Nunca se elimina.</summary>
    [Table("pagos_qr")]
    public class PagoQR
    {
        [Key, Column("id_pago")]
        public long IdPago { get; set; }

        [Required, Column("referencia")]
        public Guid Referencia { get; set; }

        [Column("id_solicitud")]
        public long IdSolicitud { get; set; }

        [Column("id_cliente")]
        public string IdCliente { get; set; } = "";

        [Column("id_cuenta_origen")]
        public string IdCuentaOrigen { get; set; } = "";

        [Column("id_cuenta_destino")]
        public string IdCuentaDestino { get; set; } = "";

        [Column("importe", TypeName = "decimal(15,2)")]
        public decimal Importe { get; set; }

        [StringLength(3), Column("moneda")]
        public string Moneda { get; set; } = "USD";

        [Column("fecha_pago_utc")]
        public DateTime FechaPagoUtc { get; set; }

        [StringLength(20), Column("estado")]
        public string Estado { get; set; } = EstadoPagoQR.Confirmado;

        [StringLength(100), Column("idempotency_key")]
        public string IdempotencyKey { get; set; } = "";

        public SolicitudPagoQR? Solicitud { get; set; }
    }

    /// <summary>Agencia con coordenadas (tabla agencias).</summary>
    [Table("agencias")]
    public class Agencia
    {
        [Key, Column("id_agencia")]
        public long IdAgencia { get; set; }

        [Required, StringLength(15), Column("codigo")]
        public string Codigo { get; set; } = "";

        [Required, StringLength(100), Column("nombre")]
        public string Nombre { get; set; } = "";

        [Required, StringLength(200), Column("direccion")]
        public string Direccion { get; set; } = "";

        [Required, StringLength(80), Column("ciudad")]
        public string Ciudad { get; set; } = "";

        [Column("telefono")]
        public string? Telefono { get; set; }

        [Column("horario")]
        public string? Horario { get; set; }

        [Column("latitud", TypeName = "decimal(10,7)")]
        public decimal Latitud { get; set; }

        [Column("longitud", TypeName = "decimal(10,7)")]
        public decimal Longitud { get; set; }

        [Column("estado")]
        public string Estado { get; set; } = "ACTIVA";
    }

    /// <summary>Error de regla de negocio (400): el servicio revierte la transacción.</summary>
    public class ReglaNegocioException : Exception
    {
        public ReglaNegocioException(string mensaje) : base(mensaje) { }
    }

    /// <summary>Operación no permitida al usuario (403): cuenta o comprobante ajeno, rol insuficiente.</summary>
    public class AccesoDenegadoException : Exception
    {
        public AccesoDenegadoException(string mensaje) : base(mensaje) { }
    }

    /// <summary>Recurso inexistente (404).</summary>
    public class NoEncontradoException : Exception
    {
        public NoEncontradoException(string mensaje) : base(mensaje) { }
    }
}
