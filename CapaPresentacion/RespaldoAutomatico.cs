using CapaDatos;
using CapaDatos_;
using System;
using System.Threading.Tasks;
using System.Windows.Forms;
using static CapaDatos_.RespaldoService;

namespace CapaPresentacion
{
    internal static class RespaldoAutomatico
    {
        private static readonly object Candado = new object();
        private static bool _enCurso;

        /// <summary>
        /// Crea un respaldo ahora. Devuelve true si el respaldo en esta computadora se creó.
        /// Nunca lanza excepciones: los problemas quedan en RespaldoConfig.UltimoError.
        /// </summary>
        public static bool Ejecutar(out string mensaje)
        {
            lock (Candado)
            {
                if (_enCurso)
                {
                    mensaje = "Ya hay un respaldo en curso. Espere unos segundos.";
                    return false;
                }
                _enCurso = true;
            }

            try
            {
                ResultadoRespaldo r = new RespaldoService().CrearRespaldo(
                    RespaldoConfig.CarpetaLocal, RespaldoConfig.CarpetaExterna, RespaldoConfig.Conservar);

                RespaldoConfig.UltimoRespaldoLocal = DateTime.Now;

                if (string.IsNullOrWhiteSpace(RespaldoConfig.CarpetaExterna))
                {
                    RespaldoConfig.UltimoError = "";
                    mensaje = "Respaldo creado en esta computadora, pero falta configurar la carpeta EXTERNA (USB o nube).";
                }
                else if (r.CopiaExternaOk)
                {
                    RespaldoConfig.UltimaCopiaExterna = DateTime.Now;
                    RespaldoConfig.UltimoError = "";
                    mensaje = "Respaldo creado y copiado correctamente a: " + RespaldoConfig.CarpetaExterna;
                }
                else
                {
                    RespaldoConfig.UltimoError = "No se pudo copiar a la carpeta externa: " + r.ErrorCopiaExterna;
                    mensaje = RespaldoConfig.UltimoError;
                }

                RespaldoConfig.Guardar();
                return true;
            }
            catch (Exception ex)
            {
                RespaldoConfig.UltimoError = "Falló el respaldo: " + ex.Message;
                RespaldoConfig.Guardar();
                mensaje = RespaldoConfig.UltimoError;
                return false;
            }
            finally
            {
                lock (Candado) { _enCurso = false; }
            }
        }

        /// <summary>Al abrir el sistema: si hoy aún no hay respaldo, lo crea en segundo plano (sin bloquear la pantalla).</summary>
        public static void AlAbrir(Action alTerminar)
        {
            DateTime? ultimo = RespaldoConfig.UltimoRespaldoLocal;
            if (ultimo.HasValue && ultimo.Value.Date == DateTime.Today) return;

            Task.Run(() =>
            {
                string mensaje;
                Ejecutar(out mensaje);
                if (alTerminar != null) alTerminar();
            });
        }

        /// <summary>Al cerrar el sistema: crea un respaldo si el último tiene más de 30 minutos.</summary>
        public static void AlCerrar()
        {
            DateTime? ultimo = RespaldoConfig.UltimoRespaldoLocal;
            if (ultimo.HasValue && (DateTime.Now - ultimo.Value).TotalMinutes < 30) return;

            Cursor anterior = Cursor.Current;
            Cursor.Current = Cursors.WaitCursor;
            try
            {
                string mensaje;
                Ejecutar(out mensaje);
            }
            finally
            {
                Cursor.Current = anterior;
            }
        }
    }
}
