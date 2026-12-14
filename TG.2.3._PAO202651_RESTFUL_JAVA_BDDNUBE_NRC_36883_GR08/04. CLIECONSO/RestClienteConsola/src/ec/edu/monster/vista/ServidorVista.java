package ec.edu.monster.vista;

import ec.edu.monster.ws.ServidorUsuario;
import java.util.Scanner;

/**
 * Opción "Cambiar servidor" del cliente de consola: muestra el servidor actual, pide la IP del equipo
 * servidor, la valida, prueba la conexión y la guarda para la próxima vez (por usuario, fuera del repositorio).
 *
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
public class ServidorVista {

    private static final String SUBLINEA = "--------------------------------------------------------------------------------";
    private final Scanner scanner;

    public ServidorVista(Scanner scanner) {
        this.scanner = scanner;
    }

    public void ejecutar() {
        while (true) {
            System.out.println();
            System.out.println(SUBLINEA);
            System.out.println("  CAMBIAR SERVIDOR");
            System.out.println(SUBLINEA);
            System.out.println("  Servidor actual: " + ServidorUsuario.servidorActual());
            System.out.println("  Origen         : " + ServidorUsuario.describirOrigen());
            avisarVariable();
            System.out.println();
            System.out.println("  1. Escribir la IP del equipo servidor");
            System.out.println("  2. Probar la conexión con el servidor actual");
            System.out.println("  3. Borrar la IP guardada (volver a servidor_ip.txt o localhost)");
            System.out.println("  0. Volver");
            String op = leer("Seleccione una opción: ");
            if (op == null) {
                return;
            }
            switch (op) {
                case "1":
                    cambiar();
                    break;
                case "2":
                    mostrar(ServidorUsuario.probar(ServidorUsuario.servidorActual()));
                    break;
                case "3":
                    try {
                        ServidorUsuario.borrarGuardado();
                        System.out.println("[OK] Se borró la IP guardada. Servidor: " + ServidorUsuario.servidorActual());
                    } catch (IllegalArgumentException e) {
                        System.out.println("[ERROR] " + e.getMessage());
                    }
                    break;
                case "0":
                    return;
                default:
                    System.out.println("Opción no válida. Elija 1, 2, 3 o 0.");
            }
        }
    }

    private void cambiar() {
        System.out.println();
        System.out.println("  " + ServidorUsuario.FORMATO);
        System.out.println("  En el equipo servidor, la IP aparece con el comando ipconfig (Dirección IPv4).");
        String entrada = leer("Servidor (Enter = cancelar): ");
        if (entrada == null || entrada.isEmpty()) {
            System.out.println("No se cambió el servidor.");
            return;
        }
        String url;
        try {
            url = ServidorUsuario.completar(entrada);
        } catch (IllegalArgumentException e) {
            System.out.println("[ERROR] " + e.getMessage());
            return;
        }
        System.out.println("Probando la conexión con " + url + " ...");
        ServidorUsuario.Resultado r = ServidorUsuario.probar(url);
        mostrar(r);
        if (!r.isExitoso()) {
            String s = leer("¿Desea guardar la dirección de todas formas? (s/n): ");
            if (s == null || !s.equalsIgnoreCase("s")) {
                System.out.println("No se cambió el servidor.");
                return;
            }
        }
        try {
            ServidorUsuario.guardar(url);
            System.out.println("[OK] Servidor guardado para la próxima vez: " + url);
            avisarVariable();
        } catch (IllegalArgumentException e) {
            System.out.println("[ERROR] " + e.getMessage());
        }
    }

    private static void avisarVariable() {
        if (ServidorUsuario.variable() != null) {
            System.out.println("  [AVISO] La variable de entorno " + ServidorUsuario.VARIABLE
                    + " está definida y tiene prioridad sobre la IP guardada.");
        }
    }

    private static void mostrar(ServidorUsuario.Resultado r) {
        System.out.println((r.isExitoso() ? "[OK] " : "[ERROR] ") + r.getMensaje());
    }

    /** Devuelve null si ya no hay entrada (por ejemplo, la consola se cerró). */
    private String leer(String mensaje) {
        System.out.print(mensaje);
        return scanner.hasNextLine() ? scanner.nextLine().trim() : null;
    }
}
