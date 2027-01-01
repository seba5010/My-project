using System;
using UnityEngine;

namespace VillaDelChef.ScriptableObjects
{
    /// <summary>
    /// Retrato y nombre de cada personaje, para mostrar tarjetas sin cargar sus hojas de movimiento.
    /// Si un personaje cambia de retrato o de uniforme, hay que actualizar el asset (lo avisa MemoriaEditModeTests).
    /// </summary>
    public class RetratosPersonajesSO : ScriptableObject
    {
        public const string Ruta = "Data/RetratosPersonajes";

        [Serializable]
        public class Entrada
        {
            public string id;
            public string nombre;
            public Sprite retrato;
            public bool puedeAyudar;
        }

        public Entrada[] entradas = new Entrada[0];

        public Entrada Buscar(string id)
        {
            foreach (var entrada in entradas)
                if (entrada != null && string.Equals(entrada.id, id, StringComparison.OrdinalIgnoreCase)) return entrada;
            return null;
        }
    }
}
