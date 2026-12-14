using System;
using CLICON_EuBank_SOAPDOTNET_GR08.Services;

namespace CLICON_EuBank_SOAPDOTNET_GR08.Views
{
    /// <summary>
    /// Opcion "Cambiar servidor" del cliente de consola (Grupo 08 - NRC 36883): muestra el servidor actual,
    /// pide la IP del equipo servidor, la valida, prueba la conexion y la guarda para la proxima vez.
    /// </summary>
    public static class ServidorView
    {
        /// <summary>Menu previo al login. Devuelve false si el usuario elige salir.</summary>
        public static bool MenuInicio()
        {
            while (true)
            {
                Console.WriteLine();
                Console.WriteLine("  1. Iniciar sesión");
                Console.WriteLine("  2. Cambiar servidor (actual: " + ServidorUsuario.ServidorActual() + ")");
                Console.WriteLine("  3. Salir");
                string op = Leer("Seleccione una opción: ");
                if (op == null || op == "3") return false;
                if (op == "1") return true;
                if (op == "2") Ejecutar();
                else Color(ConsoleColor.Red, "Opción no válida. Elija 1, 2 o 3.");
            }
        }

        public static void Ejecutar()
        {
            while (true)
            {
                Console.WriteLine();
                Color(ConsoleColor.Cyan, "╔══════════════════════════════════════════╗");
                Color(ConsoleColor.Cyan, "║             Cambiar servidor             ║");
                Color(ConsoleColor.Cyan, "╚══════════════════════════════════════════╝");
                Console.WriteLine("  Servidor actual: " + ServidorUsuario.ServidorActual());
                Console.WriteLine("  Origen         : " + ServidorUsuario.DescribirOrigen());
                AvisarVariable();
                Console.WriteLine();
                Console.WriteLine("  1. Escribir la IP del equipo servidor");
                Console.WriteLine("  2. Probar la conexión con el servidor actual");
                Console.WriteLine("  3. Borrar la IP guardada (volver a la configuración del proyecto)");
                Console.WriteLine("  0. Volver");
                string op = Leer("Seleccione una opción: ");
                if (op == null || op == "0") return;
                switch (op)
                {
                    case "1":
                        Cambiar();
                        break;
                    case "2":
                        Console.WriteLine("Probando la conexión...");
                        Mostrar(ServidorUsuario.Probar(ServidorUsuario.ServidorActual()));
                        break;
                    case "3":
                        try
                        {
                            ServidorUsuario.BorrarGuardado();
                            Color(ConsoleColor.Green, "✓ Se borró la IP guardada. Servidor: " + ServidorUsuario.ServidorActual());
                        }
                        catch (ArgumentException ex)
                        {
                            Color(ConsoleColor.Red, "✗ " + ex.Message);
                        }
                        break;
                    default:
                        Color(ConsoleColor.Red, "Opción no válida. Elija 1, 2, 3 o 0.");
                        break;
                }
            }
        }

        private static void Cambiar()
        {
            Console.WriteLine();
            Console.WriteLine("  " + ServidorUsuario.Formato);
            Console.WriteLine("  En el equipo servidor, la IP aparece con el comando ipconfig (Dirección IPv4).");
            string entrada = Leer("Servidor (Enter = cancelar): ");
            if (string.IsNullOrEmpty(entrada))
            {
                Console.WriteLine("No se cambió el servidor.");
                return;
            }

            string url;
            try
            {
                url = ServidorUsuario.Completar(entrada);
            }
            catch (ArgumentException ex)
            {
                Color(ConsoleColor.Red, "✗ " + ex.Message);
                return;
            }

            Console.WriteLine("Probando la conexión con " + url + " ...");
            ResultadoPrueba prueba = ServidorUsuario.Probar(url);
            Mostrar(prueba);
            if (!prueba.Exitoso)
            {
                string s = Leer("¿Desea guardar la dirección de todas formas? (s/n): ");
                if (s == null || !s.Equals("s", StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("No se cambió el servidor.");
                    return;
                }
            }

            try
            {
                ServidorUsuario.Guardar(url);
                Color(ConsoleColor.Green, "✓ Servidor guardado para la próxima vez: " + url);
                AvisarVariable();
            }
            catch (ArgumentException ex)
            {
                Color(ConsoleColor.Red, "✗ " + ex.Message);
            }
        }

        private static void AvisarVariable()
        {
            string variable = ServidorUsuario.VariableEntorno();
            if (variable != null)
                Color(ConsoleColor.Yellow, "  [AVISO] La variable de entorno " + variable +
                    " está definida y tiene prioridad sobre la IP guardada.");
        }

        private static void Mostrar(ResultadoPrueba r)
        {
            Color(r.Exitoso ? ConsoleColor.Green : ConsoleColor.Red, (r.Exitoso ? "✓ " : "✗ ") + r.Mensaje);
        }

        private static void Color(ConsoleColor color, string texto)
        {
            Console.ForegroundColor = color;
            Console.WriteLine(texto);
            Console.ResetColor();
        }

        /// <summary>Devuelve null si ya no hay entrada (la consola se cerro).</summary>
        private static string Leer(string mensaje)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.Write(mensaje);
            Console.ResetColor();
            string s = Console.ReadLine();
            return s == null ? null : s.Trim();
        }
    }
}
