using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Characters;
using VillaDelChef.Core;
using VillaDelChef.Environment;
using VillaDelChef.UI;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Controla el horario de apertura (06:00–22:00) del patio del Terminal de Buses:
    /// piezas/colisiones/personas "abierto" solo de 06:00 a 22:00, "cerrado" solo fuera de ese
    /// horario, "siempre" (incluido el guardia en la vereda) siempre activo, y desalojo suave
    /// del jugador hacia la vereda de Arturo Prat si estaba dentro al cerrar.
    /// </summary>
    public sealed class TerminalHorarioController : MonoBehaviour
    {
        [SerializeField] private Rect areaInterior;
        [SerializeField] private Vector2 veredaSalidaPrat = new Vector2(85.5f, -28f);
        [SerializeField] private GameObject portonCerrado;
        [SerializeField] private List<GameObject> personasInteriores = new List<GameObject>();
        [SerializeField] private List<GameObject> objetosAbierto = new List<GameObject>();
        [SerializeField] private List<GameObject> objetosCerrado = new List<GameObject>();
        [SerializeField] private GameObject guardiaExterior;

        private bool? _ultimoEstadoAbierto;

        public void Configurar(
            Rect interior,
            Vector2 salidaPrat,
            GameObject porton,
            List<GameObject> interiores,
            GameObject guardia)
        {
            var abiertos = new List<GameObject>();
            if (interiores != null) abiertos.AddRange(interiores);
            var cerrados = new List<GameObject>();
            if (porton != null) cerrados.Add(porton);
            Configurar(interior, salidaPrat, abiertos, cerrados, guardia);
        }

        public void Configurar(
            Rect interior,
            Vector2 salidaPrat,
            List<GameObject> abiertos,
            List<GameObject> cerrados,
            GameObject guardia)
        {
            areaInterior = interior;
            veredaSalidaPrat = salidaPrat;
            portonCerrado = null;
            personasInteriores = new List<GameObject>();
            objetosAbierto = abiertos ?? new List<GameObject>();
            objetosCerrado = cerrados ?? new List<GameObject>();
            guardiaExterior = guardia;
            _ultimoEstadoAbierto = null;
            bool estadoInicial = Application.isPlaying
                ? SalidasTerminal.EstaAbierto(DayPhaseSchedule.GetCurrentHour())
                : true;
            AplicarEstadoHorario(estadoInicial, false);
        }

        private void OnEnable()
        {
            GameEvents.OnClockTick -= HandleClockTick;
            GameEvents.OnClockTick += HandleClockTick;
            _ultimoEstadoAbierto = null;
            AplicarEstadoHorario(SalidasTerminal.EstaAbierto(DayPhaseSchedule.GetCurrentHour()), false);
        }

        private void OnDisable()
        {
            GameEvents.OnClockTick -= HandleClockTick;
        }

        private void HandleClockTick(int hour, int minute, string interval)
        {
            bool abierto = SalidasTerminal.EstaAbierto(hour + minute / 60f);
            AplicarEstadoHorario(abierto, true);
        }

        public void AplicarEstadoHorario(bool abierto, bool notificarSiDesaloja)
        {
            if (_ultimoEstadoAbierto.HasValue && _ultimoEstadoAbierto.Value == abierto)
                return;
            _ultimoEstadoAbierto = abierto;

            if (portonCerrado != null)
                portonCerrado.SetActive(!abierto);

            for (int i = 0; i < personasInteriores.Count; i++)
            {
                if (personasInteriores[i] != null)
                    personasInteriores[i].SetActive(abierto);
            }

            for (int i = 0; i < objetosAbierto.Count; i++)
            {
                if (objetosAbierto[i] != null)
                    objetosAbierto[i].SetActive(abierto);
            }

            for (int i = 0; i < objetosCerrado.Count; i++)
            {
                if (objetosCerrado[i] != null)
                    objetosCerrado[i].SetActive(!abierto);
            }

            if (guardiaExterior != null && !guardiaExterior.activeSelf)
                guardiaExterior.SetActive(true);

            if (!abierto && Application.isPlaying)
            {
                PlayerController player = PlayerController.Instance;
                if (player != null && areaInterior.Contains((Vector2)player.transform.position))
                {
                    player.transform.position = new Vector3(veredaSalidaPrat.x, veredaSalidaPrat.y, player.transform.position.z);
                    Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
                    if (rb != null) rb.linearVelocity = Vector2.zero;

                    if (notificarSiDesaloja)
                    {
                        if (HUDController.Instance != null)
                            HUDController.Instance.ShowNotification(SalidasTerminal.AvisoTerminalCerrado, 4f);
                        else if (FloatingTextManager.Instance != null)
                            FloatingTextManager.Instance.Show(SalidasTerminal.AvisoTerminalCerrado, player.transform.position + Vector3.up * 1.4f, Color.white);
                    }
                }
            }
        }
    }
}
