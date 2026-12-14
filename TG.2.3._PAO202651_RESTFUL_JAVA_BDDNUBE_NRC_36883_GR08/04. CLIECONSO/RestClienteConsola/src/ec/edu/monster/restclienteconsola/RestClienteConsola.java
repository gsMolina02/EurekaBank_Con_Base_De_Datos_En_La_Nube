package ec.edu.monster.restclienteconsola;

import ec.edu.monster.controlador.EurekaController;
import ec.edu.monster.vista.MovimientoView;
import ec.edu.monster.vista.RetiroView;
import ec.edu.monster.vista.TransferenciaView;
import ec.edu.monster.vista.DepositoView;
import ec.edu.monster.vista.ServidorVista;
import ec.edu.monster.ws.ServidorUsuario;
import java.util.Scanner;

/**
 * Cliente de Consola RESTful en Java bajo el patrón MVC para EurekaBank.
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña)
 */
public class RestClienteConsola {

    public static Scanner scanner = new Scanner(System.in);
    public static String usuarioActivo = "";
    public static String cuentaActiva = "";

    public static void main(String[] args) {
        MovimientoView consolaConsultas = new MovimientoView();
        RetiroView consolaRetiro = new RetiroView();
        TransferenciaView consolaTransferencia = new TransferenciaView();
        DepositoView consolaDeposito = new DepositoView();
        EurekaController loginCtrl = new EurekaController();

        boolean autenticado = false;

        System.out.println("====================================================");
        System.out.println("   EUREKABANK - CLIENTE DE CONSOLA RESTFUL (GR08)   ");
        System.out.println("====================================================");

        // Opcion "Cambiar servidor" antes de iniciar sesion (IP del equipo servidor en la red local)
        if (!menuInicio()) {
            System.out.println("Saliendo del sistema EurekaBank. ¡Hasta luego!");
            scanner.close();
            return;
        }

        // Proceso de login
        while (!autenticado) {
            System.out.print("Ingrese el usuario: ");
            String usuario = scanner.nextLine().trim();
            System.out.print("Ingrese la clave: ");
            String clave = scanner.nextLine().trim();

            if (loginCtrl.validarIngreso(usuario, clave)) {
                autenticado = true;
                usuarioActivo = usuario;
                String[] infoBD = loginCtrl.obtenerCuentaActivaDesdeBD(usuario);
                cuentaActiva = infoBD[0];
                System.out.println("¡Login exitoso! Bienvenido " + infoBD[1] + " (" + usuario + ") | Mi Cuenta Activa: " + cuentaActiva);
            } else {
                System.out.println("Credenciales incorrectas. Intente nuevamente.\n");
            }
        }

        boolean salir = false;

        // Menú principal para navegar entre las opciones
        while (!salir) {
            mostrarMenu();
            int opcion = scanner.nextInt();
            scanner.nextLine();

            switch (opcion) {
                case 1:
                    consolaConsultas.realizarConsulta();
                    break;
                case 2:
                    consolaDeposito.realizarDeposito();
                    break;
                case 3:
                    consolaRetiro.realizarRetiro();
                    break;
                case 4:
                    consolaTransferencia.realizarTransferencia();
                    break;
                case 5:
                    salir = true;
                    System.out.println("Saliendo del sistema EurekaBank. ¡Hasta luego!");
                    break;
                default:
                    System.out.println("Opción no válida. Por favor, seleccione una opción entre 1 y 5.");
                    break;
            }
        }

        scanner.close();
    }

    /** Menu previo al login: iniciar sesion o cambiar el servidor. Devuelve false para salir. */
    private static boolean menuInicio() {
        while (true) {
            System.out.println();
            System.out.println("1. Iniciar sesión");
            System.out.println("2. Cambiar servidor (actual: " + ServidorUsuario.servidorActual() + ")");
            System.out.println("3. Salir");
            System.out.print("Seleccione una opción: ");
            if (!scanner.hasNextLine()) {
                return false;
            }
            String op = scanner.nextLine().trim();
            if (op.equals("1")) {
                System.out.println();
                return true;
            } else if (op.equals("2")) {
                new ServidorVista(scanner).ejecutar();
            } else if (op.equals("3")) {
                return false;
            } else {
                System.out.println("Opción no válida. Elija 1, 2 o 3.");
            }
        }
    }

    private static void mostrarMenu() {
        System.out.println("\n----------------------------------------------------");
        System.out.println("             MENÚ PRINCIPAL EUREKABANK              ");
        System.out.println("----------------------------------------------------");
        System.out.println("1. Consultar Movimientos");
        System.out.println("2. Realizar Depósito");
        System.out.println("3. Realizar Retiro");
        System.out.println("4. Realizar Transferencia");
        System.out.println("5. Salir");
        System.out.print("Seleccione una opción: ");
    }
}
