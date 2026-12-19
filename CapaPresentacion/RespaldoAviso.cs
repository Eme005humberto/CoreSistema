using System;

namespace CapaPresentacion
{
    internal static class RespaldoAviso
    {
        /// <summary>Devuelve el texto de advertencia, o null si la copia externa está al día.</summary>
        public static string ObtenerMensaje()
        {
            if (string.IsNullOrWhiteSpace(RespaldoConfig.CarpetaExterna))
            {
                return "ATENCIÓN: no hay copia de seguridad EXTERNA configurada. " +
                       "Si esta computadora se daña, se perderán los datos. Haga clic aquí para configurarla.";
            }

            DateTime? copia = RespaldoConfig.UltimaCopiaExterna;
            if (!copia.HasValue)
            {
                return "ATENCIÓN: aún no se ha copiado ningún respaldo a la carpeta externa. Haga clic aquí para revisarlo.";
            }

            double dias = (DateTime.Now - copia.Value).TotalDays;
            if (dias >= 2)
            {
                return "ATENCIÓN: hace " + (int)dias + " días que no se copia el respaldo fuera de esta computadora " +
                       "(conecte la USB o revise la carpeta). Haga clic aquí.";
            }

            return null;
        }
    }
}
