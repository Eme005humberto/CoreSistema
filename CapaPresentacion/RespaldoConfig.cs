using System;
using System.Globalization;
using System.IO;

namespace CapaPresentacion
{
    /// <summary>Guarda la configuración de respaldos en un archivo de texto del usuario de Windows.</summary>
    internal static class RespaldoConfig
    {
        private static readonly string CarpetaConfig = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SistemaVentas");
        private static readonly string ArchivoConfig = Path.Combine(CarpetaConfig, "respaldo.cfg");
        private static readonly object Candado = new object();

        public static string CarpetaLocal { get; set; } = @"C:\Respaldos";
        public static string CarpetaExterna { get; set; } = "";
        public static int Conservar { get; set; } = 10;
        public static DateTime? UltimoRespaldoLocal { get; set; }
        public static DateTime? UltimaCopiaExterna { get; set; }
        public static string UltimoError { get; set; } = "";

        static RespaldoConfig()
        {
            Cargar();
        }

        public static void Cargar()
        {
            lock (Candado)
            {
                try
                {
                    if (!File.Exists(ArchivoConfig)) return;

                    foreach (string linea in File.ReadAllLines(ArchivoConfig))
                    {
                        int i = linea.IndexOf('=');
                        if (i <= 0) continue;

                        string clave = linea.Substring(0, i).Trim();
                        string valor = linea.Substring(i + 1).Trim();

                        switch (clave)
                        {
                            case "CarpetaLocal":
                                if (valor.Length > 0) CarpetaLocal = valor;
                                break;
                            case "CarpetaExterna":
                                CarpetaExterna = valor;
                                break;
                            case "Conservar":
                                int n;
                                if (int.TryParse(valor, out n) && n >= 1 && n <= 60) Conservar = n;
                                break;
                            case "UltimoRespaldoLocal":
                                UltimoRespaldoLocal = LeerFecha(valor);
                                break;
                            case "UltimaCopiaExterna":
                                UltimaCopiaExterna = LeerFecha(valor);
                                break;
                            case "UltimoError":
                                UltimoError = valor;
                                break;
                        }
                    }
                }
                catch
                {
                    // Si el archivo está dañado se usan los valores por defecto.
                }
            }
        }

        public static void Guardar()
        {
            lock (Candado)
            {
                try
                {
                    Directory.CreateDirectory(CarpetaConfig);
                    File.WriteAllLines(ArchivoConfig, new string[]
                    {
                        "CarpetaLocal=" + CarpetaLocal,
                        "CarpetaExterna=" + CarpetaExterna,
                        "Conservar=" + Conservar,
                        "UltimoRespaldoLocal=" + EscribirFecha(UltimoRespaldoLocal),
                        "UltimaCopiaExterna=" + EscribirFecha(UltimaCopiaExterna),
                        "UltimoError=" + (UltimoError ?? "").Replace("\r", " ").Replace("\n", " ")
                    });
                }
                catch
                {
                    // No se debe interrumpir el sistema por no poder guardar esta configuración.
                }
            }
        }

        private static DateTime? LeerFecha(string texto)
        {
            DateTime d;
            if (DateTime.TryParse(texto, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out d))
                return d;
            return null;
        }

        private static string EscribirFecha(DateTime? fecha)
        {
            return fecha.HasValue ? fecha.Value.ToString("o", CultureInfo.InvariantCulture) : "";
        }
    }
}
