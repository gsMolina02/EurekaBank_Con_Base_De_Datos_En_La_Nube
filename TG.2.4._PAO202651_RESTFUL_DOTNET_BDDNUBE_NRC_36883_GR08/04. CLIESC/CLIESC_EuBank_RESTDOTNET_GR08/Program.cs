using System;
using System.Windows.Forms;

namespace CLIESC_EuBank_RESTDOTNET_GR08
{
    internal static class Program
    {
        /// <summary>
        /// Punto de entrada del Cliente de Escritorio EurekaBank (REST .NET - GR08).
        /// </summary>
        [STAThread]
        static void Main()
        {
            // Los formularios se disenaron sin escalado DPI (.NET Framework); se conserva su distribucion.
            Application.SetHighDpiMode(HighDpiMode.DpiUnawareGdiScaled);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new views.Login());
        }
    }
}
