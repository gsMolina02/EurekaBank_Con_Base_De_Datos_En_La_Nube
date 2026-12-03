using System.Globalization;
using CLICON_EuBank_RESTDOTNET_GR08.Models;

namespace CLICON_EuBank_RESTDOTNET_GR08.Views
{
    public class ConsoleView
    {
        private static readonly CultureInfo Us = CultureInfo.GetCultureInfo("en-US");

        private static void Color(ConsoleColor color, string texto, bool nuevaLinea = true)
        {
            Console.ForegroundColor = color;
            if (nuevaLinea) Console.WriteLine(texto); else Console.Write(texto);
            Console.ResetColor();
        }

        private static string Recortar(string? s, int max)
        {
            s ??= "";
            return s.Length <= max ? s : s.Substring(0, max - 1) + "…";
        }

        public void ShowWelcome(string servidor)
        {
            Console.WriteLine();
            Color(ConsoleColor.Cyan, "╔═══════════════════════════════════════════╗");
            Color(ConsoleColor.Cyan, "║  Cliente REST .NET - EuBank (Consola)     ║");
            Color(ConsoleColor.Cyan, "╚═══════════════════════════════════════════╝");
            Color(ConsoleColor.DarkGray, "Servidor: " + servidor);
        }

        public (string Usuario, string Clave) GetLoginCredentials()
        {
            Console.WriteLine();
            Color(ConsoleColor.Cyan, "╔══════════════════════════════════════════╗");
            Color(ConsoleColor.Cyan, "║         Sistema de Login - EuBank        ║");
            Color(ConsoleColor.Cyan, "╚══════════════════════════════════════════╝");

            Color(ConsoleColor.Green, "\nUsuario: ", false);
            string usuario = Console.ReadLine() ?? "";
            Color(ConsoleColor.Green, "Contraseña: ", false);
            string clave = LeerClaveOculta();
            return (usuario.Trim(), clave);
        }

        /// <summary>Lee la contrasena mostrando '*' (si la consola no lo permite, la lee normal).</summary>
        private static string LeerClaveOculta()
        {
            if (Console.IsInputRedirected) return Console.ReadLine() ?? "";
            var sb = new System.Text.StringBuilder();
            while (true)
            {
                var key = Console.ReadKey(intercept: true);
                if (key.Key == ConsoleKey.Enter) { Console.WriteLine(); break; }
                if (key.Key == ConsoleKey.Backspace)
                {
                    if (sb.Length > 0) { sb.Length--; Console.Write("\b \b"); }
                }
                else if (!char.IsControl(key.KeyChar))
                {
                    sb.Append(key.KeyChar);
                    Console.Write('*');
                }
            }
            return sb.ToString();
        }

        public void ShowLoginSuccess(string user) => Color(ConsoleColor.Green, "\n✓ Autenticación exitosa. Bienvenido, " + user + "!");
        public void ShowLoginError(string message) => Color(ConsoleColor.Red, "\n✗ " + message);
        public void ShowError(string message) => Color(ConsoleColor.Red, "\n✗ " + message);
        public void ShowMessage(string message) => Console.WriteLine(message);

        public bool AskRetry()
        {
            Color(ConsoleColor.Yellow, "¿Desea intentar de nuevo? (s/n): ", false);
            return (Console.ReadLine() ?? "").Trim().ToLowerInvariant() == "s";
        }

        public void ShowAuthenticating() => Color(ConsoleColor.Yellow, "\nAutenticando (REST)...", false);
        public void ShowAuthOk() => Color(ConsoleColor.Green, " ✓");
        public void ShowAuthFail() => Color(ConsoleColor.Red, " ✗");

        public int ShowDashboardMenu(string titular, string user, string cuenta)
        {
            Console.WriteLine();
            Color(ConsoleColor.Cyan, "╔══════════════════════════════════════════════════════════╗");
            Color(ConsoleColor.Cyan, "║               Dashboard - EuBank (REST .NET)             ║");
            Color(ConsoleColor.Cyan, "╠══════════════════════════════════════════════════════════╣");
            Color(ConsoleColor.Cyan, string.Format("║ 👤 Titular: {0,-43} ║", Recortar(titular + " (" + user + ")", 43)));
            Color(ConsoleColor.Cyan, string.Format("║ 💳 Tu Cuenta Principal: {0,-32} ║", cuenta));
            Color(ConsoleColor.Cyan, "╚══════════════════════════════════════════════════════════╝");
            Color(ConsoleColor.Yellow, "\n1. ⭐ Ver Mis Movimientos (Tu Cuenta: " + cuenta + ")");
            Console.WriteLine("2. Ver Cuentas de Clientes");
            Console.WriteLine("3. Ver Movimientos (por cuenta o todos)");
            Console.WriteLine("4. Registrar Depósito");
            Console.WriteLine("5. Registrar Retiro");
            Console.WriteLine("6. Registrar Transferencia");
            Console.WriteLine("7. Salir");
            Color(ConsoleColor.Green, "\nSeleccione una opción: ", false);
            return int.TryParse(Console.ReadLine(), out int opcion) ? opcion : 0;
        }

        public void DisplayMisMovimientos(string titular, string cuenta, List<Movement> movimientos)
        {
            Console.WriteLine();
            Color(ConsoleColor.Magenta, "╔════════════════════════════════════════════════════════════════════════════╗");
            Color(ConsoleColor.Magenta, "║                        ⭐ MIS MOVIMIENTOS BANCARIOS                        ║");
            Color(ConsoleColor.Magenta, string.Format("║ Titular: {0,-35} | Cuenta: {1,-20} ║", Recortar(titular, 35), cuenta));
            Color(ConsoleColor.Magenta, "╚════════════════════════════════════════════════════════════════════════════╝");

            if (movimientos.Count == 0)
            {
                Color(ConsoleColor.Yellow, "No se encontraron movimientos registrados para tu cuenta " + cuenta + ".");
                Console.WriteLine();
                return;
            }

            string header = string.Format("{0,-6} | {1,-10} | {2,-24} | {3,-40} | {4,12} | {5,12}",
                "NRO", "FECHA", "TIPO", "REFERENCIA", "IMPORTE", "SALDO");
            Color(ConsoleColor.Cyan, header);
            Color(ConsoleColor.Cyan, new string('-', header.Length));
            foreach (var m in movimientos)
            {
                Console.WriteLine(string.Format(Us, "{0,-6} | {1,-10} | {2,-24} | {3,-40} | {4,12:N2} | {5,12:N2}",
                    "#" + m.Numero, m.Fecha.ToString("dd/MM/yyyy"), Recortar(m.Tipo, 24),
                    Recortar(string.IsNullOrEmpty(m.Referencia) ? "-" : m.Referencia, 40), m.Importe, m.SaldoActual));
            }
            Color(ConsoleColor.Cyan, new string('-', header.Length));
            Color(ConsoleColor.Green, string.Format(Us, "💰 Saldo Actual de tu Cuenta ({0}): {1:N2}", cuenta, movimientos[0].SaldoActual));
            Console.WriteLine();
        }

        public void DisplayCuentas(List<Account> cuentas)
        {
            Console.WriteLine();
            if (cuentas.Count == 0)
            {
                Color(ConsoleColor.Red, "No se encontraron cuentas.");
                Console.WriteLine();
                return;
            }

            string header = string.Format("{0,-10} | {1,-30} | {2,-10} | {3,-10} | {4,6} | {5,12}",
                "CUENTA", "CLIENTE", "MONEDA", "ESTADO", "MOVS", "SALDO");
            Color(ConsoleColor.Yellow, header);
            Color(ConsoleColor.Yellow, new string('-', header.Length));
            foreach (var c in cuentas)
            {
                Console.WriteLine(string.Format(Us, "{0,-10} | {1,-30} | {2,-10} | {3,-10} | {4,6} | $ {5,10:N2}",
                    c.Codigo, Recortar(c.NombreCliente, 30), Recortar(c.Moneda, 10), c.Estado, c.ContMov, c.Saldo));
            }
            Color(ConsoleColor.Yellow, new string('-', header.Length));
            Console.WriteLine();
        }

        public string GetMovimientoFilter()
        {
            Color(ConsoleColor.Green, "Ingrese el número de cuenta (ej. 00100001) o presione Enter para ver todos: ", false);
            return (Console.ReadLine() ?? "").Trim();
        }

        public void DisplayMovimientos(List<Movement> movimientos)
        {
            Console.WriteLine();
            if (movimientos.Count == 0)
            {
                Color(ConsoleColor.Red, "No se encontraron movimientos.");
                Console.WriteLine();
                return;
            }

            string header = string.Format("{0,-10} | {1,-4} | {2,-10} | {3,-24} | {4,-40} | {5,12} | {6,12}",
                "CUENTA", "NRO", "FECHA", "TIPO", "REFERENCIA", "IMPORTE", "SALDO");
            Color(ConsoleColor.Yellow, header);
            Color(ConsoleColor.Yellow, new string('-', header.Length));
            foreach (var m in movimientos)
            {
                Console.WriteLine(string.Format(Us, "{0,-10} | {1,-4} | {2,-10} | {3,-24} | {4,-40} | {5,12:N2} | {6,12:N2}",
                    m.CodigoCuenta, m.Numero, m.Fecha.ToString("dd/MM/yyyy"), Recortar(m.Tipo, 24),
                    Recortar(string.IsNullOrEmpty(m.Referencia) ? "-" : m.Referencia, 40), m.Importe, m.SaldoActual));
            }
            Color(ConsoleColor.Yellow, new string('-', header.Length));
            Console.WriteLine();
        }

        public void MostrarListaCuentas(List<Account> cuentas)
        {
            if (cuentas.Count == 0) return;
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("\nCuentas registradas disponibles para seleccionar:");
            for (int i = 0; i < cuentas.Count; i++)
            {
                var c = cuentas[i];
                Console.WriteLine(string.Format(Us, "  [{0,2}] {1} | {2,-25} | {3,-7} | Saldo: $ {4,10:N2}",
                    i + 1, c.Codigo, Recortar(c.NombreCliente, 25), Recortar(c.Moneda, 7), c.Saldo));
            }
            Console.WriteLine(new string('-', 72));
            Console.ResetColor();
        }

        private static string ResolverCuenta(string? input, List<Account> cuentas, string fallback)
        {
            if (string.IsNullOrWhiteSpace(input)) return fallback;
            input = input.Trim();
            if (int.TryParse(input, out int idx) && idx >= 1 && idx <= cuentas.Count && input.Length <= 3)
            {
                return cuentas[idx - 1].Codigo;
            }
            return input;
        }

        private decimal? LeerImporte(string etiqueta)
        {
            Color(ConsoleColor.Green, etiqueta, false);
            string importeStr = (Console.ReadLine() ?? "").Trim().Replace(',', '.');
            if (!decimal.TryParse(importeStr, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal importe) || importe <= 0)
            {
                ShowError("Importe no válido.");
                return null;
            }
            return importe;
        }

        private MovementRequest? LeerOperacionSimple(string tipo, string titulo, string etiquetaImporte, List<Account> cuentas, string cuentaUsuario)
        {
            Console.WriteLine();
            Color(ConsoleColor.Cyan, "╔══════════════════════════════════════════╗");
            Color(ConsoleColor.Cyan, "║" + titulo.PadLeft((42 + titulo.Length) / 2).PadRight(42) + "║");
            Color(ConsoleColor.Cyan, "╚══════════════════════════════════════════╝");

            MostrarListaCuentas(cuentas);

            string prompt = !string.IsNullOrEmpty(cuentaUsuario)
                ? $"Número o Código de Cuenta [Enter = Tu cuenta {cuentaUsuario}]: "
                : "Número o Código de Cuenta: ";
            Color(ConsoleColor.Green, prompt, false);
            string cuenta = ResolverCuenta(Console.ReadLine(), cuentas, cuentaUsuario);
            if (string.IsNullOrEmpty(cuenta))
            {
                ShowError("La cuenta no puede estar vacía.");
                return null;
            }

            decimal? importe = LeerImporte(etiquetaImporte);
            if (importe == null) return null;

            return new MovementRequest { Tipo = tipo, CuentaOrigen = cuenta, Importe = importe.Value };
        }

        public MovementRequest? GetDepositoData(List<Account> cuentas, string cuentaUsuario)
            => LeerOperacionSimple("DEPOSITO", "Registrar Depósito", "Importe a Depositar: ", cuentas, cuentaUsuario);

        public MovementRequest? GetRetiroData(List<Account> cuentas, string cuentaUsuario)
            => LeerOperacionSimple("RETIRO", "Registrar Retiro", "Importe a Retirar: ", cuentas, cuentaUsuario);

        public MovementRequest? GetTransferenciaData(List<Account> cuentas, string cuentaUsuario)
        {
            Console.WriteLine();
            Color(ConsoleColor.Cyan, "╔══════════════════════════════════════════╗");
            Color(ConsoleColor.Cyan, "║         Registrar Transferencia          ║");
            Color(ConsoleColor.Cyan, "╚══════════════════════════════════════════╝");

            MostrarListaCuentas(cuentas);

            string origen = !string.IsNullOrEmpty(cuentaUsuario) ? cuentaUsuario : (cuentas.Count > 0 ? cuentas[0].Codigo : "");
            Color(ConsoleColor.Cyan, $"Cuenta Origen (Mi Cuenta Activa - Fija): {origen}");
            if (string.IsNullOrEmpty(origen))
            {
                ShowError("No se pudo determinar tu cuenta de origen.");
                return null;
            }

            Color(ConsoleColor.Green, $"Seleccione Cuenta Destino (Beneficiario) [1-{cuentas.Count} o Código]: ", false);
            string destino = ResolverCuenta(Console.ReadLine(), cuentas, "");
            if (string.IsNullOrEmpty(destino))
            {
                ShowError("La cuenta destino no puede estar vacía.");
                return null;
            }
            if (origen.Equals(destino, StringComparison.OrdinalIgnoreCase))
            {
                ShowError("Las cuentas de origen y destino no pueden ser la misma.");
                return null;
            }

            decimal? importe = LeerImporte("Importe a Transferir: ");
            if (importe == null) return null;

            return new MovementRequest { Tipo = "TRANSFERENCIA", CuentaOrigen = origen, CuentaDestino = destino, Importe = importe.Value };
        }

        public void ShowOperationResult(OperationResult r)
        {
            if (!r.Success)
            {
                ShowError(string.IsNullOrWhiteSpace(r.Message) ? "Error desconocido al procesar el movimiento." : r.Message);
                return;
            }
            Console.WriteLine();
            Color(ConsoleColor.Green, "✓ ¡Operación exitosa! " + r.Message);
            Console.WriteLine(string.Format(Us, "  Operación     : {0}", r.TipoOperacion));
            Console.WriteLine(string.Format(Us, "  Cuenta        : {0}{1}", r.Cuenta,
                string.IsNullOrEmpty(r.CuentaDestino) ? "" : " -> " + r.CuentaDestino));
            Console.WriteLine(string.Format(Us, "  Titular       : {0}", r.Titular));
            Console.WriteLine(string.Format(Us, "  Importe       : $ {0:N2}", r.Importe));
            Console.WriteLine(string.Format(Us, "  Nro. Mov.     : {0}", r.Nromov));
            Console.WriteLine(string.Format(Us, "  Nuevo Saldo   : $ {0:N2}", r.NuevoSaldo));
        }
    }
}
