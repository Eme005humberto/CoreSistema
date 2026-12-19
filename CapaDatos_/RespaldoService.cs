using CapaDatos;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Configuration;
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
        public class ResultadoRespaldo
        {
            public string ArchivoLocal { get; set; }
            public bool CopiaExternaOk { get; set; }
            public string ErrorCopiaExterna { get; set; }
        }
            // ------------------------------------------------------------------
            // CREAR RESPALDO
            // ------------------------------------------------------------------
            public ResultadoRespaldo CrearRespaldo(string carpetaLocal, string carpetaExterna, int conservar)
            {
                Directory.CreateDirectory(carpetaLocal);

                string nombreBd;
                string archivo;

                using (SqlConnection cn = Conexion.Conectar())
                {
                    nombreBd = cn.Database;
                    string bd = "[" + nombreBd.Replace("]", "]]") + "]";
                    archivo = Path.Combine(carpetaLocal, nombreBd + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".bak");

                    using (SqlCommand cmd = new SqlCommand("BACKUP DATABASE " + bd + " TO DISK = @ruta WITH INIT, CHECKSUM", cn))
                    {
                        cmd.CommandTimeout = 600;
                        cmd.Parameters.AddWithValue("@ruta", archivo);
                        cmd.ExecuteNonQuery();
                    }

                    // Comprueba que el archivo generado se puede leer
                    using (SqlCommand cmd = new SqlCommand("RESTORE VERIFYONLY FROM DISK = @ruta WITH CHECKSUM", cn))
                    {
                        cmd.CommandTimeout = 600;
                        cmd.Parameters.AddWithValue("@ruta", archivo);
                        cmd.ExecuteNonQuery();
                    }
                }

                ResultadoRespaldo resultado = new ResultadoRespaldo { ArchivoLocal = archivo };

                // Copia FUERA de la computadora (USB, disco externo, carpeta de Drive/OneDrive)
                if (!string.IsNullOrWhiteSpace(carpetaExterna))
                {
                    try
                    {
                        Directory.CreateDirectory(carpetaExterna);
                        File.Copy(archivo, Path.Combine(carpetaExterna, Path.GetFileName(archivo)), true);
                        resultado.CopiaExternaOk = true;
                        LimpiarViejos(carpetaExterna, nombreBd, conservar);
                    }
                    catch (Exception ex)
                    {
                        resultado.CopiaExternaOk = false;
                        resultado.ErrorCopiaExterna = ex.Message;
                    }
                }

                LimpiarViejos(carpetaLocal, nombreBd, conservar);
                return resultado;
            }

            private static void LimpiarViejos(string carpeta, string prefijo, int conservar)
            {
                try
                {
                    IEnumerable<FileInfo> viejos = new DirectoryInfo(carpeta)
                        .GetFiles(prefijo + "_*.bak")
                        .OrderByDescending(f => f.LastWriteTime)
                        .Skip(Math.Max(conservar, 1));

                    foreach (FileInfo f in viejos)
                    {
                        f.Delete();
                    }
                }
                catch
                {
                    // Si no se puede borrar un respaldo viejo, no es motivo para fallar.
                }
            }

            // ------------------------------------------------------------------
            // ¿EXISTE LA BASE DE DATOS EN ESTA COMPUTADORA?
            // ------------------------------------------------------------------
            public bool BaseDatosExiste()
            {
                string nombreBd = ConfigurationManager.AppSettings["BaseDatos"];
                using (SqlConnection cn = ConectarMaster())
                using (SqlCommand cmd = new SqlCommand("SELECT DB_ID(@nombre)", cn))
                {
                    cmd.Parameters.AddWithValue("@nombre", nombreBd);
                    object r = cmd.ExecuteScalar();
                    return r != null && r != DBNull.Value;
                }
            }

            // ------------------------------------------------------------------
            // RESTAURAR RESPALDO (sirve para reemplazar los datos o para crear la
            // base de datos en una computadora nueva)
            // ------------------------------------------------------------------
            public void RestaurarRespaldo(string archivoBak, string carpetaTemporal)
            {
                if (!File.Exists(archivoBak))
                    throw new FileNotFoundException("No se encontró el archivo de respaldo.");

                // El servicio de SQL Server debe poder leer el archivo: se copia a una carpeta suya.
                Directory.CreateDirectory(carpetaTemporal);
                string copia = Path.Combine(carpetaTemporal, "restaurar_temp.bak");
                File.Copy(archivoBak, copia, true);

                string nombreBd = ConfigurationManager.AppSettings["BaseDatos"];
                string bd = "[" + nombreBd.Replace("]", "]]") + "]";

                try
                {
                    using (SqlConnection cn = ConectarMaster())
                    {
                        // 1. Comprobar que es un respaldo válido
                        Ejecutar(cn, "RESTORE VERIFYONLY FROM DISK = @ruta", copia);

                        // 2. ¿Existe ya la base de datos?
                        bool existe;
                        using (SqlCommand cmd = new SqlCommand("SELECT DB_ID(@nombre)", cn))
                        {
                            cmd.Parameters.AddWithValue("@nombre", nombreBd);
                            object r = cmd.ExecuteScalar();
                            existe = r != null && r != DBNull.Value;
                        }

                        if (existe)
                        {
                            // Reemplazar los datos actuales
                            try
                            {
                                Ejecutar(cn, "ALTER DATABASE " + bd + " SET SINGLE_USER WITH ROLLBACK IMMEDIATE", null);
                                Ejecutar(cn, "RESTORE DATABASE " + bd + " FROM DISK = @ruta WITH REPLACE", copia);
                            }
                            finally
                            {
                                try { Ejecutar(cn, "ALTER DATABASE " + bd + " SET MULTI_USER", null); }
                                catch { }
                            }
                        }
                        else
                        {
                            // Computadora nueva: se ubican los archivos en la carpeta de datos de ESTA instancia
                            List<string[]> archivos = new List<string[]>();
                            using (SqlCommand cmd = new SqlCommand("RESTORE FILELISTONLY FROM DISK = @ruta", cn))
                            {
                                cmd.CommandTimeout = 0;
                                cmd.Parameters.AddWithValue("@ruta", copia);
                                using (SqlDataReader rd = cmd.ExecuteReader())
                                {
                                    while (rd.Read())
                                    {
                                        archivos.Add(new string[] { Convert.ToString(rd["LogicalName"]), Convert.ToString(rd["Type"]) });
                                    }
                                }
                            }

                            string rutaDatos = ValorServidor(cn, "InstanceDefaultDataPath");
                            string rutaLog = ValorServidor(cn, "InstanceDefaultLogPath");
                            if (string.IsNullOrEmpty(rutaDatos))
                                throw new Exception("No se pudo determinar la carpeta de datos de SQL Server en esta computadora.");
                            if (string.IsNullOrEmpty(rutaLog))
                                rutaLog = rutaDatos;

                            StringBuilder mover = new StringBuilder();
                            int datos = 0;
                            foreach (string[] a in archivos)
                            {
                                bool esLog = a[1] == "L";
                                string extension = esLog ? ".ldf" : (datos == 0 ? ".mdf" : ".ndf");
                                string destino = Path.Combine(esLog ? rutaLog : rutaDatos, nombreBd + "_" + a[0] + extension);
                                mover.Append(", MOVE '" + a[0].Replace("'", "''") + "' TO '" + destino.Replace("'", "''") + "'");
                                if (!esLog) datos++;
                            }

                            Ejecutar(cn, "RESTORE DATABASE " + bd + " FROM DISK = @ruta WITH RECOVERY" + mover, copia);
                        }
                    }
                }
                finally
                {
                    try { File.Delete(copia); } catch { }
                    SqlConnection.ClearAllPools();
                }
            }

            // ------------------------------------------------------------------
            // Auxiliares
            // ------------------------------------------------------------------
            private static SqlConnection ConectarMaster()
            {
                string servidor = ConfigurationManager.AppSettings["Servidor"];
                SqlConnection cn = new SqlConnection(
                    "Server=" + servidor + ";Database=master;Trusted_Connection=True;TrustServerCertificate=True;");
                cn.Open();
                return cn;
            }

            private static void Ejecutar(SqlConnection cn, string sql, string rutaBak)
            {
                using (SqlCommand cmd = new SqlCommand(sql, cn))
                {
                    cmd.CommandTimeout = 0;
                    if (rutaBak != null)
                        cmd.Parameters.AddWithValue("@ruta", rutaBak);
                    cmd.ExecuteNonQuery();
                }
            }

            private static string ValorServidor(SqlConnection cn, string propiedad)
            {
                using (SqlCommand cmd = new SqlCommand("SELECT CAST(SERVERPROPERTY('" + propiedad + "') AS NVARCHAR(500))", cn))
                {
                    object r = cmd.ExecuteScalar();
                    return (r == null || r == DBNull.Value) ? null : Convert.ToString(r);
                }
            }
        }
}
