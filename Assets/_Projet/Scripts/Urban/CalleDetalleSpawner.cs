using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Characters;
using VillaDelChef.Environment;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Viste las veredas y calzadas de cada sección al cargarla: árboles, postes, bancas, basureros y autos
    /// estacionados. Igual que los faroles, las calles salen de <see cref="RedVialCiudad"/> y las puertas de
    /// <see cref="GuiaCiudad"/>, y todo se va con la sección al soltarla.
    /// </summary>
    public static class CalleDetalleSpawner
    {
        public enum Clase { Arbol, Poste, Mueble, Auto, Tapa }

        public readonly struct Pieza
        {
            public readonly Clase Clase;
            public readonly string Dibujo;
            public readonly Vector2 Pie;
            public readonly bool Espejo;

            public Pieza(Clase clase, string dibujo, Vector2 pie, bool espejo = false)
            {
                Clase = clase;
                Dibujo = dibujo;
                Pie = pie;
                Espejo = espejo;
            }
        }

        public const float Tramo = StreetLampRuntimeSpawner.SeparacionEnCalle;
        public const float DistanciaAPuerta = 3f;
        public const float DistanciaAEsquina = 7f;
        public const float DistanciaAEsquinaAuto = 10f;

        private const float VeredaArbol = 3.4f;
        private const float VeredaMueble = 3.15f;

        // La plaza y el recinto del hospital tienen su propio diseño.
        private static readonly Rect[] ZonasConDisenoPropio =
        {
            new Rect(25f, 1f, 62f, 52f),
            new Rect(26f, 176f, 61f, 13f)
        };

        private static readonly string[] Arboles = { "calle_arbol_1", "calle_arbol_2", "calle_arbol_3" };
        private static readonly string[] MueblesBajos =
        {
            "city_trash_bin", "calle_grifo", "decor_planter_bougainvillea", "calle_macetero",
            "calle_reciclaje", "calle_buzon", "calle_medidor", "calle_bicicletas"
        };
        private static readonly string[] MueblesDeFrente =
        {
            "calle_banca_frente", "calle_bicicletas", "decor_planter_bougainvillea", "calle_macetero",
            "calle_quiosco", "city_trash_bin", "calle_grifo", "calle_banca_frente"
        };

        /// <summary>Piezas de la sección, siempre las mismas para el mismo mapa. No mira colisionadores.</summary>
        public static List<Pieza> CalcularPiezas(CiudadSecciones.SeccionInfo info)
        {
            var piezas = new List<Pieza>(96);
            if (info == null) return piezas;
            for (int i = 0; i < RedVialCiudad.EjesVerticalesOrdenados.Count; i++) RecorrerCalle(piezas, info.Rect, i, true);
            for (int i = 0; i < RedVialCiudad.EjesHorizontalesOrdenados.Count; i++) RecorrerCalle(piezas, info.Rect, i, false);
            return piezas;
        }

        private static void RecorrerCalle(List<Pieza> piezas, RectInt r, int calle, bool vertical)
        {
            float eje = vertical ? RedVialCiudad.EjesVerticalesOrdenados[calle] : RedVialCiudad.EjesHorizontalesOrdenados[calle];
            int primero = Mathf.FloorToInt((vertical ? r.yMin : r.xMin) / Tramo) - 1;
            int ultimo = Mathf.CeilToInt((vertical ? r.yMax : r.xMax) / Tramo);

            for (int n = primero; n <= ultimo; n++)
            {
                for (int paso = 1; paso <= 3; paso++)
                {
                    float avance = n * Tramo + paso * Tramo * 0.25f;
                    if (!RedVialCiudad.HayCalzada(vertical, calle, avance)) continue;
                    for (int lado = -1; lado <= 1; lado += 2)
                    {
                        int azar = Azar(calle, n, paso * 2 + (lado > 0 ? 1 : 0), vertical ? 7 : 13);
                        ElegirDeVereda(piezas, r, calle, vertical, eje, avance, lado, n, paso, azar);
                    }
                }

                PonerAuto(piezas, r, calle, vertical, eje, n * Tramo + Tramo * 0.4f, Azar(calle, n, 31, vertical ? 3 : 5));
                if (Azar(calle, n, 17, vertical ? 1 : 2) % 3 == 0)
                    Agregar(piezas, r, new Pieza(Clase.Tapa, "calle_tapa", Punto(vertical, eje + 1.1f, n * Tramo + 1.5f)), DistanciaAEsquina);
            }
        }

        private static void ElegirDeVereda(List<Pieza> piezas, RectInt r, int calle, bool vertical, float eje, float avance,
            int lado, int n, int paso, int azar)
        {
            // En las calles horizontales la vereda norte (lado 1) queda justo delante de las fachadas:
            // ahí solo va mobiliario bajo, para no tapar puertas ni letreros.
            bool frenteAFachadas = !vertical && lado > 0;

            if (paso == 2 && !frenteAFachadas)
            {
                if (azar % 7 == 0) return;
                string arbol = vertical ? Arboles[calle % Arboles.Length] : Arboles[2];
                if (!vertical && (n & 1) != 0) return;
                Agregar(piezas, r, new Pieza(Clase.Arbol, arbol, Punto(vertical, eje + lado * VeredaArbol, avance)), DistanciaAEsquina);
                return;
            }

            if (paso == 1 && lado < 0 && (n & 1) == 0)
            {
                Agregar(piezas, r, new Pieza(Clase.Poste, "calle_poste_luz", Punto(vertical, eje + lado * VeredaMueble, avance)), DistanciaAEsquina);
                return;
            }

            if (azar % 100 >= 45) return;
            string[] opciones = frenteAFachadas ? MueblesDeFrente : MueblesBajos;
            Agregar(piezas, r, new Pieza(Clase.Mueble, opciones[azar / 100 % opciones.Length],
                Punto(vertical, eje + lado * VeredaMueble, avance)), DistanciaAEsquina);
        }

        /// <summary>
        /// Se estaciona solo en calles de un sentido, en la pista izquierda: el tráfico usa siempre la derecha.
        /// </summary>
        private static void PonerAuto(List<Pieza> piezas, RectInt r, int calle, bool vertical, float eje, float avance, int azar)
        {
            if (azar % 100 >= 60 || !RedVialCiudad.HayCalzada(vertical, calle, avance)) return;
            int sentido = RedVialCiudad.SentidoEn(vertical, calle, avance);
            if (sentido == 0) return;

            int modelo = azar / 100 % 4 + 1;
            Pieza auto;
            if (vertical)
            {
                float x = eje - sentido * 1.5f;
                auto = new Pieza(Clase.Auto, (sentido > 0 ? "calle_auto_atras_" : "calle_auto_frente_") + modelo, new Vector2(x, avance));
            }
            else
            {
                float y = eje + (sentido > 0 ? 0.75f : -2.3f);
                auto = new Pieza(Clase.Auto, "calle_auto_lado_" + modelo, new Vector2(avance, y), sentido < 0);
            }
            Agregar(piezas, r, auto, DistanciaAEsquinaAuto);
        }

        private static Vector2 Punto(bool vertical, float cruzado, float avance) =>
            vertical ? new Vector2(cruzado, avance) : new Vector2(avance, cruzado);

        private static void Agregar(List<Pieza> piezas, RectInt r, Pieza p, float esquina)
        {
            Vector2 pie = p.Pie;
            if (pie.x < r.xMin || pie.x >= r.xMax || pie.y < r.yMin || pie.y >= r.yMax) return;
            if (CercaDeEje(pie.x, RedVialCiudad.EjesVerticalesOrdenados, esquina) &&
                CercaDeEje(pie.y, RedVialCiudad.EjesHorizontalesOrdenados, esquina)) return;

            bool enCalzada = p.Clase == Clase.Auto || p.Clase == Clase.Tapa;
            if (RedVialCiudad.EstaEnCalzada(pie) != enCalzada) return;
            if (!enCalzada)
                for (int i = 0; i < ZonasConDisenoPropio.Length; i++)
                    if (ZonasConDisenoPropio[i].Contains(pie)) return;

            if (p.Clase != Clase.Tapa)
            {
                // La copa de un árbol tapa hacia arriba: se aparta también de las puertas que quedan detrás.
                float alto = p.Clase == Clase.Arbol || p.Clase == Clase.Poste ? 5f : 0f;
                IReadOnlyList<GuiaCiudad.DestinoCiudad> destinos = GuiaCiudad.Destinos;
                for (int i = 0; i < destinos.Count; i++)
                {
                    if (destinos[i] == null) continue;
                    Vector2 d = destinos[i].PuertaMundo - pie;
                    if (Mathf.Abs(d.x) < DistanciaAPuerta && d.y > -DistanciaAPuerta && d.y < DistanciaAPuerta + alto) return;
                }
            }
            piezas.Add(p);
        }

        private static bool CercaDeEje(float valor, IReadOnlyList<float> ejes, float distancia)
        {
            for (int i = 0; i < ejes.Count; i++)
                if (Mathf.Abs(valor - ejes[i]) < distancia) return true;
            return false;
        }

        private static int Azar(int a, int b, int c, int d)
        {
            unchecked
            {
                uint h = 2166136261u;
                h = (h ^ (uint)(a + 101)) * 16777619u;
                h = (h ^ (uint)(b + 5003)) * 16777619u;
                h = (h ^ (uint)(c + 47)) * 16777619u;
                h = (h ^ (uint)(d + 211)) * 16777619u;
                h ^= h >> 13;
                h *= 1274126177u;
                h ^= h >> 16;
                return (int)(h & 0x7fffffff);
            }
        }

        public static int EnsureForSection(Scene escena, CiudadSecciones.SeccionInfo info)
        {
            if (!escena.IsValid() || !escena.isLoaded || info == null) return 0;
            string nombreRaiz = "DetalleCalle_" + info.Id;
            var evitar = new List<Vector2>();
            GameObject[] raices = escena.GetRootGameObjects();
            for (int i = 0; i < raices.Length; i++)
            {
                if (raices[i].name == nombreRaiz) return 0;
                Transform[] todos = raices[i].GetComponentsInChildren<Transform>(true);
                for (int j = 0; j < todos.Length; j++)
                {
                    string n = todos[j].name;
                    if (n.StartsWith("PasoCebra", StringComparison.Ordinal) || n.StartsWith("Paradero", StringComparison.Ordinal) ||
                        n.StartsWith("Cartel", StringComparison.Ordinal) || n.StartsWith("Flecha", StringComparison.Ordinal))
                        evitar.Add(todos[j].position);
                }
            }

            var raiz = new GameObject(nombreRaiz);
            SceneManager.MoveGameObjectToScene(raiz, escena);
            var profundidad = raiz.AddComponent<CalleDetalleProfundidad>();
            var dibujos = new Dictionary<string, Sprite>(StringComparer.Ordinal);

            Physics2D.SyncTransforms();
            List<Pieza> piezas = CalcularPiezas(info);
            int puestas = 0;
            for (int i = 0; i < piezas.Count; i++)
            {
                Pieza p = piezas[i];
                if (!dibujos.TryGetValue(p.Dibujo, out Sprite sprite))
                {
                    sprite = Resources.Load<Sprite>("Decorations/" + p.Dibujo);
                    dibujos[p.Dibujo] = sprite;
                }
                if (sprite == null || EstaCerca(p.Pie, evitar, p.Clase == Clase.Auto ? 5f : 3f)) continue;
                if (p.Clase != Clase.Tapa && RedVialCiudad.EstaBloqueadoPorColisionador(p.Pie, p.Clase == Clase.Auto ? 1f : 0.6f)) continue;
                Crear(raiz.transform, profundidad, sprite, p);
                puestas++;
            }
            return puestas;
        }

        private static bool EstaCerca(Vector2 punto, List<Vector2> otros, float distancia)
        {
            for (int i = 0; i < otros.Count; i++)
                if ((otros[i] - punto).sqrMagnitude < distancia * distancia) return true;
            return false;
        }

        private static void Crear(Transform raiz, CalleDetalleProfundidad profundidad, Sprite sprite, Pieza p)
        {
            var go = new GameObject(p.Clase + "_" + p.Dibujo);
            go.transform.SetParent(raiz, false);
            Vector2 tam = sprite.bounds.size;
            float subir = -sprite.bounds.min.y;
            go.transform.position = new Vector3(p.Pie.x, p.Pie.y + subir, -0.05f);

            var dibujo = go.AddComponent<SpriteRenderer>();
            dibujo.sprite = sprite;
            dibujo.flipX = p.Espejo;
            if (p.Clase == Clase.Tapa)
            {
                dibujo.sortingOrder = -33;
                return;
            }

            var choque = go.AddComponent<BoxCollider2D>();
            choque.size = p.Clase == Clase.Auto ? new Vector2(tam.x * 0.86f, tam.y * 0.5f)
                : p.Clase == Clase.Mueble ? new Vector2(Mathf.Max(0.4f, tam.x * 0.7f), 0.4f)
                : new Vector2(0.5f, 0.4f);
            choque.offset = new Vector2(0f, sprite.bounds.min.y + choque.size.y * 0.5f + 0.08f);
            dibujo.sortingOrder = PlayerController.GetDepthSortingOrder(p.Pie.y) + 1;
            profundidad.Agregar(dibujo, p.Pie, tam.x * 0.5f);
        }
    }
}
