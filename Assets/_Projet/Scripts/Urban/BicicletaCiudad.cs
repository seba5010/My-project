using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Economy;
using VillaDelChef.Save;
using VillaDelChef.UI;
using VillaDelChef.UI.Multiplayer;

namespace VillaDelChef.URBAN
{
    public sealed class BicicletaCiudad : MonoBehaviour
    {
        private string tipo;
        private Button boton;
        private SpriteRenderer dibujo, chef;
        private PlayerController jugador;
        private readonly Sprite[] cuadros = new Sprite[8];
        private float consultar;
        private readonly HashSet<Collider2D> puertas = new HashSet<Collider2D>();
        public bool Montado { get; private set; }
        /// <summary>En el scooter se va de pie y quieto sobre la tabla: las piernas no caminan.</summary>
        public bool VaDePie => Montado && tipo == "scooter";
        public float Factor => Montado ? Multiplicador(tipo) : 1f;
        public static float Multiplicador(string id) => id == "bicicleta" ? 1.7f : id == "scooter" ? 2.3f : 1f;
        public static int Precio(string id) => id == "bicicleta" ? 40000 : id == "scooter" ? 120000 : 0;
        // La tabla del scooter queda justo bajo los pies; en la bici el chef va más arriba, en el asiento.
        public static float AlturaDibujo(string id) => id == "scooter" ? .49f : .29f;
        private static string Clave(string id) => PartidaNuevaLimpieza.Clave("transporte_" + id);
        public static bool Comprado(string id) => Precio(id) > 0 && PlayerPrefs.GetInt(Clave(id)) == 1;
        private static Sprite Cargar(string id,int i) => Resources.Load<Sprite>("Vehiculos/" + id + "_" +
            (i < 4 ? "lado_" + i : i < 6 ? "frente_" + (i-4) : "atras_" + (i-6)));
        public static bool Disponible(string id)
        {
            if (Precio(id) == 0) return false;
            for (int i=0;i<8;i++) if (Cargar(id,i) == null) return false;
            return true;
        }
        public static bool Comprar(string id)
        {
            if (!Disponible(id) || !Core.CityAccessConfig.IsCityAccessAllowed(out _)) return false;
            if (!Comprado(id))
            {
                if (EconomyManager.Instance == null || !EconomyManager.Instance.SpendCoins(Precio(id),CoinSpendSource.Compra)) return false;
                PlayerPrefs.SetInt(Clave(id),1);
                SaveManager.ExistingInstance?.RequestSaveSoon("transporte");
            }
            PlayerPrefs.SetString(Clave("elegido"),id);
            PlayerPrefs.Save();
            return true;
        }

        private void Preparar()
        {
            jugador = GetComponent<PlayerController>();
            chef = GetComponentInChildren<SpriteRenderer>();
            dibujo = new GameObject("Vehiculo").AddComponent<SpriteRenderer>();
            dibujo.transform.SetParent(transform,false);
            dibujo.enabled = false;
            var root = new GameObject("SubirBajar",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            root.transform.SetParent(transform,false);
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            root.GetComponent<Canvas>().sortingOrder = 48;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280,720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            boton = Junta3UI.Boton("Montar",root.transform,"Subir","primary",Vector2.zero,new Vector2(232,60),Alternar);
            boton.targetGraphic.raycastTarget = true;
            var rt = (RectTransform)boton.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(.5f,0);
            rt.anchoredPosition = new Vector2(0,58);
        }

        private void Alternar()
        {
            if (boton == null || puertas.Count > 0 || UIInputFocusGuard.BlocksWorldMovementAndCamera) return;
            Montado = !Montado;
            Rotular();
            dibujo.enabled = Montado;
        }
        private void Bajar()
        {
            Montado = false;
            if (dibujo != null) dibujo.enabled = false;
            Rotular();
        }
        // El botón se esconde bajo techo y con menús abiertos: hay que buscar el texto también estando oculto.
        private void Rotular()
        {
            var texto = boton != null ? boton.GetComponentInChildren<Text>(true) : null;
            if (texto != null) texto.text = Montado ? "Bajar" : "Subir";
        }
        private static bool EsPuerta(Collider2D c) => c.GetComponentInParent<NPC.ShopDoorTrigger>() != null ||
            c.GetComponentInParent<NPC.RestaurantDoorTrigger>() != null || c.GetComponentInParent<NPC.ShopDoorFrente>() != null;
        private void OnTriggerEnter2D(Collider2D c) { if (EsPuerta(c)) { puertas.Add(c); Bajar(); } }
        private void OnTriggerExit2D(Collider2D c) { if (EsPuerta(c)) puertas.Remove(c); }
        private void OnDisable() { Bajar(); puertas.Clear(); }
        private void LateUpdate()
        {
            if (Time.unscaledTime >= consultar)
            {
                consultar = Time.unscaledTime + .5f;
                string actual = PlayerPrefs.GetString(Clave("elegido"), "");
                if (actual != tipo)
                {
                    Bajar();
                    tipo = Comprado(actual) && Disponible(actual) ? actual : "";
                    if (tipo != "")
                    {
                        if (boton == null) Preparar();
                        for (int i=0;i<8;i++) cuadros[i] = Cargar(tipo,i);
                    }
                }
            }
            if (boton == null) return;
            bool calle = CiudadSecciones.EsEscenaCiudad(gameObject.scene.name);
            if (!calle && Montado) Bajar();
            if (puertas.Count > 0) puertas.RemoveWhere(c => c == null || !c.enabled || !c.gameObject.activeInHierarchy);
            bool disponible = calle && puertas.Count == 0 && tipo != "" && !UIInputFocusGuard.BlocksWorldMovementAndCamera && !ViajeCiudad.ViajeEnCurso && !NPC.ShopTransitionManager.IsTransitioning;
            boton.gameObject.SetActive(disponible);
#if ENABLE_INPUT_SYSTEM
            if (disponible && (UnityEngine.InputSystem.Keyboard.current?.bKey.wasPressedThisFrame == true ||
                UnityEngine.InputSystem.Gamepad.current?.leftStickButton.wasPressedThisFrame == true)) Alternar();
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (disponible && Input.GetKeyDown(KeyCode.B)) Alternar();
#endif
            if (!Montado || chef == null) return;
            Vector2 cara = jugador.FacingDirection;
            bool lateral = Mathf.Abs(cara.x) > Mathf.Abs(cara.y);
            int fase = jugador.IsMoving ? (int)(Time.time * 12f) : 0;
            dibujo.sprite = cuadros[lateral ? fase%4 : (cara.y > 0 ? 6 : 4) + fase%2];
            dibujo.flipX = lateral && cara.x < 0;
            dibujo.sortingLayerID = chef.sortingLayerID;
            dibujo.sortingOrder = chef.sortingOrder + (lateral || cara.y < 0 ? 1 : -1);
            dibujo.transform.localScale = Vector3.one * (.17f / Mathf.Max(.001f, Mathf.Abs(transform.lossyScale.x)));
            dibujo.transform.position = new Vector3(chef.bounds.center.x,chef.bounds.min.y+AlturaDibujo(tipo),transform.position.z);
        }
    }
}
