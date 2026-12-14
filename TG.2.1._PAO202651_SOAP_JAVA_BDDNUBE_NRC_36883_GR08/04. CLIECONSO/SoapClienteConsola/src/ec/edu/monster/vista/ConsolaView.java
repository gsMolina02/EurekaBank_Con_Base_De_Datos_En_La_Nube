package ec.edu.monster.vista;

import ec.edu.monster.controlador.EurekaController;
import ec.edu.monster.modelo.CuentaDTO;
import ec.edu.monster.modelo.Movimiento;
import ec.edu.monster.modelo.OperationResult;
import java.io.Console;
import java.text.SimpleDateFormat;
import java.util.List;
import java.util.Locale;
import java.util.Scanner;

/**
 * Vista de consola del cliente SOAP EurekaBank: login, menú y operaciones.
 *
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
public class ConsolaView {

    private static final String LINEA = "================================================================================";
    private static final String SUBLINEA = "--------------------------------------------------------------------------------";
    private final Scanner scanner = new Scanner(System.in, "UTF-8");
    private final EurekaController controller = new EurekaController();
    private final SimpleDateFormat formatoFecha = new SimpleDateFormat("dd/MM/yyyy HH:mm");

    private String usuario = "";
    private String cuentaActiva = "";
    private String titularActivo = "";

    public void iniciar() {
        encabezado();
        if (!menuInicio()) {
            System.out.println("\nSaliendo de EurekaBank SOAP. ¡Hasta luego!");
            return;
        }
        if (!login()) {
            System.out.println("\nSe agotaron los intentos de inicio de sesión. Hasta luego.");
            return;
        }
        boolean salir = false;
        while (!salir) {
            menu();
            String op = leer("Seleccione una opción: ");
            System.out.println();
            try {
                switch (op) {
                    case "1": listarCuentas(); break;
                    case "2": verMovimientos(cuentaActiva); break;
                    case "3": verMovimientos(leer("Número de cuenta a consultar: ")); break;
                    case "4": deposito(); break;
                    case "5": retiro(); break;
                    case "6": transferencia(); break;
                    case "7": salir = true; System.out.println("Saliendo de EurekaBank SOAP. ¡Hasta luego!"); break;
                    default: System.out.println("Opción no válida. Elija un número del 1 al 7.");
                }
            } catch (RuntimeException e) {
                System.out.println("[ERROR] " + e.getMessage());
            }
        }
    }

    private void encabezado() {
        System.out.println(LINEA);
        System.out.println("   EUREKABANK - CLIENTE DE CONSOLA SOAP JAVA (JAX-WS) - GRUPO 08");
        System.out.println("   Servidor: " + controller.getServidor());
        System.out.println(LINEA);
    }

    /** Menú previo al login: permite cambiar el servidor antes de iniciar sesión. */
    private boolean menuInicio() {
        while (true) {
            System.out.println();
            System.out.println("  1. Iniciar sesión");
            System.out.println("  2. Cambiar servidor (actual: " + controller.getServidor() + ")");
            System.out.println("  3. Salir");
            System.out.print("Seleccione una opción: ");
            if (!scanner.hasNextLine()) {
                return false;
            }
            String op = scanner.nextLine().trim();
            switch (op) {
                case "1": System.out.println(); return true;
                case "2":
                    new ServidorVista(scanner).ejecutar();
                    controller.reconectar();
                    System.out.println("\nServidor: " + controller.getServidor());
                    break;
                case "3": return false;
                default: System.out.println("Opción no válida. Elija 1, 2 o 3.");
            }
        }
    }

    private boolean login() {
        for (int intento = 1; intento <= 3; intento++) {
            String u = leer("Usuario: ");
            String c = leerClave("Clave: ");
            try {
                if (controller.validarIngreso(u, c)) {
                    usuario = u;
                    List<CuentaDTO> cuentas = controller.listarCuentas();
                    CuentaDTO principal = controller.cuentaPrincipal(cuentas, u);
                    if (principal != null) {
                        cuentaActiva = principal.getCuenta();
                        titularActivo = principal.getCliente();
                    }
                    System.out.println("\n¡Inicio de sesión correcto! Bienvenido " + titularActivo + " (" + usuario + ")");
                    System.out.println("Cuenta principal: " + cuentaActiva);
                    return true;
                }
                System.out.println("Credenciales inválidas (intento " + intento + " de 3).\n");
            } catch (RuntimeException e) {
                System.out.println("[ERROR] " + e.getMessage() + "\n");
            }
        }
        return false;
    }

    private void menu() {
        System.out.println("\n" + SUBLINEA);
        System.out.println("  MENÚ PRINCIPAL - " + usuario + " | Cuenta: " + cuentaActiva);
        System.out.println(SUBLINEA);
        System.out.println("  1. Listar cuentas");
        System.out.println("  2. Mis movimientos");
        System.out.println("  3. Movimientos de otra cuenta");
        System.out.println("  4. Depósito");
        System.out.println("  5. Retiro");
        System.out.println("  6. Transferencia");
        System.out.println("  7. Salir");
    }

    private void listarCuentas() {
        List<CuentaDTO> cuentas = controller.listarCuentas();
        System.out.printf("%-10s %-32s %-10s %14s %-9s %6s%n", "CUENTA", "TITULAR", "MONEDA", "SALDO", "ESTADO", "MOVS");
        System.out.println(SUBLINEA);
        for (CuentaDTO c : cuentas) {
            System.out.printf(Locale.US, "%-10s %-32s %-10s %14s %-9s %6d%n", c.getCuenta(), corto(c.getCliente(), 32),
                    corto(c.getMoneda(), 10), dinero(c.getSaldo()), c.getEstado(), c.getContMov());
        }
        System.out.println(SUBLINEA);
        System.out.println("Total de cuentas: " + cuentas.size());
    }

    private void verMovimientos(String cuenta) {
        cuenta = cuenta == null ? "" : cuenta.trim();
        CuentaDTO info = controller.obtenerCuenta(cuenta);
        if (info == null) {
            System.out.println("La cuenta " + cuenta + " no existe.");
            return;
        }
        List<Movimiento> movimientos = controller.traerMovimientos(cuenta);
        System.out.println("Cuenta " + info.getCuenta() + " - " + info.getCliente() + " | Saldo actual: " + dinero(info.getSaldo()));
        if (movimientos.isEmpty()) {
            System.out.println("La cuenta no tiene movimientos.");
            return;
        }
        // Saldo después de cada movimiento, reconstruido hacia atrás desde el saldo actual
        double[] saldos = new double[movimientos.size()];
        double saldo = info.getSaldo();
        for (int i = movimientos.size() - 1; i >= 0; i--) {
            saldos[i] = saldo;
            saldo -= firmado(movimientos.get(i));
        }
        System.out.printf("%-5s %-17s %-24s %12s %12s  %s%n", "N°", "FECHA", "TIPO", "IMPORTE", "SALDO", "REFERENCIA");
        System.out.println(SUBLINEA);
        for (int i = movimientos.size() - 1; i >= 0; i--) {
            Movimiento m = movimientos.get(i);
            String tipo = m.getTipo() == null ? "" : m.getTipo();
            String ref = "";
            int sep = tipo.indexOf(" | ");
            if (sep >= 0) {
                ref = tipo.substring(sep + 3);
                tipo = tipo.substring(0, sep);
            }
            String fecha = m.getFecha() == null ? "" : formatoFecha.format(m.getFecha());
            double imp = firmado(m);
            System.out.printf(Locale.US, "%-5d %-17s %-24s %12s %12s  %s%n", m.getNromov(), fecha, corto(tipo, 24),
                    (imp >= 0 ? "+" : "-") + dinero(Math.abs(imp)), dinero(saldos[i]), ref);
        }
        System.out.println(SUBLINEA);
        System.out.println("Total de movimientos: " + movimientos.size());
    }

    private void deposito() {
        String cuenta = cuentaOPrincipal("Cuenta a depositar");
        double importe = leerImporte("Importe a depositar: ");
        mostrarResultado(controller.ejecutarDeposito(cuenta, importe));
    }

    private void retiro() {
        String cuenta = cuentaOPrincipal("Cuenta a retirar");
        double importe = leerImporte("Importe a retirar: ");
        mostrarResultado(controller.ejecutarRetiro(cuenta, importe));
    }

    private void transferencia() {
        String origen = cuentaOPrincipal("Cuenta de origen");
        String destino = leer("Cuenta de destino: ");
        double importe = leerImporte("Importe a transferir: ");
        mostrarResultado(controller.ejecutarTransferencia(origen, destino, importe));
    }

    private void mostrarResultado(OperationResult r) {
        System.out.println();
        if (r.isSuccess()) {
            System.out.println("[OK] " + r.getMessage());
            System.out.println("     Operación   : " + r.getTipoOperacion());
            System.out.println("     Cuenta      : " + r.getCuenta() + (r.getTitular() == null || r.getTitular().isEmpty() ? "" : " - " + r.getTitular()));
            if (r.getCuentaDestino() != null && !r.getCuentaDestino().isEmpty()) {
                System.out.println("     Destino     : " + r.getCuentaDestino());
            }
            System.out.println("     Importe     : " + dinero(r.getImporte()));
            System.out.println("     N° movimiento: " + r.getNromov());
            System.out.println("     Nuevo saldo : " + dinero(r.getNuevoSaldo()));
        } else {
            System.out.println("[RECHAZADA] " + r.getMessage());
        }
    }

    // ------------------------------------------------------------------ Entrada y formato

    private String cuentaOPrincipal(String etiqueta) {
        String c = leer(etiqueta + " [Enter = " + cuentaActiva + "]: ");
        return c.isEmpty() ? cuentaActiva : c;
    }

    private double leerImporte(String mensaje) {
        while (true) {
            String s = leer(mensaje).replace(',', '.');
            try {
                double d = Double.parseDouble(s);
                if (d > 0) {
                    return d;
                }
            } catch (NumberFormatException ignored) {
            }
            System.out.println("Ingrese un importe numérico mayor que cero (ej. 25.50).");
        }
    }

    private String leer(String mensaje) {
        System.out.print(mensaje);
        return scanner.hasNextLine() ? scanner.nextLine().trim() : "7";
    }

    private String leerClave(String mensaje) {
        Console consola = System.console();
        if (consola != null) {
            char[] c = consola.readPassword(mensaje);
            return c == null ? "" : new String(c).trim();
        }
        return leer(mensaje);
    }

    private static double firmado(Movimiento m) {
        return "INGRESO".equalsIgnoreCase(m.getAccion()) ? m.getImporte() : -m.getImporte();
    }

    private static String dinero(double d) {
        return String.format(Locale.US, "$%,.2f", d);
    }

    private static String corto(String s, int max) {
        if (s == null) {
            return "";
        }
        return s.length() <= max ? s : s.substring(0, max - 1) + "…";
    }
}
