using System.Collections.Generic;
using UnityEngine;

namespace VillaDelChef.Economy
{
    /// <summary>Único lugar de donde salen los dibujos de monedas y billetes, y el que parte un monto en piezas.</summary>
    public static class DineroChileno
    {
        /// <summary>De mayor a menor. Desde 1.000 son billetes.</summary>
        public static readonly int[] Valores = { 20000, 10000, 5000, 1000, 500, 100, 50, 10 };

        private const string Carpeta = "UI/Dinero/";
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite Icono => Cargar("moneda_500");
        public static Sprite Pila => Cargar("monedas_pila");
        public static Sprite Bolsa => Cargar("monedas_bolsa");
        public static Sprite Fajo => Cargar("billetes_fajo");

        public static bool EsBillete(int valor) => valor >= 1000;
        public static Sprite Dibujo(int valor) => Cargar((EsBillete(valor) ? "billete_" : "moneda_") + valor);

        private static Sprite Cargar(string nombre)
        {
            if (Cache.TryGetValue(nombre, out Sprite guardado) && guardado != null) return guardado;
            Sprite sprite = Resources.Load<Sprite>(Carpeta + nombre);
            if (sprite == null) sprite = Resources.Load<Sprite>("UI/Icons/ui_icon_coin_3d"); // la moneda antigua queda de respaldo
            Cache[nombre] = sprite;
            return sprite;
        }

        /// <summary>
        /// Las piezas con que se paga un monto, de mayor a menor. Si son muchas, quedan las más grandes;
        /// si son muy pocas, cambia las grandes por sencillo para que el cobro se vea.
        /// </summary>
        public static List<int> Desglosar(int monto, int maximo = 9, int minimo = 4)
        {
            var piezas = new List<int>();
            foreach (int valor in Valores)
                for (; monto >= valor && piezas.Count < maximo; monto -= valor) piezas.Add(valor);
            for (int i = 0; piezas.Count > 0 && piezas.Count < minimo && i < piezas.Count;)
            {
                int posicion = System.Array.IndexOf(Valores, piezas[i]);
                if (posicion == Valores.Length - 1) { i++; continue; }
                int menor = Valores[posicion + 1], cuantas = piezas[i] / menor;
                if (piezas.Count - 1 + cuantas > maximo) { i++; continue; }
                piezas.RemoveAt(i);
                for (int k = 0; k < cuantas; k++) piezas.Insert(i, menor);
            }
            return piezas;
        }
    }
}
