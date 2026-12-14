package ec.edu.monster.controlador;

import ec.edu.monster.modelo.CuentaDTO;
import ec.edu.monster.modelo.Movimiento;
import ec.edu.monster.modelo.OperationResult;
import ec.edu.monster.ws.CoreBancario;
import java.util.List;

/**
 * Controlador MVC del cliente de consola: delega en el cliente SOAP WSEurekaBank.
 *
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
public class EurekaController {

    private CoreBancario core = new CoreBancario();

    public String getServidor() {
        return core.getEndpoint();
    }

    /** Vuelve a leer el servidor (después de usar "Cambiar servidor"). */
    public void reconectar() {
        core = new CoreBancario();
    }

    public boolean validarIngreso(String usuario, String clave) {
        return core.validarIngreso(usuario, clave);
    }

    public List<CuentaDTO> listarCuentas() {
        return core.getCuentas();
    }

    public CuentaDTO obtenerCuenta(String cuenta) {
        return core.getCuenta(cuenta);
    }

    public List<Movimiento> traerMovimientos(String cuenta) {
        return core.getMovimientos(cuenta);
    }

    public OperationResult ejecutarDeposito(String cuenta, double importe) {
        return core.ejecutarDeposito(cuenta, importe);
    }

    public OperationResult ejecutarRetiro(String cuenta, double importe) {
        return core.ejecutarRetiro(cuenta, importe);
    }

    public OperationResult ejecutarTransferencia(String origen, String destino, double importe) {
        return core.ejecutarTransferencia(origen, destino, importe);
    }

    /** Cuenta principal del usuario: la primera cuyo titular contiene el usuario; si no, la primera. */
    public CuentaDTO cuentaPrincipal(List<CuentaDTO> cuentas, String usuario) {
        if (cuentas == null || cuentas.isEmpty()) {
            return null;
        }
        String u = usuario == null ? "" : usuario.trim().toLowerCase();
        for (CuentaDTO c : cuentas) {
            if (!u.isEmpty() && c.getCliente() != null && c.getCliente().toLowerCase().contains(u)) {
                return c;
            }
        }
        return cuentas.get(0);
    }
}
