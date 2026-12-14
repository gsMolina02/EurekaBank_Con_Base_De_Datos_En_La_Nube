using CLICON_EuBank_RESTDOTNET_GR08.Models;
using CLICON_EuBank_RESTDOTNET_GR08.Services;
using CLICON_EuBank_RESTDOTNET_GR08.Views;

// ============================================================================
//  CLICON_EuBank_RESTDOTNET_GR08 - Cliente de Consola EurekaBank (REST .NET)
//  Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
// ============================================================================

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.InputEncoding = System.Text.Encoding.UTF8;

var view = new ConsoleView();

view.ShowWelcome(ServerConfig.ObtenerUrlApi());

// Opcion "Cambiar servidor" antes de iniciar sesion (IP del equipo servidor en la red local)
if (!ServidorView.MenuInicio())
{
    view.ShowMessage("\nSaliendo del sistema...");
    return;
}

using var service = new EuBankApiService();

// Login con maximo 3 intentos
const int MaxIntentos = 3;
int intentos = 0;
string? currentUser = null;

while (intentos < MaxIntentos)
{
    var (usuario, clave) = view.GetLoginCredentials();

    if (string.IsNullOrEmpty(usuario)) { view.ShowError("El usuario no puede estar vacío."); continue; }
    if (string.IsNullOrEmpty(clave)) { view.ShowError("La contraseña no puede estar vacía."); continue; }

    view.ShowAuthenticating();
    string? error;
    try
    {
        var resp = await service.LoginAsync(usuario, clave);
        if (resp.Success)
        {
            view.ShowAuthOk();
            view.ShowLoginSuccess(usuario);
            currentUser = usuario;
            break;
        }
        error = "Autenticación fallida: " + resp.Message;
    }
    catch (Exception ex)
    {
        error = "Error de conexión: " + ex.Message;
    }

    view.ShowAuthFail();
    intentos++;
    view.ShowLoginError($"{error} (Intento {intentos}/{MaxIntentos})");
    if (intentos >= MaxIntentos)
    {
        view.ShowError("Máximo de intentos alcanzado.");
        break;
    }
    if (!view.AskRetry()) break;
}

if (currentUser == null)
{
    view.ShowMessage("\nNo se pudo autenticar. Saliendo del sistema...");
    Pausar();
    return;
}

// Resolucion de la cuenta principal y el titular a partir de las cuentas de la base de datos
string titular = currentUser;
string miCuenta = "";
try
{
    var cuentasBD = await service.GetAllAccountsAsync();
    if (cuentasBD.Count > 0)
    {
        string u = currentUser.Trim().ToLowerInvariant();
        Account cuentaActiva = cuentasBD.Find(c => c.NombreCliente.ToLowerInvariant().Contains(u)) ?? cuentasBD[0];
        titular = cuentaActiva.NombreCliente;
        miCuenta = cuentaActiva.Codigo;
    }
}
catch (Exception ex)
{
    view.ShowError("No se pudo obtener las cuentas del servidor: " + ex.Message);
}

// Dashboard
while (true)
{
    int opcion = view.ShowDashboardMenu(titular, currentUser, miCuenta);
    try
    {
        switch (opcion)
        {
            case 1:
                view.DisplayMisMovimientos(titular, miCuenta, await service.GetMovementsAsync(miCuenta));
                break;

            case 2:
                view.DisplayCuentas(await service.GetAllAccountsAsync());
                break;

            case 3:
                string filtro = view.GetMovimientoFilter();
                var movimientos = string.IsNullOrEmpty(filtro)
                    ? await service.GetAllMovementsAsync()
                    : await service.GetMovementsAsync(filtro);
                view.DisplayMovimientos(movimientos);
                break;

            case 4:
            case 5:
            case 6:
                var cuentas = await service.GetAllAccountsAsync();
                MovementRequest? req = opcion switch
                {
                    4 => view.GetDepositoData(cuentas, miCuenta),
                    5 => view.GetRetiroData(cuentas, miCuenta),
                    _ => view.GetTransferenciaData(cuentas, miCuenta)
                };
                if (req != null)
                {
                    view.ShowOperationResult(await service.ProcessMovementAsync(req));
                }
                break;

            case 7:
                view.ShowMessage("\n¡Gracias por usar EuBank! ¡Adiós!");
                Pausar();
                return;

            default:
                view.ShowError("Opción no válida.");
                break;
        }
    }
    catch (Exception ex)
    {
        view.ShowError("Error al comunicarse con el servidor: " + ex.Message);
    }
}

static void Pausar()
{
    Console.WriteLine("\nPresione cualquier tecla para salir...");
    if (!Console.IsInputRedirected) Console.ReadKey();
}
