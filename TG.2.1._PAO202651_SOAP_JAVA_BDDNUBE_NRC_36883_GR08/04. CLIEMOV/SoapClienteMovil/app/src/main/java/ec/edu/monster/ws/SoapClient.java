package ec.edu.monster.ws;

import java.util.List;
import ec.edu.monster.modelo.CuentaItem;
import ec.edu.monster.modelo.Movimiento;

/**
 * Fachada usada por las Activities: delega en el cliente ksoap2 del servicio SOAP WSEurekaBank.
 */
public class SoapClient {

    public static boolean validarIngreso(String usuario, String clave) {
        return SoapApiClient.validarIngreso(usuario, clave);
    }

    public static List<CuentaItem> listarCuentas() {
        return SoapApiClient.listarCuentas();
    }

    public static List<Movimiento> traerMovimientos(String cuenta) {
        return SoapApiClient.traerMovimientos(cuenta);
    }

    public static boolean regDeposito(String cuenta, double importe) {
        return SoapApiClient.registrarDeposito(cuenta, importe);
    }

    public static boolean regRetiro(String cuenta, double importe) {
        return SoapApiClient.registrarRetiro(cuenta, importe);
    }

    public static boolean regTransferencia(String cuentaOrigen, String cuentaDestino, double importe) {
        return SoapApiClient.registrarTransferencia(cuentaOrigen, cuentaDestino, importe);
    }

    /** Mensaje del servidor de la última operación; si no hay, el texto por defecto. */
    public static String mensaje(String porDefecto) {
        String m = SoapApiClient.getUltimoMensaje();
        return m == null || m.isEmpty() ? porDefecto : m;
    }
}
