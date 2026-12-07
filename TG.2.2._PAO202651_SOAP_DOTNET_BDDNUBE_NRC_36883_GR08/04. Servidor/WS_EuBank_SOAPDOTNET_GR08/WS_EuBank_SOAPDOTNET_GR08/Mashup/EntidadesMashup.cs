using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WS_EuBank_SOAPDOTNET_GR08.Mashup
{
    // =========================================================================
    // Entidades del MASHUP (Entity Framework 6 + proveedor SQL Server de EF6)
    // mapeadas al esquema SQL Server `eurekabank`. Las tablas del core bancario
    // conservan exactamente los nombres de Crea_BD.sql (Cuenta, Cliente,
    // Movimiento...). Los nombres de clase llevan el prefijo
    // "Banco" para no confundirse con los modelos existentes del servicio SOAP.
    // Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
    // =========================================================================

    /// <summary>Cliente del banco (tabla Cliente).</summary>
    [Table("Cliente")]
    public class BancoCliente
    {
        [Key, Column("chr_cliecodigo"), StringLength(5)]
        public string IdCliente { get; set; }

        [Column("vch_cliepaterno")]
        public string Paterno { get; set; }

        [Column("vch_cliematerno")]
        public string Materno { get; set; }

        [Column("vch_clienombre")]
        public string Nombre { get; set; }

        [NotMapped]
        public string NombreCompleto
        {
            get { return (Nombre + " " + Paterno + " " + Materno).Trim(); }
        }
    }

    /// <summary>Cuenta bancaria (tabla Cuenta). El saldo solo cambia con Debitar/Acreditar.</summary>
    [Table("Cuenta")]
    public class BancoCuenta
    {
        [Key, Column("chr_cuencodigo"), StringLength(8)]
        public string IdCuenta { get; set; }

        [Column("chr_cliecodigo")]
        public string IdCliente { get; set; }

        [Column("chr_monecodigo")]
        public string IdMoneda { get; set; }

        [Column("dec_cuensaldo")]
        public decimal Saldo { get; private set; }

        [Column("vch_cuenestado")]
        public string Estado { get; set; }

        [Column("int_cuencontmov")]
        public int ContadorMovimientos { get; private set; }

        [NotMapped]
        public bool Activa
        {
            get { return string.Equals(Estado, "ACTIVO", StringComparison.OrdinalIgnoreCase); }
        }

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
    public class BancoMovimiento
    {
        [Column("chr_cuencodigo")]
        public string IdCuenta { get; set; }

        [Column("int_movinumero")]
        public int Numero { get; set; }

        [Column("dtt_movifecha")]
        public DateTime Fecha { get; set; }

        [Column("chr_emplcodigo")]
        public string IdEmpleado { get; set; }

        [Column("chr_tipocodigo")]
        public string Tipo { get; set; }

        [Column("dec_moviimporte")]
        public decimal Importe { get; set; }

        [Column("chr_cuenreferencia")]
        public string CuentaReferencia { get; set; }
    }

    /// <summary>Credenciales de acceso (tabla Usuario; cada usuario es un empleado).</summary>
    [Table("Usuario")]
    public class BancoUsuario
    {
        [Key, Column("chr_emplcodigo")]
        public string IdEmpleado { get; set; }

        [Column("vch_emplusuario")]
        public string Nombre { get; set; }

        [Column("vch_emplestado")]
        public string Estado { get; set; }
    }

    [Table("Empleado")]
    public class BancoEmpleado
    {
        [Key, Column("chr_emplcodigo")]
        public string IdEmpleado { get; set; }

        [Column("vch_emplpaterno")]
        public string Paterno { get; set; }

        [Column("vch_emplmaterno")]
        public string Materno { get; set; }

        [Column("vch_emplnombre")]
        public string Nombre { get; set; }
    }

    /// <summary>Permiso de un usuario sobre un módulo (el módulo 2 "Tablas" identifica al Administrador).</summary>
    [Table("Permiso")]
    public class BancoPermiso
    {
        public const int ModuloTablas = 2;

        [Column("chr_emplcodigo")]
        public string IdEmpleado { get; set; }

        [Column("int_moducodigo")]
        public int Modulo { get; set; }

        [Column("vch_permestado")]
        public string Estado { get; set; }
    }

    /// <summary>Establecimiento comercial que cobra con QR (tabla establecimientos).</summary>
    [Table("establecimientos")]
    public class Establecimiento
    {
        [Key, Column("id_establecimiento")]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long IdEstablecimiento { get; set; }

        [Required, StringLength(120), Column("nombre")]
        public string NombreComercial { get; set; }

        [Required, StringLength(13), Column("ruc")]
        public string IdentificacionTributaria { get; set; }

        [StringLength(200), Column("direccion")]
        public string Direccion { get; set; }

        [StringLength(20), Column("telefono")]
        public string Telefono { get; set; }

        [StringLength(120), Column("correo")]
        public string Correo { get; set; }

        /// <summary>Cuenta receptora de los pagos.</summary>
        [Required, Column("id_cuenta_receptora")]
        public string IdCuentaReceptora { get; set; }

        [Column("estado")]
        public string Estado { get; set; } = "ACTIVO";

        [NotMapped]
        public bool Activo
        {
            get { return string.Equals(Estado, "ACTIVO", StringComparison.OrdinalIgnoreCase); }
            set { Estado = value ? "ACTIVO" : "INACTIVO"; }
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
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long IdSolicitud { get; set; }

        /// <summary>Token aleatorio, único y no predecible (64 caracteres hexadecimales).</summary>
        [Required, StringLength(64), Column("token")]
        public string Token { get; set; }

        [Column("id_establecimiento")]
        public long IdEstablecimiento { get; set; }

        [Column("importe")]
        public decimal Importe { get; set; }

        [StringLength(3), Column("moneda")]
        public string Moneda { get; set; } = "USD";

        [StringLength(100), Column("descripcion")]
        public string Descripcion { get; set; }

        /// <summary>UTC (EF6 la materializa como Unspecified: usar Utc()).</summary>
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
        public string UsuarioCreacion { get; set; }

        public bool Vencida(DateTime ahoraUtc)
        {
            return Fechas.Utc(FechaExpiracionUtc) <= ahoraUtc;
        }

        /// <summary>Estado que se muestra: una solicitud pendiente y vencida se presenta como EXPIRADO.</summary>
        public string EstadoVigente(DateTime ahoraUtc)
        {
            return Estado == EstadoPagoQR.Pendiente && Vencida(ahoraUtc) ? EstadoPagoQR.Expirado : Estado;
        }
    }

    /// <summary>Pago QR confirmado (uno por solicitud). Nunca se elimina.</summary>
    [Table("pagos_qr")]
    public class PagoQR
    {
        [Key, Column("id_pago")]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long IdPago { get; set; }

        [Column("referencia")]
        public Guid Referencia { get; set; }

        [Column("id_solicitud")]
        public long IdSolicitud { get; set; }

        [Column("id_cliente")]
        public string IdCliente { get; set; }

        [Column("id_cuenta_origen")]
        public string IdCuentaOrigen { get; set; }

        [Column("id_cuenta_destino")]
        public string IdCuentaDestino { get; set; }

        [Column("importe")]
        public decimal Importe { get; set; }

        [StringLength(3), Column("moneda")]
        public string Moneda { get; set; } = "USD";

        [Column("fecha_pago_utc")]
        public DateTime FechaPagoUtc { get; set; }

        [StringLength(20), Column("estado")]
        public string Estado { get; set; } = EstadoPagoQR.Confirmado;

        [StringLength(100), Column("idempotency_key")]
        public string IdempotencyKey { get; set; }

        public virtual SolicitudPagoQR Solicitud { get; set; }
    }

    /// <summary>Agencia con coordenadas (tabla agencias).</summary>
    [Table("agencias")]
    public class Agencia
    {
        [Key, Column("id_agencia")]
        public long IdAgencia { get; set; }

        [Column("codigo")]
        public string Codigo { get; set; }

        [Column("nombre")]
        public string Nombre { get; set; }

        [Column("direccion")]
        public string Direccion { get; set; }

        [Column("ciudad")]
        public string Ciudad { get; set; }

        [Column("telefono")]
        public string Telefono { get; set; }

        [Column("horario")]
        public string Horario { get; set; }

        [Column("latitud")]
        public decimal Latitud { get; set; }

        [Column("longitud")]
        public decimal Longitud { get; set; }

        [Column("estado")]
        public string Estado { get; set; }
    }

    /// <summary>Las columnas *_utc se guardan en UTC; EF6 las devuelve sin Kind.</summary>
    public static class Fechas
    {
        public static DateTime Utc(DateTime valor)
        {
            if (valor.Kind == DateTimeKind.Utc) return valor;
            if (valor.Kind == DateTimeKind.Local) return valor.ToUniversalTime();
            return DateTime.SpecifyKind(valor, DateTimeKind.Utc);
        }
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
