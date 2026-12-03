package ec.edu.monster.ws;

import ec.edu.monster.modelo.CuentaDTO;
import ec.edu.monster.modelo.Movimiento;
import ec.edu.monster.modelo.OperationResult;
import ec.edu.monster.servicio.EurekaService;
import jakarta.jws.WebMethod;
import jakarta.jws.WebParam;
import jakarta.jws.WebService;
import java.util.List;

/**
 * Servicio web SOAP (JAX-WS / Metro en Payara Server 7) del Core Bancario EurekaBank.
 * WSDL: http://localhost:8080/WS_EurekaBank_SOAP/WSEurekaBank?wsdl
 *
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
@WebService(serviceName = "WSEurekaBank", targetNamespace = WSEurekaBank.NAMESPACE)
public class WSEurekaBank {

    public static final String NAMESPACE = "http://ws.monster.edu.ec/";

    private final EurekaService service = new EurekaService();

    @WebMethod(operationName = "validarIngreso")
    public boolean validarIngreso(@WebParam(name = "usuario") String usuario,
                                  @WebParam(name = "clave") String clave) {
        return service.validarIngreso(usuario, clave);
    }

    @WebMethod(operationName = "listarCuentas")
    public List<CuentaDTO> listarCuentas() {
        return service.listarCuentas();
    }

    @WebMethod(operationName = "obtenerCuenta")
    public CuentaDTO obtenerCuenta(@WebParam(name = "cuenta") String cuenta) {
        return service.obtenerCuenta(cuenta);
    }

    @WebMethod(operationName = "leerMovimientos")
    public List<Movimiento> leerMovimientos(@WebParam(name = "cuenta") String cuenta) {
        return service.leerMovimientos(cuenta);
    }

    @WebMethod(operationName = "registrarDeposito")
    public OperationResult registrarDeposito(@WebParam(name = "cuenta") String cuenta,
                                             @WebParam(name = "importe") double importe,
                                             @WebParam(name = "codEmp") String codEmp) {
        return service.registrarDeposito(cuenta, importe, codEmp);
    }

    @WebMethod(operationName = "registrarRetiro")
    public OperationResult registrarRetiro(@WebParam(name = "cuenta") String cuenta,
                                           @WebParam(name = "importe") double importe,
                                           @WebParam(name = "codEmp") String codEmp) {
        return service.registrarRetiro(cuenta, importe, codEmp);
    }

    @WebMethod(operationName = "registrarTransferencia")
    public OperationResult registrarTransferencia(@WebParam(name = "cuentaOrigen") String cuentaOrigen,
                                                  @WebParam(name = "cuentaDestino") String cuentaDestino,
                                                  @WebParam(name = "importe") double importe,
                                                  @WebParam(name = "codEmp") String codEmp) {
        return service.registrarTransferencia(cuentaOrigen, cuentaDestino, importe, codEmp);
    }
}
