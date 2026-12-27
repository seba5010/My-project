using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Economy;
using VillaDelChef.Network.Modes;
using VillaDelChef.Save;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>La apuesta de la partida: se descuenta al empezar y el que gana se lleva el pozo.</summary>
    public sealed partial class Junta3UI
    {
        private readonly BolsaApuesta _bolsa = new BolsaApuesta();

        private void Apostar(int monto)
        {
            if (monto <= 0) return;
            if (!_bolsa.Poner(monto)) { Debug.LogWarning("[Junta3UI] No alcanzó la plata para la apuesta"); return; }
            Guardar(); // si alguien cierra el juego a la fuerza, su apuesta ya está puesta
        }

        private void CerrarApuesta(FinApuesta fin)
        {
            if (_bolsa.Cerrar(fin, _rival.Nombre)) Guardar();
        }

        private void CerrarApuestaSegunResultado() =>
            CerrarApuesta(_vs.IsLocalWinner ? FinApuesta.Ganada : _vs.WinnerId == "Empate" ? FinApuesta.Devuelta : FinApuesta.Perdida);

        private static void Guardar()
        {
            if (SaveManager.Instance != null) SaveManager.Instance.SaveGame();
        }

        private string TextoPozo => _bolsa.Monto > 0 ? "POZO " + ChileanCurrency.Format(_bolsa.Pozo) : "";

        private void PintarApuesta(RectTransform cartel, RectTransform velo)
        {
            if (_bolsa.Monto <= 0) return;
            bool gano = _bolsa.Fin == FinApuesta.Ganada;
            string monto = ChileanCurrency.Format(_bolsa.Monto);
            string texto = gano
                ? $"¡Te llevas el pozo! +{monto}"
                : _bolsa.Fin == FinApuesta.Devuelta
                    ? (_vs != null && _vs.WinnerId == "Empate" && !_rivalSeFue
                        ? $"¡Empate! Recuperas tus {monto}"
                        : $"Se cortó la conexión: recuperas {monto}")
                    : $"Perdiste la apuesta: −{monto}";
            Texto("Apuesta", cartel, texto,
                38, gano ? Verde : Granate, new Vector2(0f, -28f), new Vector2(800f, 56f));
            if (gano) StartCoroutine(LluviaDeMonedas(velo));
        }

        private static IEnumerator LluviaDeMonedas(RectTransform padre)
        {
            const int cuantas = 26;
            BilletePapel.Ritmo = 1f;
            for (int i = 0; i < 24; i++) // los billetes caen como papel
                BilletePapel.Soltar(padre, DineroChileno.Dibujo(ArenaPelea.Billetes[i % ArenaPelea.Billetes.Length]), new Vector2(Random.Range(-930f, 930f), 640f), Vector2.down * 60f, -760f, null, Random.Range(0f, 1.4f), Random.Range(1.6f, 2.6f), Random.Range(130f, 190f));
            var monedas = new RectTransform[cuantas];
            var datos = new Vector4[cuantas]; // x, atraso, velocidad, giro
            for (int i = 0; i < cuantas; i++)
            {
                int valor = ArenaPelea.Monedas[i % ArenaPelea.Monedas.Length];
                var dibujo = DineroChileno.Dibujo(valor);
                float alto = Random.Range(60f, 100f);
                var m = Imagen("Dinero", padre, dibujo, dibujo != null ? Color.white : Color.clear, new Vector2(0f, 900f), new Vector2(alto, alto));
                m.preserveAspect = true;
                monedas[i] = m.rectTransform;
                datos[i] = new Vector4(Random.Range(-930f, 930f), Random.Range(0f, 1.6f), Random.Range(620f, 1050f), Random.Range(3f, 8f));
            }
            for (float t = 0f; t < 4f; t += Time.unscaledDeltaTime)
            {
                for (int i = 0; i < cuantas; i++)
                {
                    float vuela = Mathf.Max(0f, t - datos[i].y);
                    monedas[i].anchoredPosition = new Vector2(datos[i].x + 26f * Mathf.Sin(vuela * 3f + i), 640f - vuela * datos[i].z);
                    monedas[i].localScale = new Vector3(Mathf.Cos(vuela * datos[i].w), 1f, 1f); // gira como moneda
                }
                yield return null;
            }
            foreach (var m in monedas) if (m != null) Destroy(m.gameObject);
        }
    }
}
