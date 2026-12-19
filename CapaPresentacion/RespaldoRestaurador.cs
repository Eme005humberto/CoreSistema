using CapaDatos;
using CapaDatos_;
using System;
using System.IO;
using System.Windows.Forms;

namespace CapaPresentacion
{
    internal static class RespaldoRestaurador
    {
        /// <summary>
        /// Pide el archivo .bak y restaura la base de datos.
        /// desdeSistema = true  -> el usuario ya inició sesión (reemplaza los datos actuales).
        /// desdeSistema = false -> se usa al arrancar en una computadora nueva sin base de datos.
        /// Devuelve true si se restauró correctamente.
        /// </summary>
        public static bool PedirYRestaurar(IWin32Window owner, bool desdeSistema)
        {
            if (desdeSistema && !string.Equals(Sesion.Cargo, "Administrador", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(owner, "Solo un usuario con cargo Administrador puede restaurar un respaldo.",
                    "Restaurar respaldo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            string archivo;
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "Seleccione el archivo de respaldo (.bak)";
                dlg.Filter = "Respaldo de SQL Server (*.bak)|*.bak";

                string inicial = RespaldoConfig.CarpetaExterna;
                if (string.IsNullOrWhiteSpace(inicial) || !Directory.Exists(inicial))
                    inicial = RespaldoConfig.CarpetaLocal;
                if (!string.IsNullOrWhiteSpace(inicial) && Directory.Exists(inicial))
                    dlg.InitialDirectory = inicial;

                if (dlg.ShowDialog(owner) != DialogResult.OK) return false;
                archivo = dlg.FileName;
            }

            string pregunta = desdeSistema
                ? "Se REEMPLAZARÁN todos los datos actuales (ventas, inventario, usuarios) por los del respaldo:\n\n" +
                  archivo + "\n\nAntes se guardará una copia de los datos actuales. ¿Desea continuar?"
                : "Se creará la base de datos del sistema con la información del respaldo:\n\n" + archivo + "\n\n¿Desea continuar?";

            if (MessageBox.Show(owner, pregunta, "Restaurar respaldo", MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return false;

            RespaldoService servicio = new RespaldoService();
            Cursor anterior = Cursor.Current;
            Cursor.Current = Cursors.WaitCursor;

            try
            {
                if (desdeSistema)
                {
                    try
                    {
                        // Copia de seguridad de lo que hay ahora, por si el respaldo elegido no era el correcto.
                        servicio.CrearRespaldo(RespaldoConfig.CarpetaLocal, null, RespaldoConfig.Conservar);
                    }
                    catch
                    {
                        // Si la base actual está dañada no se puede respaldar; se continúa con la restauración.
                    }
                }

                servicio.RestaurarRespaldo(archivo, RespaldoConfig.CarpetaLocal);
            }
            catch (Exception ex)
            {
                string ayuda = "";
                string m = ex.Message ?? "";
                if (m.IndexOf("Operating system error 5", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    m.IndexOf("denied", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    m.IndexOf("denegado", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    ayuda = "\n\nSugerencia: SQL Server no tiene permiso sobre la carpeta " + RespaldoConfig.CarpetaLocal +
                            ". Dele permiso al servicio de SQL Server en esa carpeta (ver instrucciones de instalación).";
                }

                MessageBox.Show(owner, "No se pudo restaurar el respaldo:\n\n" + m + ayuda,
                    "Restaurar respaldo", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            finally
            {
                Cursor.Current = anterior;
            }

            MessageBox.Show(owner,
                desdeSistema
                    ? "Respaldo restaurado correctamente.\n\nEl sistema se cerrará. Ábralo de nuevo e inicie sesión."
                    : "Base de datos restaurada correctamente.",
                "Restaurar respaldo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return true;
        }
    }
}
