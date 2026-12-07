using System.Collections.Generic;
using System.ServiceModel;
using WS_EuBank_SOAPDOTNET_GR08.Mashup;

namespace WS_EuBank_SOAPDOTNET_GR08
{
    /// <summary>
    /// Servicio SOAP del MASHUP: pagos con QR dinámico, establecimientos y agencias.
    /// Los errores de negocio se devuelven como FaultException&lt;MashupFault&gt;.
    /// </summary>
    [ServiceContract]
    public interface IMashupService
    {
        // ---------------------------------------------------------- Perfil
        [OperationContract, FaultContract(typeof(MashupFault))]
        PerfilData ObtenerPerfil(string usuario);

        [OperationContract, FaultContract(typeof(MashupFault))]
        List<CuentaClienteData> CuentasCliente(string usuario);

        // ---------------------------------------------------------- Establecimientos (Administrador)
        [OperationContract, FaultContract(typeof(MashupFault))]
        List<EstablecimientoData> ListarEstablecimientos(string usuario, bool soloActivos);

        [OperationContract, FaultContract(typeof(MashupFault))]
        EstablecimientoData RegistrarEstablecimiento(string usuario, EstablecimientoData datos);

        [OperationContract, FaultContract(typeof(MashupFault))]
        EstablecimientoData CambiarEstadoEstablecimiento(string usuario, long idEstablecimiento, bool activo);

        // ---------------------------------------------------------- Solicitudes QR
        [OperationContract, FaultContract(typeof(MashupFault))]
        SolicitudData CrearSolicitud(string usuario, long idEstablecimiento, decimal importe, string descripcion);

        [OperationContract, FaultContract(typeof(MashupFault))]
        List<SolicitudData> ListarSolicitudes(string usuario);

        [OperationContract, FaultContract(typeof(MashupFault))]
        SolicitudData ResolverSolicitud(string usuario, string token);

        [OperationContract, FaultContract(typeof(MashupFault))]
        SolicitudData CancelarSolicitud(string usuario, string token);

        // ---------------------------------------------------------- Pagos QR (Cliente)
        /// <summary>El importe NO se recibe: se usa el registrado en la solicitud.</summary>
        [OperationContract, FaultContract(typeof(MashupFault))]
        PagoResultadoData PagarQR(string usuario, string token, string cuentaOrigen, string idempotencyKey);

        [OperationContract, FaultContract(typeof(MashupFault))]
        ComprobanteData ObtenerComprobante(string usuario, string referencia);

        [OperationContract, FaultContract(typeof(MashupFault))]
        List<ComprobanteData> HistorialPagos(string usuario, string cuenta);

        // ---------------------------------------------------------- Agencias
        [OperationContract, FaultContract(typeof(MashupFault))]
        List<AgenciaData> ListarAgencias();
    }
}
