using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Environment;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Pone los postes de luz de cada sección de la ciudad cuando se carga; se van con ella al soltarla.
    /// Las calles salen de <see cref="RedVialCiudad"/> y las puertas de <see cref="GuiaCiudad"/>,
    /// así no hay coordenadas repetidas que se puedan desajustar del mapa.
    /// </summary>
    public static class StreetLampRuntimeSpawner
    {
        public const float SeparacionEnCalle = 14f;
        public const float SeparacionMinima = 8f;
        private const float DistanciaAEsquina = 6f;
        private const float DistanciaAPuerta = 3f;
        private const float DistanciaAFarolExistente = 7f;

        /// <summary>El sprite mide 4 casillas y su centro es el pivote: el pie queda 1,9 más abajo.</summary>
        private const float AlturaDelCentro = 1.9f;

        public static int EnsureLampsForSection(Scene escena, CiudadSecciones.SeccionInfo info)
        {
            if (!escena.IsValid() || !escena.isLoaded || info == null) return 0;

            string nombreRaiz = "PostesDeLuz_" + info.Id;
            GameObject[] raices = escena.GetRootGameObjects();
            var existentes = new List<Vector2>();
            for (int i = 0; i < raices.Length; i++)
            {
                if (raices[i].name == nombreRaiz) return 0;
                SpriteRenderer[] dibujos = raices[i].GetComponentsInChildren<SpriteRenderer>(true);
                for (int j = 0; j < dibujos.Length; j++)
                {
                    if (dibujos[j].name.IndexOf("Farol", StringComparison.OrdinalIgnoreCase) >= 0)
                        existentes.Add((Vector2)dibujos[j].transform.position + Vector2.down * AlturaDelCentro);
                }
            }

            Sprite apagado = Resources.Load<Sprite>("Decorations/street_lamp_vicuna");
            Sprite prendido = Resources.Load<Sprite>("Decorations/street_lamp_vicuna_lit");
            if (apagado == null) return 0;

            GameObject raiz = new GameObject(nombreRaiz);
            SceneManager.MoveGameObjectToScene(raiz, escena);

            Physics2D.SyncTransforms();
            List<Vector2> pies = CalcularPosicionesParaSeccion(info);
            int puestos = 0;
            for (int i = 0; i < pies.Count; i++)
            {
                if (HayCerca(pies[i], existentes, DistanciaAFarolExistente)) continue;
                if (RedVialCiudad.EstaBloqueadoPorColisionador(pies[i], 0.6f)) continue;
                CrearPoste(raiz.transform, apagado, prendido, pies[i]);
                puestos++;
            }
            return puestos;
        }

        /// <summary>Puntos de la vereda donde va el pie de cada poste, alternando de lado a lo largo de la calle.</summary>
        public static List<Vector2> CalcularPosicionesParaSeccion(CiudadSecciones.SeccionInfo info)
        {
            var pies = new List<Vector2>(32);
            if (info == null) return pies;

            RectInt r = info.Rect;
            for (int i = 0; i < RedVialCiudad.EjesVerticalesOrdenados.Count; i++)
                AgregarEnCalle(pies, r, i, true);
            for (int i = 0; i < RedVialCiudad.EjesHorizontalesOrdenados.Count; i++)
                AgregarEnCalle(pies, r, i, false);
            return pies;
        }

        private static void AgregarEnCalle(List<Vector2> pies, RectInt r, int indice, bool vertical)
        {
            float eje = vertical ? RedVialCiudad.EjesVerticalesOrdenados[indice] : RedVialCiudad.EjesHorizontalesOrdenados[indice];
            float desde = vertical ? r.yMin : r.xMin;
            float hasta = vertical ? r.yMax : r.xMax;
            int primero = Mathf.CeilToInt(desde / SeparacionEnCalle);
            int ultimo = Mathf.FloorToInt(hasta / SeparacionEnCalle);

            for (int n = primero; n <= ultimo; n++)
            {
                float lado = (n & 1) == 0 ? RedVialCiudad.DesplazamientoVereda : -RedVialCiudad.DesplazamientoVereda;
                float avance = n * SeparacionEnCalle;
                if (!RedVialCiudad.HayCalzada(vertical, indice, avance)) continue;
                Vector2 pie = vertical ? new Vector2(eje + lado, avance) : new Vector2(avance, eje + lado);

                // Mitad cerrada a la derecha y arriba: un poste del borde pertenece a una sola sección.
                if (pie.x < r.xMin || pie.x >= r.xMax || pie.y < r.yMin || pie.y >= r.yMax) continue;
                if (RedVialCiudad.EstaEnCalzada(pie) || CercaDeEsquina(pie)) continue;
                if (CercaDePuerta(pie) || HayCerca(pie, pies, SeparacionMinima)) continue;
                pies.Add(pie);
            }
        }

        private static bool HayCerca(Vector2 punto, List<Vector2> otros, float distancia)
        {
            float limite = distancia * distancia;
            for (int i = 0; i < otros.Count; i++)
                if ((otros[i] - punto).sqrMagnitude < limite) return true;
            return false;
        }

        private static bool CercaDePuerta(Vector2 punto)
        {
            IReadOnlyList<GuiaCiudad.DestinoCiudad> destinos = GuiaCiudad.Destinos;
            for (int i = 0; i < destinos.Count; i++)
            {
                if (destinos[i] != null &&
                    (destinos[i].PuertaMundo - punto).sqrMagnitude < DistanciaAPuerta * DistanciaAPuerta)
                    return true;
            }
            return false;
        }

        private static bool CercaDeEsquina(Vector2 punto)
        {
            return CercaDeEje(punto.x, RedVialCiudad.EjesVerticalesOrdenados) &&
                   CercaDeEje(punto.y, RedVialCiudad.EjesHorizontalesOrdenados);
        }

        private static bool CercaDeEje(float valor, IReadOnlyList<float> ejes)
        {
            for (int i = 0; i < ejes.Count; i++)
                if (Mathf.Abs(valor - ejes[i]) < DistanciaAEsquina) return true;
            return false;
        }

        private static void CrearPoste(Transform raiz, Sprite apagado, Sprite prendido, Vector2 pie)
        {
            GameObject poste = new GameObject("PosteDeLuz");
            poste.SetActive(false); // para que el controlador despierte con sus sprites ya puestos
            poste.transform.SetParent(raiz, false);
            poste.transform.position = new Vector3(pie.x, pie.y + AlturaDelCentro, 0f);

            SpriteRenderer dibujo = poste.AddComponent<SpriteRenderer>();
            dibujo.sprite = apagado;
            dibujo.sortingOrder = 10;

            CircleCollider2D base2D = poste.AddComponent<CircleCollider2D>();
            base2D.radius = 0.3f;
            base2D.offset = new Vector2(0f, -AlturaDelCentro + 0.2f);

            StreetLampController control = poste.AddComponent<StreetLampController>();
            control.lampOff = apagado;
            control.lampLit = prendido;
            poste.SetActive(true);
        }
    }
}
