using System;
using System.Runtime.Serialization;

namespace WS_EuBank_SOAPDOTNET_GR08.Mashup
{
    // =========================================================================
    // DataContracts SOAP del servicio MashupService (pagos QR, establecimientos
    // y agencias). Las fechas *Utc viajan en UTC.
    // =========================================================================

    /// <summary>
    /// Error de negocio del MASHUP enviado como SOAP Fault tipado.
    /// Codigo: 400 regla de negocio, 403 acceso denegado, 404 no encontrado, 500 error interno.
    /// </summary>
    [DataContract]
    public class MashupFault
    {
        [DataMember] public int Codigo { get; set; }
        [DataMember] public string Mensaje { get; set; }
    }

    [DataContract]
    public class PerfilData
    {
        [DataMember] public string Usuario { get; set; }
        [DataMember] public bool EsAdministrador { get; set; }
        [DataMember] public bool EsCliente { get; set; }
        [DataMember] public string IdCliente { get; set; }
        [DataMember] public string NombreCliente { get; set; }
    }

    [DataContract]
    public class CuentaClienteData
    {
        [DataMember] public string Cuenta { get; set; }
        [DataMember] public decimal Saldo { get; set; }
        [DataMember] public string Moneda { get; set; }
        [DataMember] public string Estado { get; set; }
    }

    [DataContract]
    public class EstablecimientoData
    {
        [DataMember] public long IdEstablecimiento { get; set; }
        [DataMember] public string NombreComercial { get; set; }
        [DataMember] public string IdentificacionTributaria { get; set; }
        [DataMember] public string Direccion { get; set; }
        [DataMember] public string Telefono { get; set; }
        [DataMember] public string Correo { get; set; }
        [DataMember] public string IdCuentaReceptora { get; set; }
        [DataMember] public bool Activo { get; set; }
    }

    [DataContract]
    public class SolicitudData
    {
        [DataMember] public string Token { get; set; }
        [DataMember] public long IdEstablecimiento { get; set; }
        [DataMember] public string NombreComercial { get; set; }
        [DataMember] public decimal Importe { get; set; }
        [DataMember] public string Moneda { get; set; }
        [DataMember] public string Descripcion { get; set; }
        [DataMember] public DateTime FechaCreacionUtc { get; set; }
        [DataMember] public DateTime FechaExpiracionUtc { get; set; }
        [DataMember] public bool Pagada { get; set; }
        [DataMember] public string Estado { get; set; }
        [DataMember] public string ReferenciaPago { get; set; }
    }

    [DataContract]
    public class PagoResultadoData
    {
        [DataMember] public Guid Referencia { get; set; }
        [DataMember] public string Mensaje { get; set; }
    }

    [DataContract]
    public class ComprobanteData
    {
        [DataMember] public Guid Referencia { get; set; }
        [DataMember] public string Estado { get; set; }
        [DataMember] public decimal Importe { get; set; }
        [DataMember] public string Moneda { get; set; }
        [DataMember] public DateTime FechaPagoUtc { get; set; }
        [DataMember] public string CuentaOrigen { get; set; }
        [DataMember] public string CuentaDestino { get; set; }
        [DataMember] public string Cliente { get; set; }
        [DataMember] public string NombreComercial { get; set; }
        [DataMember] public string IdentificacionTributaria { get; set; }
        [DataMember] public string Descripcion { get; set; }
    }

    [DataContract]
    public class AgenciaData
    {
        [DataMember] public long IdAgencia { get; set; }
        [DataMember] public string Codigo { get; set; }
        [DataMember] public string Nombre { get; set; }
        [DataMember] public string Direccion { get; set; }
        [DataMember] public string Ciudad { get; set; }
        [DataMember] public string Telefono { get; set; }
        [DataMember] public string Horario { get; set; }
        [DataMember] public decimal Latitud { get; set; }
        [DataMember] public decimal Longitud { get; set; }
    }
}
