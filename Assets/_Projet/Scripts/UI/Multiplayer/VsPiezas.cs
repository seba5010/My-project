using System.Collections.Generic;
using UnityEngine;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>
    /// Dibujos de la pelea en Resources/UI/VS. Los arma Reports/Dispatch/arte/interfaz_pelea.py.
    /// Las tiras "fx_" traen sus cuadros en fila y se cortan al cargarlas.
    /// </summary>
    internal static class VsPiezas
    {
        private static readonly Dictionary<string, Sprite> Sueltas = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Sprite[]> Tiras = new Dictionary<string, Sprite[]>();

        public static void VaciarCache()
        {
            Sueltas.Clear();
            Tiras.Clear();
        }

        public static Sprite Una(string nombre)
        {
            if (!Sueltas.TryGetValue(nombre, out var s) || s == null) Sueltas[nombre] = s = Resources.Load<Sprite>("UI/VS/" + nombre);
            return s;
        }

        /// <summary>Cuadros de una animación. Devuelve una lista vacía si falta el dibujo.</summary>
        public static Sprite[] Tira(string nombre, int ancho)
        {
            if (Tiras.TryGetValue(nombre, out var tira) && (tira.Length == 0 || tira[0] != null)) return tira;
            var textura = Resources.Load<Texture2D>("UI/VS/" + nombre);
            tira = new Sprite[textura == null ? 0 : textura.width / ancho];
            for (int i = 0; i < tira.Length; i++)
                tira[i] = Sprite.Create(textura, new Rect(i * ancho, 0f, ancho, textura.height), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect);
            Tiras[nombre] = tira;
            return tira;
        }
    }
}
