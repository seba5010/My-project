using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace VillaDelChef.Pool
{
    [Serializable]
    public sealed class PoolRivalRecord
    {
        public string rivalId;
        public int ganadas;
        public int jugadas;
    }

    [Serializable]
    public sealed class PoolArchivoDatos
    {
        public List<PoolRivalRecord> rivales = new List<PoolRivalRecord>();
        public int ultimoDiaEntrada = -1;
        public int ultimoDiaEquipo = -1;
        public List<string> tacosComprados = new List<string>();
        public string tacoElegido = "";
        public int diaApuestasBot = -1;
        public int apuestasBotHoy = 0;
    }

    /// <summary>
    /// Persistencia atómica de partidas ganadas por rival en Application.persistentDataPath/Pool/pool.json.
    /// Tolera archivos corruptos partiendo de cero y permite cambiar la ruta en pruebas.
    /// </summary>
    public sealed class PoolRegistro
    {
        private static PoolRegistro _actual;
        public static PoolRegistro Actual
        {
            get
            {
                if (_actual == null) _actual = new PoolRegistro(RutaPorDefecto);
                return _actual;
            }
        }

        public static string RutaPorDefecto =>
            Path.Combine(Application.persistentDataPath, "Pool", "pool.json");

        public static void UsarParaPruebas(PoolRegistro instancia) => _actual = instancia;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _actual = null;

        private readonly string _rutaArchivo;
        private PoolArchivoDatos _datos;

        public string RutaArchivo => _rutaArchivo;
        public PoolArchivoDatos Datos => _datos;

        public PoolRegistro(string rutaArchivo = null)
        {
            _rutaArchivo = string.IsNullOrEmpty(rutaArchivo) ? RutaPorDefecto : rutaArchivo;
            Cargar();
        }

        public int ObtenerGanadas(string rivalId)
        {
            if (string.IsNullOrWhiteSpace(rivalId)) return 0;
            for (int i = 0; i < _datos.rivales.Count; i++)
            {
                if (string.Equals(_datos.rivales[i].rivalId, rivalId, StringComparison.OrdinalIgnoreCase))
                    return _datos.rivales[i].ganadas;
            }
            return 0;
        }

        public int ObtenerJugadas(string rivalId)
        {
            if (string.IsNullOrWhiteSpace(rivalId)) return 0;
            for (int i = 0; i < _datos.rivales.Count; i++)
            {
                if (string.Equals(_datos.rivales[i].rivalId, rivalId, StringComparison.OrdinalIgnoreCase))
                    return _datos.rivales[i].jugadas;
            }
            return 0;
        }

        public void RegistrarResultado(string rivalId, bool ganoJugador)
        {
            if (string.IsNullOrWhiteSpace(rivalId)) rivalId = "desconocido";
            PoolRivalRecord rec = null;
            for (int i = 0; i < _datos.rivales.Count; i++)
            {
                if (string.Equals(_datos.rivales[i].rivalId, rivalId, StringComparison.OrdinalIgnoreCase))
                {
                    rec = _datos.rivales[i];
                    break;
                }
            }

            if (rec == null)
            {
                rec = new PoolRivalRecord { rivalId = rivalId };
                _datos.rivales.Add(rec);
            }

            rec.jugadas++;
            if (ganoJugador) rec.ganadas++;
            Guardar();
        }

        /// <summary>
        /// Borra los pagos, tacos y apuestas de la partida anterior. El historial con los rivales se conserva.
        /// Modifica el mismo objeto de datos, así PoolCuenta y PoolApuestaBot ven el cambio.
        /// </summary>
        public void ReiniciarParaPartidaNueva()
        {
            _datos.ultimoDiaEntrada = -1;
            _datos.ultimoDiaEquipo = -1;
            _datos.tacosComprados.Clear();
            _datos.tacoElegido = "";
            _datos.diaApuestasBot = -1;
            _datos.apuestasBotHoy = 0;
            Guardar();
        }

        public void Cargar()
        {
            _datos = new PoolArchivoDatos();
            try
            {
                if (!File.Exists(_rutaArchivo)) return;
                string json = File.ReadAllText(_rutaArchivo);
                if (string.IsNullOrWhiteSpace(json)) return;
                var leido = JsonUtility.FromJson<PoolArchivoDatos>(json);
                if (leido != null)
                {
                    if (leido.rivales != null)
                    {
                        for (int i = 0; i < leido.rivales.Count; i++)
                        {
                            var r = leido.rivales[i];
                            if (r == null || string.IsNullOrWhiteSpace(r.rivalId)) continue;
                            if (r.ganadas < 0) r.ganadas = 0;
                            if (r.jugadas < 0) r.jugadas = 0;
                            _datos.rivales.Add(r);
                        }
                    }
                    _datos.ultimoDiaEntrada = leido.ultimoDiaEntrada;
                    _datos.ultimoDiaEquipo = leido.ultimoDiaEquipo;
                    _datos.tacoElegido = leido.tacoElegido ?? "";
                    _datos.diaApuestasBot = leido.diaApuestasBot;
                    _datos.apuestasBotHoy = Math.Max(0, leido.apuestasBotHoy);
                    if (leido.tacosComprados != null)
                    {
                        for (int i = 0; i < leido.tacosComprados.Count; i++)
                        {
                            string t = leido.tacosComprados[i];
                            if (!string.IsNullOrWhiteSpace(t) && !_datos.tacosComprados.Contains(t))
                                _datos.tacosComprados.Add(t);
                        }
                    }
                }
            }
            catch (Exception)
            {
                _datos = new PoolArchivoDatos();
            }
        }

        public void Guardar()
        {
            try
            {
                string dir = Path.GetDirectoryName(_rutaArchivo);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                string tmp = _rutaArchivo + ".tmp";
                string json = JsonUtility.ToJson(_datos, true);
                File.WriteAllText(tmp, json);

                if (File.Exists(_rutaArchivo))
                    File.Replace(tmp, _rutaArchivo, null);
                else
                    File.Move(tmp, _rutaArchivo);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[PoolRegistro] No se pudo guardar pool.json: " + ex.Message);
            }
        }
    }
}
