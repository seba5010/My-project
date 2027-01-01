using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Network.Modes;
using VillaDelChef.Economy;
using VillaDelChef.Save;
using Accion = VillaDelChef.Network.Modes.EntrenamientoReglas.Accion;

namespace VillaDelChef.UI.Multiplayer
{
    public sealed class GimnasioUI : MonoBehaviour
    {
        private static GimnasioUI activa;
        private EntrenamientoReglas juego;
        private ControlesPelea controles;
        private Image saco;
        private Text cartel;
        private bool defensa;
        private float impacto;
        private string clave;
        private readonly Sprite[] poses = new Sprite[4];
        public static bool Disponible => Resources.Load<Sprite>("UI/VS/fondo_ring") != null &&
            Resources.Load<Sprite>("Gimnasio/saco_0") != null &&
            Resources.Load<Sprite>("Gimnasio/saco_1") != null && Resources.Load<Sprite>("Gimnasio/saco_2") != null &&
            Resources.Load<Sprite>("Gimnasio/saco_3") != null;

        public static void Abrir()
        {
            if (activa != null || !Disponible || !Core.MultijugadorAcceso.Permitido(out _)) return;
            var root = new GameObject("Gimnasio", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            root.GetComponent<Canvas>().sortingOrder = 899;
            var escala = root.GetComponent<CanvasScaler>();
            escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escala.referenceResolution = new Vector2(1920,1080);
            escala.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            activa = root.AddComponent<GimnasioUI>();
            activa.Menu();
        }

        private void Menu()
        {
            var fondo = Junta3UI.Imagen("Ring",transform,Resources.Load<Sprite>("UI/VS/fondo_ring"), Color.gray,Vector2.zero,Vector2.zero);
            fondo.raycastTarget = true;
            Junta3UI.Estirar(fondo.rectTransform);
            cartel = Junta3UI.Texto("Indicacion",transform,EscenarioPelea.NombreGimnasio + "\nPelear en el ring",
                46,Color.white,new Vector2(0,370),new Vector2(1280,220));
            cartel.gameObject.AddComponent<Outline>();
            cartel.raycastTarget = false;
            string[] niveles = {"Fácil","Normal","Difícil"};
            for (int i=0; i<3; i++)
            {
                int nivel = i;
                Boton(niveles[i],170 - 95*i, () => { if (Junta3UI.PracticarRing(nivel) != null) Salir(); });
            }
            Boton("Entrenar con el saco",-165,Entrenar);
            Boton("Salir",-280,Salir);
        }

        private void Boton(string texto,float y,UnityEngine.Events.UnityAction accion)
        {
            var b = Junta3UI.Boton(texto,transform,texto,"primary",new Vector2(0,y),new Vector2(470,82),accion);
            b.targetGraphic.raycastTarget = true;
        }

        private void Entrenar()
        {
            foreach (var b in GetComponentsInChildren<Button>()) b.gameObject.SetActive(false);
            clave = PartidaNuevaLimpieza.Clave("ring_" + (SaveManager.ExistingInstance?.CurrentSave?.currentDay ?? 1));
            for (int i=0;i<4;i++) poses[i] = Resources.Load<Sprite>("Gimnasio/saco_" + i);
            saco = Junta3UI.Imagen("Saco",transform,poses[0],Color.white,Vector2.zero,new Vector2(256,512));
            controles = new ControlesPelea((RectTransform)transform);
            controles.MostrarLineaCombos(false);
            juego = new EntrenamientoReglas(Random.Range(1,int.MaxValue));
        }

        private void Update()
        {
            if (juego == null || juego.Terminado || Time.timeScale == 0) return;
            var entrada = controles.Leer();
            controles.Tomar();
            Accion? accion = null;
            if (entrada.Puno) accion = entrada.Abajo ? Accion.Gancho : Accion.Puno;
            else if (entrada.Patada) accion = Accion.Patada;
            else if (entrada.Defensa && !defensa) accion = Accion.Defensa;
            defensa = entrada.Defensa;
            if (juego.Avanzar(Time.deltaTime,accion)) impacto = .36f;
            impacto -= Time.deltaTime;
            saco.sprite = poses[impacto <= 0 ? 0 : impacto < .16f ? 3 : juego.Combo >= 3 ? 2 : 1];
            string pedido = juego.Pedido == Accion.Gancho ? "Gancho (abajo + puño)" :
                juego.Pedido == Accion.Puno ? "Puño" : juego.Pedido.ToString();
            cartel.color = juego.ATiempo ? Color.yellow : Color.white;
            cartel.text = $"{Mathf.CeilToInt(45-juego.Tiempo)} s    {juego.Puntos} puntos    Combo {juego.Combo}\n{pedido}   " +
                (juego.ATiempo ? "¡Ahora!" : $"{Mathf.Max(0,juego.Objetivo-juego.Tiempo):0.0} s");
            if (!juego.Terminado) return;
            controles.Mostrar(false);
            int pagos = PlayerPrefs.GetInt(clave);
            int premio = juego.Premio(pagos);
            if (premio > 0 && EconomyManager.Instance != null)
            {
                PlayerPrefs.SetInt(clave,pagos+1);
                EconomyManager.Instance.AddCoins(premio,CoinSource.Recompensa);
                SaveManager.ExistingInstance?.RequestSaveSoon("gimnasio");
            }
            string record = PartidaNuevaLimpieza.Clave("ring_record");
            int mejor = Mathf.Max(PlayerPrefs.GetInt(record),juego.Puntos);
            int hoy = Mathf.Max(PlayerPrefs.GetInt(clave+"_marca"),juego.Puntos);
            PlayerPrefs.SetInt(record,mejor);
            PlayerPrefs.SetInt(clave+"_marca",hoy);
            PlayerPrefs.Save();
            cartel.text = $"{juego.Puntos} puntos    Premio {premio}\nMejor de hoy {hoy}    Récord {mejor}";
            Boton("Volver",-315,Salir);
        }

        private void Salir() { gameObject.SetActive(false); Destroy(gameObject); }
    }
}
