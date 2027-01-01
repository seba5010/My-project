using System.Collections.Generic;
using UnityEngine;

namespace VillaDelChef.UI
{
    public enum IdControl { Joystick, Accion, Pad, Puno, Patada, Defensa, Salto }

    /// <summary>Lo que la persona eligió para un control. La posición es el centro, como fracción del área segura.</summary>
    public struct AjusteControl
    {
        public bool Movido;
        public Vector2 Fraccion;
        public float Escala;
        public float Alfa;
    }

    /// <summary>
    /// Tamaño, lugar y transparencia de los controles táctiles. Se guarda en PlayerPrefs (nunca en la partida) y sirve
    /// en cualquier pantalla porque la posición es una fracción del área segura.
    /// </summary>
    public static class DisposicionControles
    {
        public const float EscalaMinima = 0.6f, EscalaMaxima = 2f;
        public const float AlfaMinima = 0.3f, AlfaMaxima = 1f;
        public const float AlfaDeFabrica = 0.85f;
        public const float Chico = 0.8f, Normal = 1f, Grande = 1.3f;
        public const float Margen = 10f;
        /// <summary>Dos controles no pueden taparse más que esto.</summary>
        public const float SolapeMaximo = 1f / 3f;

        private const string Prefijo = "Controles_";
        private const string ClaveMigrado = Prefijo + "Migrado";
        public const string ClaveZurdo = Prefijo + "Zurdo";

        public static readonly IdControl[] DelRestaurante = { IdControl.Joystick, IdControl.Accion };
        public static readonly IdControl[] DeLaPelea = { IdControl.Pad, IdControl.Puno, IdControl.Patada, IdControl.Defensa, IdControl.Salto };

        /// <summary>Sube con cada cambio guardado, para que los controles ya creados se vuelvan a acomodar.</summary>
        public static int Version { get; private set; }

        public static string Nombre(IdControl id)
        {
            switch (id)
            {
                case IdControl.Joystick: return "Joystick";
                case IdControl.Accion: return "Acción";
                case IdControl.Pad: return "Pad";
                case IdControl.Puno: return "Puño";
                case IdControl.Patada: return "Patada";
                case IdControl.Defensa: return "Defensa";
                default: return "Salto";
            }
        }

        /// <summary>Los botones de la pelea vienen sólidos; el joystick y la acción, un poco transparentes.</summary>
        public static AjusteControl DeFabrica(IdControl id) => new AjusteControl
            { Escala = Normal, Alfa = id == IdControl.Joystick || id == IdControl.Accion ? AlfaDeFabrica : AlfaMaxima };

        /// <summary>Medida al 100 %. En el restaurante depende del alto de la pantalla (el lado corto).</summary>
        public static float TamanoBase(IdControl id, Vector2 area)
        {
            float lado = Mathf.Min(area.x, area.y);
            switch (id)
            {
                case IdControl.Joystick: return Mathf.Clamp(lado * 0.27f, 128f, 300f);
                case IdControl.Accion: return Mathf.Clamp(lado * 0.18f, 80f, 200f);
                case IdControl.Pad: return 310f;
                case IdControl.Puno:
                case IdControl.Patada: return 190f;
                default: return 165f;
            }
        }

        /// <summary>Centro de fábrica, desde la esquina inferior izquierda del área.</summary>
        public static Vector2 CentroDeFabrica(IdControl id, Vector2 area, float tamano)
        {
            float mitad = tamano * 0.5f;
            switch (id)
            {
                case IdControl.Joystick: return new Vector2(36f + mitad, 36f + mitad);
                case IdControl.Accion: return new Vector2(area.x - 40f - mitad, SobreElTelefono + mitad);
                case IdControl.Pad: return new Vector2(230f, 215f);
                case IdControl.Puno: return new Vector2(area.x - 405f, 180f);
                case IdControl.Patada: return new Vector2(area.x - 200f, 270f);
                case IdControl.Defensa: return new Vector2(area.x - 400f, 380f);
                default: return new Vector2(area.x - 190f, 88f);
            }
        }

        private static float SobreElTelefono => PhoneUIController.TabBottom + PhoneUIController.TabHeight + 12f;

        public static Vector2 Fraccion(Vector2 posicion, Vector2 area) =>
            new Vector2(area.x > 0f ? Mathf.Clamp01(posicion.x / area.x) : 0f, area.y > 0f ? Mathf.Clamp01(posicion.y / area.y) : 0f);

        public static Vector2 Posicion(Vector2 fraccion, Vector2 area) => Vector2.Scale(fraccion, area);

        /// <summary>Deja el control entero dentro del área.</summary>
        public static Vector2 Limitar(Vector2 centro, float tamano, Vector2 area)
        {
            float borde = tamano * 0.5f + Margen;
            return new Vector2(Mathf.Clamp(centro.x, borde, Mathf.Max(borde, area.x - borde)),
                Mathf.Clamp(centro.y, borde, Mathf.Max(borde, area.y - borde)));
        }

        /// <summary>Lugar y medida finales de un control en un área.</summary>
        public static Rect Resolver(IdControl id, AjusteControl ajuste, Vector2 area)
        {
            float tamano = TamanoBase(id, area) * Mathf.Clamp(ajuste.Escala, EscalaMinima, EscalaMaxima);
            tamano = Mathf.Min(tamano, Mathf.Max(1f, Mathf.Min(area.x, area.y) - Margen * 2f));
            Vector2 centro = ajuste.Movido ? Posicion(ajuste.Fraccion, area) : CentroDeFabrica(id, area, tamano);
            centro = Limitar(centro, tamano, area);
            return new Rect(centro - Vector2.one * (tamano * 0.5f), Vector2.one * tamano);
        }

        /// <summary>Pasa un control al otro lado de la pantalla. Aplicarlo dos veces lo devuelve a su lugar.</summary>
        public static AjusteControl Espejo(IdControl id, AjusteControl ajuste, Vector2 area)
        {
            Rect actual = Resolver(id, ajuste, area);
            var centro = new Vector2(area.x - actual.center.x, actual.center.y);
            float mitad = actual.width * 0.5f;
            Vector2 fabrica = Limitar(CentroDeFabrica(id, area, actual.width), actual.width, area);
            bool delRestaurante = id == IdControl.Joystick || id == IdControl.Accion;
            bool subido = delRestaurante && Mathf.Abs(centro.y - (SobreElTelefono + mitad)) < 1f;
            if (Mathf.Abs(centro.x - fabrica.x) < 1f && (Mathf.Abs(centro.y - fabrica.y) < 1f || subido))
            {
                ajuste.Movido = false;
                return ajuste;
            }
            // La esquina inferior derecha es del teléfono: el control sube por encima.
            var telefono = new Rect(area.x - 24f - PhoneUIController.TabWidth, PhoneUIController.TabBottom,
                PhoneUIController.TabWidth, PhoneUIController.TabHeight);
            if (delRestaurante && telefono.Overlaps(new Rect(centro - Vector2.one * mitad, actual.size)))
                centro.y = SobreElTelefono + mitad;
            ajuste.Movido = true;
            ajuste.Fraccion = Fraccion(centro, area);
            return ajuste;
        }

        /// <summary>Parte del control más chico que queda tapada (0 a 1).</summary>
        public static float Solape(Rect a, Rect b)
        {
            float ancho = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            float alto = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            float menor = Mathf.Min(a.width * a.height, b.width * b.height);
            return ancho <= 0f || alto <= 0f || menor <= 0f ? 0f : ancho * alto / menor;
        }

        /// <summary>Primer par de controles que se tapan demasiado.</summary>
        public static bool SeTapan(IReadOnlyDictionary<IdControl, AjusteControl> ajustes, IdControl[] grupo, Vector2 area,
            out IdControl uno, out IdControl otro)
        {
            for (int i = 0; i < grupo.Length; i++)
                for (int j = i + 1; j < grupo.Length; j++)
                    if (Solape(Resolver(grupo[i], ajustes[grupo[i]], area), Resolver(grupo[j], ajustes[grupo[j]], area)) > SolapeMaximo)
                    {
                        uno = grupo[i];
                        otro = grupo[j];
                        return true;
                    }
            uno = otro = grupo[0];
            return false;
        }

        public static int Porcentaje(float valor) => Mathf.RoundToInt(valor * 100f);

        // ------------------------------------------------------------- guardado

        private static string Clave(IdControl id, string dato) => Prefijo + id + "_" + dato;

        public static AjusteControl Leer(IdControl id)
        {
            var ajuste = DeFabrica(id);
            ajuste.Escala = Mathf.Clamp(PlayerPrefs.GetFloat(Clave(id, "e"), Normal), EscalaMinima, EscalaMaxima);
            // 0.2: el ajuste antiguo del pad dejaba bajar hasta ahí.
            ajuste.Alfa = Mathf.Clamp(PlayerPrefs.GetFloat(Clave(id, "a"), ajuste.Alfa), 0.2f, AlfaMaxima);
            ajuste.Movido = PlayerPrefs.HasKey(Clave(id, "x"));
            if (ajuste.Movido)
                ajuste.Fraccion = new Vector2(PlayerPrefs.GetFloat(Clave(id, "x")), PlayerPrefs.GetFloat(Clave(id, "y")));
            return ajuste;
        }

        public static void Guardar(IdControl id, AjusteControl ajuste)
        {
            PlayerPrefs.SetFloat(Clave(id, "e"), ajuste.Escala);
            PlayerPrefs.SetFloat(Clave(id, "a"), ajuste.Alfa);
            if (ajuste.Movido)
            {
                PlayerPrefs.SetFloat(Clave(id, "x"), ajuste.Fraccion.x);
                PlayerPrefs.SetFloat(Clave(id, "y"), ajuste.Fraccion.y);
            }
            else
            {
                PlayerPrefs.DeleteKey(Clave(id, "x"));
                PlayerPrefs.DeleteKey(Clave(id, "y"));
            }
            Version++;
        }

        /// <summary>Borra todo lo guardado por este menú (para las pruebas).</summary>
        public static void Borrar()
        {
            foreach (IdControl id in System.Enum.GetValues(typeof(IdControl)))
                foreach (string dato in new[] { "x", "y", "e", "a" }) PlayerPrefs.DeleteKey(Clave(id, dato));
            PlayerPrefs.DeleteKey(ClaveMigrado);
            PlayerPrefs.DeleteKey(ClaveZurdo);
            Version++;
        }

        /// <summary>Trae una sola vez lo que se había guardado con el pad antiguo (claves TouchPad_*).</summary>
        public static void Migrar(Vector2 area)
        {
            if (PlayerPrefs.GetInt(ClaveMigrado, 0) == 1 || area.x <= 0f || area.y <= 0f) return;
            if (PlayerPrefs.HasKey("TouchPad_Opacity"))
            {
                float alfa = PlayerPrefs.GetFloat("TouchPad_Opacity");
                foreach (IdControl id in DelRestaurante)
                {
                    var ajuste = Leer(id);
                    ajuste.Alfa = Mathf.Clamp(alfa, 0.2f, AlfaMaxima);
                    Guardar(id, ajuste);
                }
            }
            if (PlayerPrefs.HasKey("TouchPad_PosX"))
            {
                var vieja = new Vector2(PlayerPrefs.GetFloat("TouchPad_PosX", 36f), PlayerPrefs.GetFloat("TouchPad_PosY", 36f));
                // (36,36) era la de fábrica: esa persona no lo había movido.
                if (Vector2.Distance(vieja, new Vector2(36f, 36f)) > 1f)
                {
                    var ajuste = Leer(IdControl.Joystick);
                    ajuste.Movido = true;
                    ajuste.Fraccion = Fraccion(vieja + Vector2.one * 64f, area); // el pad antiguo medía 128
                    Guardar(IdControl.Joystick, ajuste);
                }
            }
            PlayerPrefs.SetInt(ClaveMigrado, 1);
            PlayerPrefs.Save();
        }
    }
}
