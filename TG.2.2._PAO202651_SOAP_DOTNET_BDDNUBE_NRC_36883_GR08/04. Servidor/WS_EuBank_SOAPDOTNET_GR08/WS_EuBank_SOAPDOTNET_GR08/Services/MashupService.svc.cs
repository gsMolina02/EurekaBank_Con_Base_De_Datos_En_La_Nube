using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.ServiceModel;
using WS_EuBank_SOAPDOTNET_GR08.Mashup;

namespace WS_EuBank_SOAPDOTNET_GR08
{
    /// <summary>
    /// Servicio SOAP del MASHUP (taller MASHUP EurekaBank DOTNET_SQL): pagos con QR dinámico,
    /// establecimientos y agencias. Cada operación usa su propio MashupContext (EF6).
    /// Las reglas de negocio responden con FaultException&lt;MashupFault&gt; (400/403/404) y los errores
    /// internos con un mensaje genérico (500), sin exponer detalles de la base de datos.
    /// </summary>
    public class MashupService : IMashupService
    {
        public PerfilData ObtenerPerfil(string usuario)
        {
            return Ejecutar(db => new PerfilService(db).ComoData(usuario));
        }

        public List<CuentaClienteData> CuentasCliente(string usuario)
        {
            return Ejecutar(db => new PerfilService(db).CuentasCliente(usuario));
        }

        public List<EstablecimientoData> ListarEstablecimientos(string usuario, bool soloActivos)
        {
            return Ejecutar(db => new EstablecimientoService(db, new PerfilService(db)).Listar(usuario, soloActivos));
        }

        public EstablecimientoData RegistrarEstablecimiento(string usuario, EstablecimientoData datos)
        {
            return Ejecutar(db => new EstablecimientoService(db, new PerfilService(db)).Registrar(usuario, datos));
        }

        public EstablecimientoData CambiarEstadoEstablecimiento(string usuario, long idEstablecimiento, bool activo)
        {
            return Ejecutar(db => new EstablecimientoService(db, new PerfilService(db)).CambiarEstado(usuario, idEstablecimiento, activo));
        }

        public SolicitudData CrearSolicitud(string usuario, long idEstablecimiento, decimal importe, string descripcion)
        {
            return Ejecutar(db => new SolicitudQRService(db, new PerfilService(db)).Crear(usuario, idEstablecimiento, importe, descripcion));
        }

        public List<SolicitudData> ListarSolicitudes(string usuario)
        {
            return Ejecutar(db => new SolicitudQRService(db, new PerfilService(db)).Listar(usuario));
        }

        public SolicitudData ResolverSolicitud(string usuario, string token)
        {
            return Ejecutar(db => new SolicitudQRService(db, new PerfilService(db)).Resolver(usuario, token));
        }

        public SolicitudData CancelarSolicitud(string usuario, string token)
        {
            return Ejecutar(db => new SolicitudQRService(db, new PerfilService(db)).Cancelar(usuario, token));
        }

        public PagoResultadoData PagarQR(string usuario, string token, string cuentaOrigen, string idempotencyKey)
        {
            return Ejecutar(db =>
            {
                Guid referencia = new PagoQRService(db, new PerfilService(db)).Pagar(usuario, token, cuentaOrigen, idempotencyKey);
                return new PagoResultadoData { Referencia = referencia, Mensaje = "Pago QR confirmado." };
            });
        }

        public ComprobanteData ObtenerComprobante(string usuario, string referencia)
        {
            return Ejecutar(db => new PagoQRService(db, new PerfilService(db)).Comprobante(usuario, referencia));
        }

        public List<ComprobanteData> HistorialPagos(string usuario, string cuenta)
        {
            return Ejecutar(db => new PagoQRService(db, new PerfilService(db)).Historial(usuario, cuenta));
        }

        public List<AgenciaData> ListarAgencias()
        {
            return Ejecutar(db => new AgenciaService(db).ListarActivas());
        }

        private static T Ejecutar<T>(Func<MashupContext, T> operacion)
        {
            try
            {
                using (var db = new MashupContext())
                {
                    return operacion(db);
                }
            }
            catch (ReglaNegocioException ex) { throw Fault(400, ex.Message); }
            catch (AccesoDenegadoException ex) { throw Fault(403, ex.Message); }
            catch (NoEncontradoException ex) { throw Fault(404, ex.Message); }
            catch (Exception ex)
            {
                Trace.TraceError("MashupService: " + ex);
                throw Fault(500, "No fue posible completar la operación. Intente nuevamente.");
            }
        }

        private static FaultException<MashupFault> Fault(int codigo, string mensaje)
        {
            return new FaultException<MashupFault>(
                new MashupFault { Codigo = codigo, Mensaje = mensaje },
                new FaultReason(mensaje));
        }
    }
}
