using CapaDatos;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CapaDatos_
{
    /*
     * Desarrollador : Emerson Humberto Carpaño Granados
     * Fecha: 17/12/2026
     * Esta clase sirve para realizar respaldos de la base de datos y guardarlos en una carpeta local 
     * y opcionalmente en una carpeta externa (como un USB o un servicio en la nube).        
     */
    public class RespaldoService
    {
        public string CrearRespaldo(string carpetaLocal, string carpetaExterna, int conservar = 10)
        {
            Directory.CreateDirectory(carpetaLocal);

            var cn = Conexion.Conectar();
            string bd = "[" + cn.Database.Replace("]", "]]") + "]";
            string archivo = Path.Combine(carpetaLocal, $"{cn.Database}_{DateTime.Now:yyyyMMdd_HHmmss}.bak");

            using (var cmd = new SqlCommand($"BACKUP DATABASE {bd} TO DISK = @ruta WITH INIT, CHECKSUM", cn))
            {
                cmd.CommandTimeout = 300;
                cmd.Parameters.AddWithValue("@ruta", archivo);
                cmd.ExecuteNonQuery();
            }

            // Comprueba que el archivo se puede leer
            using (var cmd = new SqlCommand("RESTORE VERIFYONLY FROM DISK = @ruta", cn))
            {
                cmd.Parameters.AddWithValue("@ruta", archivo);
                cmd.ExecuteNonQuery();
            }

            // Copia fuera de la máquina (carpeta de Drive/OneDrive o USB)
            if (!string.IsNullOrWhiteSpace(carpetaExterna))
                File.Copy(archivo, Path.Combine(carpetaExterna, Path.GetFileName(archivo)), true);

            // Conserva solo los últimos N respaldos locales
            foreach (var viejo in new DirectoryInfo(carpetaLocal).GetFiles("*.bak")
                         .OrderByDescending(f => f.CreationTime).Skip(conservar))
                viejo.Delete();

            return archivo;
        }
    }
}
