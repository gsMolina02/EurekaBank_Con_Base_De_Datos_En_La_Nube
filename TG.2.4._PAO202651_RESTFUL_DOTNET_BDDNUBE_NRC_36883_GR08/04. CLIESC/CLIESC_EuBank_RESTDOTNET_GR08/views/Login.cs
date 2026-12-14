using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using CLIESC_EuBank_RESTDOTNET_GR08.Services;

namespace CLIESC_EuBank_RESTDOTNET_GR08.views
{
    public partial class Login : Form
    {
        public Login()
        {
            InitializeComponent();
            // Opcion "Cambiar servidor" (IP del equipo servidor en la red local)
            ServidorDialogo.AgregarEnlace(pnl_credenciales, btn_Ingresar, Sesion.Reconectar);
        }

        [DllImport("user32.DLL", EntryPoint = "ReleaseCapture")]
        private extern static void ReleaseCapture();
        [DllImport("user32.DLL", EntryPoint = "SendMessage")]
        private extern static void SendMessage(System.IntPtr hWnd, int wMsg, int wParam, int IParam);

        private void header_MouseDown(object sender, MouseEventArgs e)
        {
            ReleaseCapture();
            SendMessage(this.Handle, 0x112, 0xf012, 0);
        }

        private void btn_exit_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void min_button_Click(object sender, EventArgs e)
        {
            this.WindowState = FormWindowState.Minimized;
        }

        private void lblUser_Click(object sender, EventArgs e)
        {
        }

        private void Login_Load(object sender, EventArgs e)
        {
        }

        private void btn_Ingresar_Click(object sender, EventArgs e)
        {
        }

        private async Task btn_Ingresar_Click_1Async(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(tbx_user.Text) || string.IsNullOrWhiteSpace(txb_password.Text))
            {
                MessageBox.Show("Por favor, ingrese usuario y contraseña.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string user = tbx_user.Text.Trim();
            string pass = txb_password.Text;

            btn_Ingresar.Enabled = false;
            Cursor = Cursors.WaitCursor;
            try
            {
                // POST /api/coreBancario/login
                var resultado = await Sesion.Api.LoginAsync(user, pass);

                if (resultado.Success)
                {
                    this.Hide();
                    var home = new Home();
                    home.User = user;
                    home.ShowDialog();
                    this.Close();
                }
                else
                {
                    MessageBox.Show("Usuario o contraseña incorrectos", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al conectar con el servicio REST: {ex.Message}\n\nServidor: {Sesion.Api.BaseUrl}",
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
                if (!IsDisposed) btn_Ingresar.Enabled = true;
            }
        }
    }
}
