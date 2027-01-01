using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Characters;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Ordena las piezas de la calle respecto del jugador. Al norte de Chacabuco el chef usa siempre la misma
    /// capa, así que las piezas cercanas pasan a la capa de atrás cuando queda delante de ellas.
    /// Un solo componente por sección y diez revisiones por segundo.
    /// </summary>
    public sealed class CalleDetalleProfundidad : MonoBehaviour
    {
        private const int CapaDetras = 5;
        private const float Alcance = 4f;

        private readonly List<SpriteRenderer> _dibujos = new List<SpriteRenderer>(96);
        private readonly List<Vector3> _pies = new List<Vector3>(96); // x, y, medio ancho
        private float _proxima;

        public void Agregar(SpriteRenderer dibujo, Vector2 pie, float medioAncho)
        {
            if (PlayerController.GetDepthSortingOrder(pie.y) > CapaDetras + 1) return; // ahí ya ordena la altura
            _dibujos.Add(dibujo);
            _pies.Add(new Vector3(pie.x, pie.y, medioAncho));
        }

        private void Update()
        {
            if (Time.unscaledTime < _proxima) return;
            _proxima = Time.unscaledTime + 0.1f;
            PlayerController chef = PlayerController.Instance;
            if (chef == null) return;
            Vector2 p = chef.transform.position;
            for (int i = 0; i < _dibujos.Count; i++)
            {
                if (_dibujos[i] == null) continue;
                int capa = CapaPara(p, _pies[i]);
                if (_dibujos[i].sortingOrder != capa) _dibujos[i].sortingOrder = capa;
            }
        }

        public static int CapaPara(Vector2 jugador, Vector3 pieza)
        {
            float delante = pieza.y - jugador.y;
            bool tapaAlChef = delante > 0f && delante < Alcance && Mathf.Abs(jugador.x - pieza.x) < pieza.z + 1f;
            return tapaAlChef ? CapaDetras : CapaDetras + 2;
        }
    }
}
