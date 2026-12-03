package ec.edu.monster.ws;

import ec.edu.monster.mashup.dto.AgenciaDTO;
import ec.edu.monster.mashup.dto.CodigoQRDTO;
import ec.edu.monster.mashup.dto.EstablecimientoDTO;
import ec.edu.monster.mashup.dto.PagoDTO;
import ec.edu.monster.mashup.dto.PerfilDTO;
import ec.edu.monster.mashup.dto.ResultadoDTO;
import ec.edu.monster.mashup.service.MashupService;
import ec.edu.monster.modelo.CuentaDTO;
import jakarta.jws.WebMethod;
import jakarta.jws.WebParam;
import jakarta.jws.WebService;
import java.util.List;

/**
 * Servicio web SOAP del MASHUP EurekaBank (pagos QR y agencias), persistido con Hibernate/JPA.
 * WSDL: http://localhost:8080/WS_EurekaBank_SOAP/WSMashup?wsdl
 * El cliente web JSP lo combina con servicios externos (Frankfurter, OpenStreetMap, OSRM).
 *
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
@WebService(serviceName = "WSMashup", targetNamespace = WSEurekaBank.NAMESPACE)
public class WSMashup {

    private final MashupService service = new MashupService();

    @WebMethod(operationName = "perfil")
    public PerfilDTO perfil(@WebParam(name = "usuario") String usuario) {
        return service.perfil(usuario);
    }

    @WebMethod(operationName = "cuentasCliente")
    public List<CuentaDTO> cuentasCliente(@WebParam(name = "usuario") String usuario) {
        return service.cuentasCliente(usuario);
    }

    @WebMethod(operationName = "identificarComercio")
    public EstablecimientoDTO identificarComercio(@WebParam(name = "usuario") String usuario,
                                                 @WebParam(name = "token") String token) {
        return service.identificarComercio(usuario, token);
    }

    @WebMethod(operationName = "procesarPago")
    public ResultadoDTO procesarPago(@WebParam(name = "usuario") String usuario,
                                     @WebParam(name = "cuentaOrigen") String cuentaOrigen,
                                     @WebParam(name = "token") String token,
                                     @WebParam(name = "importe") String importe,
                                     @WebParam(name = "claveIdempotencia") String claveIdempotencia) {
        return service.procesarPago(usuario, cuentaOrigen, token, importe, claveIdempotencia);
    }

    @WebMethod(operationName = "comprobante")
    public PagoDTO comprobante(@WebParam(name = "usuario") String usuario,
                               @WebParam(name = "referencia") String referencia) {
        return service.comprobante(usuario, referencia);
    }

    @WebMethod(operationName = "historialPagos")
    public List<PagoDTO> historialPagos(@WebParam(name = "usuario") String usuario) {
        return service.historialPagos(usuario);
    }

    @WebMethod(operationName = "listarEstablecimientos")
    public List<EstablecimientoDTO> listarEstablecimientos(@WebParam(name = "usuario") String usuario) {
        return service.listarEstablecimientos(usuario);
    }

    @WebMethod(operationName = "registrarEstablecimiento")
    public ResultadoDTO registrarEstablecimiento(@WebParam(name = "usuario") String usuario,
                                                 @WebParam(name = "nombre") String nombre,
                                                 @WebParam(name = "ruc") String ruc,
                                                 @WebParam(name = "direccion") String direccion,
                                                 @WebParam(name = "telefono") String telefono,
                                                 @WebParam(name = "correo") String correo,
                                                 @WebParam(name = "cuentaReceptora") String cuentaReceptora) {
        return service.registrarEstablecimiento(usuario, nombre, ruc, direccion, telefono, correo, cuentaReceptora);
    }

    @WebMethod(operationName = "generarCodigoQR")
    public ResultadoDTO generarCodigoQR(@WebParam(name = "usuario") String usuario,
                                        @WebParam(name = "idEstablecimiento") Long idEstablecimiento) {
        return service.generarCodigoQR(usuario, idEstablecimiento);
    }

    @WebMethod(operationName = "listarCodigosQR")
    public List<CodigoQRDTO> listarCodigosQR(@WebParam(name = "usuario") String usuario) {
        return service.listarCodigosQR(usuario);
    }

    @WebMethod(operationName = "contenidoCodigoQR")
    public String contenidoCodigoQR(@WebParam(name = "usuario") String usuario,
                                    @WebParam(name = "idQR") Long idQR) {
        return service.contenidoCodigoQR(usuario, idQR);
    }

    @WebMethod(operationName = "listarPagos")
    public List<PagoDTO> listarPagos(@WebParam(name = "usuario") String usuario) {
        return service.listarPagos(usuario);
    }

    @WebMethod(operationName = "anularPago")
    public ResultadoDTO anularPago(@WebParam(name = "usuario") String usuario,
                                   @WebParam(name = "referencia") String referencia) {
        return service.anularPago(usuario, referencia);
    }

    @WebMethod(operationName = "listarAgencias")
    public List<AgenciaDTO> listarAgencias() {
        return service.listarAgencias();
    }
}
