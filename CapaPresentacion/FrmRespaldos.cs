using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CapaPresentacion
{
    /// <summary>Pantalla de respaldos creada solo con código (no necesita diseñador).</summary>
    public class FrmRespaldos : Form
    {
        private static readonly Color Morado = Color.FromArgb(128, 0, 128);

        private TextBox txtLocal;
        private TextBox txtExterna;
        private NumericUpDown nudConservar;
        private Label lblUltimoLocal;
        private Label lblUltimaExterna;
        private Label lblEstado;
        private Button btnGuardar;
        private Button btnRespaldar;
        private Button btnRestaurar;

        public FrmRespaldos()
        {
            Construir();
            CargarDatos();
        }

        private void Construir()
        {
            Text = "Respaldos";
            BackColor = Color.White;
            Font = new Font("Segoe UI", 10F);
            AutoScroll = true;

            int x = 25;
            int y = 20;

            Controls.Add(new Label
            {
                Text = "Respaldos",
                Font = new Font("Segoe UI", 20F, FontStyle.Bold),
                ForeColor = Morado,
                AutoSize = true,
                Location = new Point(x, y)
            });
            y += 55;

            Controls.Add(new Label
            {
                Text = "El sistema crea una copia de seguridad automáticamente al abrir y al cerrar. " +
                       "Para que sirva si esta computadora se daña, la copia también debe guardarse FUERA de ella: " +
                       "una memoria USB, un disco externo o una carpeta sincronizada con Google Drive u OneDrive.",
                Location = new Point(x, y),
                Size = new Size(830, 65)
            });
            y += 80;

            // Carpeta local
            Controls.Add(new Label { Text = "Carpeta de respaldos en esta computadora:", AutoSize = true, Location = new Point(x, y) });
            y += 28;
            txtLocal = new TextBox { Location = new Point(x, y), Width = 600 };
            Controls.Add(txtLocal);
            Button btnLocal = CrearBoton("Examinar...", Color.FromArgb(110, 110, 110), 130, new Point(x + 615, y - 3));
            btnLocal.Click += (s, e) => ElegirCarpeta(txtLocal);
            Controls.Add(btnLocal);
            y += 50;

            // Carpeta externa
            Controls.Add(new Label
            {
                Text = "Carpeta EXTERNA (USB, disco externo, Google Drive u OneDrive):",
                AutoSize = true,
                Location = new Point(x, y)
            });
            y += 28;
            txtExterna = new TextBox { Location = new Point(x, y), Width = 600 };
            Controls.Add(txtExterna);
            Button btnExterna = CrearBoton("Examinar...", Color.FromArgb(110, 110, 110), 130, new Point(x + 615, y - 3));
            btnExterna.Click += (s, e) => ElegirCarpeta(txtExterna);
            Controls.Add(btnExterna);
            y += 50;

            // Cantidad a conservar
            Controls.Add(new Label { Text = "Respaldos que se conservan:", AutoSize = true, Location = new Point(x, y + 3) });
            nudConservar = new NumericUpDown { Location = new Point(x + 230, y), Width = 70, Minimum = 3, Maximum = 60, Value = 10 };
            Controls.Add(nudConservar);
            y += 50;

            // Estado
            lblUltimoLocal = new Label { AutoSize = true, Location = new Point(x, y) };
            Controls.Add(lblUltimoLocal);
            y += 28;
            lblUltimaExterna = new Label { AutoSize = true, Location = new Point(x, y) };
            Controls.Add(lblUltimaExterna);
            y += 34;
            lblEstado = new Label { Location = new Point(x, y), Size = new Size(830, 60), Font = new Font("Segoe UI", 10F, FontStyle.Bold) };
            Controls.Add(lblEstado);
            y += 75;

            // Botones
            btnGuardar = CrearBoton("Guardar configuración", Morado, 210, new Point(x, y));
            btnGuardar.Click += (s, e) =>
            {
                if (GuardarConfiguracion())
                {
                    CargarDatos();
                    ActualizarAvisoPrincipal();
                    MessageBox.Show("Configuración guardada.", "Respaldos", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };
            Controls.Add(btnGuardar);

            btnRespaldar = CrearBoton("Respaldar ahora", Color.FromArgb(60, 176, 67), 180, new Point(x + 225, y));
            btnRespaldar.Click += BtnRespaldar_Click;
            Controls.Add(btnRespaldar);

            btnRestaurar = CrearBoton("Restaurar respaldo...", Color.FromArgb(244, 67, 54), 210, new Point(x + 420, y));
            btnRestaurar.Click += (s, e) =>
            {
                if (RespaldoRestaurador.PedirYRestaurar(this, true))
                    Application.Exit();
            };
            Controls.Add(btnRestaurar);
        }

        private Button CrearBoton(string texto, Color color, int ancho, Point ubicacion)
        {
            Button b = new Button
            {
                Text = texto,
                BackColor = color,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Size = new Size(ancho, 36),
                Location = ubicacion,
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        private void ElegirCarpeta(TextBox destino)
        {
            using (FolderBrowserDialog dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Seleccione la carpeta";
                if (!string.IsNullOrWhiteSpace(destino.Text) && Directory.Exists(destino.Text))
                    dlg.SelectedPath = destino.Text;

                if (dlg.ShowDialog(this) == DialogResult.OK)
                    destino.Text = dlg.SelectedPath;
            }
        }

        private static string Formato(DateTime? fecha)
        {
            return fecha.HasValue ? fecha.Value.ToString("dd/MM/yyyy HH:mm") : "nunca";
        }

        private void CargarDatos()
        {
            txtLocal.Text = RespaldoConfig.CarpetaLocal;
            txtExterna.Text = RespaldoConfig.CarpetaExterna;
            nudConservar.Value = Math.Max(nudConservar.Minimum, Math.Min(nudConservar.Maximum, RespaldoConfig.Conservar));

            lblUltimoLocal.Text = "Último respaldo en esta computadora: " + Formato(RespaldoConfig.UltimoRespaldoLocal);
            lblUltimaExterna.Text = "Última copia fuera de la computadora: " + Formato(RespaldoConfig.UltimaCopiaExterna);

            string aviso = RespaldoAviso.ObtenerMensaje();
            if (!string.IsNullOrEmpty(RespaldoConfig.UltimoError))
            {
                lblEstado.Text = RespaldoConfig.UltimoError;
                lblEstado.ForeColor = Color.Firebrick;
            }
            else if (aviso != null)
            {
                lblEstado.Text = aviso;
                lblEstado.ForeColor = Color.Firebrick;
            }
            else
            {
                lblEstado.Text = "Todo en orden: la copia externa está al día.";
                lblEstado.ForeColor = Color.SeaGreen;
            }
        }

        private bool GuardarConfiguracion()
        {
            string local = txtLocal.Text.Trim();
            string externa = txtExterna.Text.Trim();

            if (local.Length == 0)
            {
                MessageBox.Show("Indique la carpeta de respaldos de esta computadora.", "Respaldos", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            try
            {
                Directory.CreateDirectory(local);
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo usar la carpeta de esta computadora:\n" + ex.Message, "Respaldos", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (externa.Length > 0)
            {
                try
                {
                    string a = Path.GetFullPath(local).TrimEnd('\\');
                    string b = Path.GetFullPath(externa).TrimEnd('\\');

                    if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase))
                    {
                        MessageBox.Show("La carpeta externa debe ser distinta de la carpeta de esta computadora.", "Respaldos", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return false;
                    }

                    if (string.Equals(Path.GetPathRoot(a), Path.GetPathRoot(b), StringComparison.OrdinalIgnoreCase))
                    {
                        DialogResult r = MessageBox.Show(
                            "La carpeta externa está en el mismo disco que la carpeta local.\n\n" +
                            "Si es una carpeta sincronizada con Google Drive u OneDrive puede continuar. " +
                            "Si no, el respaldo se perdería junto con el disco.\n\n¿Desea continuar?",
                            "Respaldos", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                        if (r != DialogResult.Yes) return false;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("La carpeta externa no es válida:\n" + ex.Message, "Respaldos", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
            }

            RespaldoConfig.CarpetaLocal = local;
            RespaldoConfig.CarpetaExterna = externa;
            RespaldoConfig.Conservar = (int)nudConservar.Value;
            RespaldoConfig.Guardar();
            return true;
        }

        private void SetOcupado(bool ocupado)
        {
            btnGuardar.Enabled = !ocupado;
            btnRespaldar.Enabled = !ocupado;
            btnRestaurar.Enabled = !ocupado;
            Cursor = ocupado ? Cursors.WaitCursor : Cursors.Default;
        }

        private void ActualizarAvisoPrincipal()
        {
            FrmPuntoVenta principal = ParentForm as FrmPuntoVenta;
            if (principal != null) principal.ActualizarAvisoRespaldo();
        }

        private async void BtnRespaldar_Click(object sender, EventArgs e)
        {
            if (!GuardarConfiguracion()) return;

            SetOcupado(true);
            string mensaje = null;
            bool ok = false;

            await Task.Run(() =>
            {
                string m;
                ok = RespaldoAutomatico.Ejecutar(out m);
                mensaje = m;
            });

            SetOcupado(false);
            CargarDatos();
            ActualizarAvisoPrincipal();

            bool sinProblemas = ok && string.IsNullOrEmpty(RespaldoConfig.UltimoError);
            MessageBox.Show(mensaje, "Respaldo", MessageBoxButtons.OK,
                sinProblemas ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            // 
            // FrmRespaldos
            // 
            this.ClientSize = new System.Drawing.Size(282, 253);
            this.Name = "FrmRespaldos";
            this.Load += new System.EventHandler(this.FrmRespaldos_Load);
            this.ResumeLayout(false);

        }

        private void FrmRespaldos_Load(object sender, EventArgs e)
        {

        }
    }
}
