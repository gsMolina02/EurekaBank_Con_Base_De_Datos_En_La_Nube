using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using CLIESC_EuBank_RESTDOTNET_GR08.Services;

namespace CLIESC_EuBank_RESTDOTNET_GR08.views
{
    /// <summary>
    /// Opcion "Cambiar servidor" del cliente de escritorio (Grupo 08 - NRC 36883): muestra el servidor actual,
    /// pide la IP del equipo servidor, la valida, prueba la conexion y la guarda para la proxima vez.
    /// </summary>
    public static class ServidorDialogo
    {
        private const string Titulo = "Cambiar servidor";

        /// <summary>
        /// Agrega el enlace "Cambiar servidor" debajo de un control (el boton de iniciar sesion).
        /// alCambiar se ejecuta si el usuario guardo o borro la IP.
        /// </summary>
        public static void AgregarEnlace(Control contenedor, Control debajoDe, Action? alCambiar = null)
        {
            var enlace = new LinkLabel
            {
                Text = "⚙ Cambiar servidor",
                AutoSize = true,
                BackColor = Color.Transparent,
                LinkColor = Color.DarkOrchid,
                ActiveLinkColor = Color.FromArgb(91, 44, 99),
                Font = new Font("Segoe UI", 9.75F, FontStyle.Regular),
                LinkBehavior = LinkBehavior.HoverUnderline,
                TabStop = true
            };
            var ayuda = new ToolTip();
            ayuda.SetToolTip(enlace, "Servidor actual: " + ServidorUsuario.ServidorActual());
            enlace.LinkClicked += (s, e) =>
            {
                if (Mostrar(contenedor.FindForm()) && alCambiar != null) alCambiar();
                ayuda.SetToolTip(enlace, "Servidor actual: " + ServidorUsuario.ServidorActual());
            };
            contenedor.Controls.Add(enlace);
            enlace.Location = new Point((contenedor.ClientSize.Width - enlace.PreferredWidth) / 2, debajoDe.Bottom + 6);
        }

        /// <summary>Muestra el dialogo. Devuelve true si se guardo o se borro la IP.</summary>
        public static bool Mostrar(IWin32Window? padre)
        {
            bool cambiado = false;
            string? guardado = ServidorUsuario.LeerGuardado();

            using (var form = new Form())
            {
                form.Text = Titulo;
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.StartPosition = padre != null ? FormStartPosition.CenterParent : FormStartPosition.CenterScreen;
                form.MaximizeBox = false;
                form.MinimizeBox = false;
                form.ShowInTaskbar = false;
                form.Font = new Font("Segoe UI", 9F);
                form.ClientSize = new Size(560, 300);
                form.BackColor = Color.White;

                var lblActual = new Label { Location = new Point(16, 14), Size = new Size(528, 20) };
                var lblOrigen = new Label { Location = new Point(16, 36), Size = new Size(528, 34), ForeColor = Color.DimGray };
                var lblAviso = new Label { Location = new Point(16, 70), Size = new Size(528, 20), ForeColor = Color.DarkOrange };
                var lblAyuda = new Label
                {
                    Location = new Point(16, 94),
                    Size = new Size(528, 52),
                    Text = ServidorUsuario.Formato + " En el equipo servidor, la IP aparece con el comando ipconfig."
                };
                var txtServidor = new TextBox
                {
                    Location = new Point(16, 150),
                    Size = new Size(528, 25),
                    Font = new Font("Segoe UI", 11F),
                    Text = guardado ?? ""
                };
                var lblEstado = new Label { Location = new Point(16, 182), Size = new Size(528, 62) };
                var btnGuardar = Boton("Probar y guardar", new Point(16, 254), 160, true);
                var btnBorrar = Boton("Borrar IP guardada", new Point(186, 254), 160, false);
                var btnCancelar = Boton("Cancelar", new Point(434, 254), 110, false);
                btnCancelar.DialogResult = DialogResult.Cancel;

                Action refrescar = () =>
                {
                    lblActual.Text = "Servidor actual: " + ServidorUsuario.ServidorActual();
                    lblOrigen.Text = "Origen: " + ServidorUsuario.DescribirOrigen();
                    string? variable = ServidorUsuario.VariableEntorno();
                    lblAviso.Text = variable == null ? "" :
                        "La variable de entorno " + variable + " está definida y tiene prioridad sobre la IP guardada.";
                };
                refrescar();

                btnBorrar.Click += (s, e) =>
                {
                    try
                    {
                        ServidorUsuario.BorrarGuardado();
                        cambiado = true;
                        refrescar();
                        Estado(lblEstado, true, "Se borró la IP guardada.");
                    }
                    catch (ArgumentException ex)
                    {
                        Estado(lblEstado, false, ex.Message);
                    }
                };

                btnGuardar.Click += async (s, e) =>
                {
                    string url;
                    try
                    {
                        url = ServidorUsuario.Completar(txtServidor.Text);
                    }
                    catch (ArgumentException ex)
                    {
                        Estado(lblEstado, false, ex.Message);
                        return;
                    }

                    Estado(lblEstado, true, "Probando la conexión con " + url + " ...");
                    btnGuardar.Enabled = btnBorrar.Enabled = btnCancelar.Enabled = false;
                    form.UseWaitCursor = true;
                    ResultadoPrueba prueba;
                    try
                    {
                        prueba = await Task.Run(() => ServidorUsuario.Probar(url));
                    }
                    finally
                    {
                        form.UseWaitCursor = false;
                        btnGuardar.Enabled = btnBorrar.Enabled = btnCancelar.Enabled = true;
                    }
                    if (form.IsDisposed) return;

                    Estado(lblEstado, prueba.Exitoso, prueba.Mensaje);
                    if (!prueba.Exitoso &&
                        MessageBox.Show(form, prueba.Mensaje + "\n\n¿Desea guardar la dirección " + url + " de todas formas?",
                            Titulo, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                    {
                        txtServidor.Text = url;
                        return;
                    }

                    try
                    {
                        ServidorUsuario.Guardar(url);
                    }
                    catch (ArgumentException ex)
                    {
                        Estado(lblEstado, false, ex.Message);
                        return;
                    }
                    cambiado = true;
                    string mensaje = (prueba.Exitoso ? prueba.Mensaje + "\n\n" : "") +
                                     "Servidor guardado para la próxima vez: " + url;
                    if (ServidorUsuario.VariableEntorno() != null)
                        mensaje += "\n\nAviso: la variable " + ServidorUsuario.VariableEntorno() + " tiene prioridad sobre esta IP.";
                    MessageBox.Show(form, mensaje, Titulo, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    form.DialogResult = DialogResult.OK;
                };

                form.Controls.AddRange(new Control[]
                {
                    lblActual, lblOrigen, lblAviso, lblAyuda, txtServidor, lblEstado, btnGuardar, btnBorrar, btnCancelar
                });
                form.AcceptButton = btnGuardar;
                form.CancelButton = btnCancelar;
                form.ShowDialog(padre);
            }
            return cambiado;
        }

        private static Button Boton(string texto, Point ubicacion, int ancho, bool principal)
        {
            var b = new Button
            {
                Text = texto,
                Location = ubicacion,
                Size = new Size(ancho, 32),
                FlatStyle = FlatStyle.Flat,
                BackColor = principal ? Color.DarkOrchid : Color.White,
                ForeColor = principal ? Color.White : Color.DarkOrchid,
                UseVisualStyleBackColor = false
            };
            b.FlatAppearance.BorderColor = Color.DarkOrchid;
            return b;
        }

        private static void Estado(Label etiqueta, bool exitoso, string texto)
        {
            etiqueta.ForeColor = exitoso ? Color.SeaGreen : Color.Firebrick;
            etiqueta.Text = texto;
        }
    }
}
