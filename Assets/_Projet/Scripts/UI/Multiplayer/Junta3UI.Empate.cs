using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Economy;
using VillaDelChef.Network.Modes;
using VillaDelChef.Network.Protocol;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>
    /// Cinemática de empate, menú de decisión (quedar empatados o Ronda 4) y sincronización de votos.
    /// </summary>
    public sealed partial class Junta3UI
    {
        internal static bool EmpatePeleaForzado;
        internal static string[] GanaAsaltosQa;
        internal static EleccionEmpate VotoEmpateQa = EleccionEmpate.Desempate;

        private readonly DesempateVs.Votacion _votacionEmpate = new DesempateVs.Votacion();

        public void VotoEmpateRival(ChefVsChefTieVotePayload p)
        {
            if (p == null) return;
            if (_votacionEmpate.EnVotacion
                && _votacionEmpate.Resolucion == ResolucionEmpate.JugarRonda4
                && p.choice == (int)EleccionEmpate.Empate
                && _jugoRonda4 && !_ronda4EnMarcha && !_terminoRonda4Local && !_peleando
                && _votacionEmpate.ForzarEmpatePorTimeout())
            {
                _jugoRonda4 = false;
                _empatePorAcuerdo = true;
                return;
            }
            _votacionEmpate.RecibirVotoRival(p.choice);
        }

        private IEnumerator MostrarEmpateYDecidir()
        {
            _votacionEmpate.Iniciar();
            _jugoRonda4 = false;
            _empatePorAcuerdo = false;

            _musica?.Apagar(0.6f);
            if (_suspenso != null) _suspenso.Stop();

            // 1. Cinemática corta (~3 s): penumbra, chefs cansados frente a frente, acercamiento, billetes y ¡EMPATE!
            var cine = Vacio("CinematicaEmpate", _raiz);
            var fondoEmpateSprite = SpriteEscenario(_escenario);
            var fondoEmpateImg = Imagen("CocinaEmpate", cine, fondoEmpateSprite, fondoEmpateSprite != null ? Color.white : Color.clear, new Vector2(0f, -40f), new Vector2(3200f, 1520f));
            if (fondoEmpateSprite == null) fondoEmpateImg.enabled = false;
            var penumbra = Imagen("PenumbraEmpate", cine, null, new Color(0.05f, 0.02f, 0.03f, 0f), Vector2.zero, new Vector2(4000f, 2400f));

            var chefIzq = Junta3Chef.Crear(cine, _miPersonaje, _miTraje, Vector2.right, 440f);
            var chefDer = Junta3Chef.Crear(cine, _rival.Personaje, TrajeDeChef(_rival.Traje), Vector2.left, 440f);
            chefIzq.Transformado = chefDer.Transformado = true;
            chefIzq.Rect.anchoredPosition = new Vector2(-280f, -155f);
            chefDer.Rect.anchoredPosition = new Vector2(280f, -155f);
            chefIzq.Pose(PosePelea.Golpeado, 0f);
            chefDer.Pose(PosePelea.Golpeado, 0f);

            BilletePapel.Ritmo = 1f;
            for (int i = 0; i < 8; i++)
            {
                BilletePapel.Soltar(
                    cine,
                    DineroChileno.Dibujo(ArenaPelea.Billetes[i % ArenaPelea.Billetes.Length]),
                    new Vector2(Random.Range(-650f, 650f), Random.Range(420f, 620f)),
                    new Vector2(Random.Range(-40f, 40f), -40f),
                    Suelo + Random.Range(-40f, 20f),
                    chefIzq.transform,
                    Random.Range(0f, 0.5f),
                    0.9f,
                    115f);
            }

            yield return Animar(0.9f, t =>
            {
                if (_rivalSeFue) return;
                penumbra.color = new Color(0.05f, 0.02f, 0.03f, 0.72f * t);
                cine.localScale = Vector3.one * Mathf.Lerp(1f, 1.08f, t);
                float resp = 0.015f * Mathf.Sin(t * 14f);
                chefIzq.Rect.localScale = new Vector3(1f, 1f + resp, 1f);
                chefDer.Rect.localScale = new Vector3(-1f, 1f + resp, 1f);
                if (t > 0.55f)
                {
                    chefIzq.Pose(PosePelea.Agachado, 0f);
                    chefDer.Pose(PosePelea.Agachado, 0f);
                }
            });

            if (!_rivalSeFue)
            {
                Efecto("nocaut", 0.85f);
                StartCoroutine(Onda(cine, new Vector2(0f, 210f), 1100f));
                var banda = Imagen("BandaEmpate", cine, VsPiezas.Una("cartel_anuncio"), Color.white, new Vector2(0f, 210f), new Vector2(1380f, 240f)).rectTransform;
                var cartelEmpate = Texto("TituloEmpate", banda, "¡EMPATE!", 104, Dorado, Vector2.zero, new Vector2(1100f, 160f));
                Contorno(cartelEmpate, 6f);

                yield return Animar(0.24f, t =>
                {
                    banda.localScale = new Vector3(Mathf.Lerp(0.25f, 1f, t), Mathf.Lerp(0.1f, 1f, t * t), 1f);
                    cartelEmpate.rectTransform.localScale = Vector3.one * Mathf.Lerp(2.1f, 1f, t * t);
                });

                yield return Animar(1.85f, t =>
                {
                    if (_rivalSeFue) return;
                    cine.localScale = Vector3.one * Mathf.Lerp(1.08f, 1.13f, t);
                    chefIzq.Pose(t < 0.5f ? PosePelea.Agachado : PosePelea.Guardia, 0f);
                    chefDer.Pose(t < 0.5f ? PosePelea.Agachado : PosePelea.Guardia, 0f);
                });
            }

            if (_rivalSeFue)
            {
                Destroy(cine.gameObject);
                _abandono = true;
                yield break;
            }

            // 2. Menú de decisión con madera, pergamino y SafeArea
            var velo = Imagen("MenuEmpate", _raiz, null, new Color(0f, 0f, 0f, 0.58f), Vector2.zero, Vector2.zero);
            velo.raycastTarget = true;
            Estirar(velo.rectTransform);

            var zonaSegura = Vacio("ZonaSegura", velo.rectTransform);
            zonaSegura.gameObject.AddComponent<SafeAreaController>();

            var panel = Imagen("PanelEmpate", zonaSegura, Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice"), Color.white, Vector2.zero, new Vector2(1140f, 740f));
            if (panel.sprite != null) panel.type = Image.Type.Sliced;

            var tit = Texto("Titulo", panel.rectTransform, "¿Cómo quieren terminar?", 54, Dorado, new Vector2(0f, 292f), new Vector2(1020f, 78f));
            tit.resizeTextForBestFit = true; tit.resizeTextMinSize = 30; tit.resizeTextMaxSize = 54;
            Contorno(tit, 4f);

            var cajaMarcador = Imagen("MarcadorCaja", panel.rectTransform, Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice"), Color.white, new Vector2(0f, 204f), new Vector2(860f, 76f));
            if (cajaMarcador.sprite != null) cajaMarcador.type = Image.Type.Sliced;
            var txtMarcador = Texto("Marcador", cajaMarcador.rectTransform, TextoMarcadorEmpate(), 30, Tinta, Vector2.zero, new Vector2(820f, 60f));
            txtMarcador.resizeTextForBestFit = true; txtMarcador.resizeTextMinSize = 24; txtMarcador.resizeTextMaxSize = 30;

            var txtCuenta = Texto("Cuenta", panel.rectTransform, "15 s", 38, Dorado, new Vector2(0f, 128f), new Vector2(260f, 52f));
            Contorno(txtCuenta, 3f);

            Retrato(panel.rectTransform, -1, _miPersonaje, _miTraje, new Vector2(-280f, 22f), 160f);
            var nombreYo = Texto("NombreYo", panel.rectTransform, _miNombre, 28, Crema, new Vector2(-280f, -84f), new Vector2(360f, 40f));
            nombreYo.resizeTextForBestFit = true; nombreYo.resizeTextMinSize = 24; nombreYo.resizeTextMaxSize = 28;
            Contorno(nombreYo, 2f);
            var cajaDecYo = Imagen("CajaDecYo", panel.rectTransform, Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice"), Color.white, new Vector2(-280f, -142f), new Vector2(360f, 58f));
            if (cajaDecYo.sprite != null) cajaDecYo.type = Image.Type.Sliced;
            var decYo = Texto("DecisionYo", cajaDecYo.rectTransform, "Pensando...", 26, Tinta, Vector2.zero, new Vector2(340f, 48f));
            decYo.resizeTextForBestFit = true; decYo.resizeTextMinSize = 24; decYo.resizeTextMaxSize = 26;

            Retrato(panel.rectTransform, 1, _rival.Personaje, TrajeDeChef(_rival.Traje), new Vector2(280f, 22f), 160f);
            var nombreRival = Texto("NombreRival", panel.rectTransform, _rival.Nombre, 28, Crema, new Vector2(280f, -84f), new Vector2(360f, 40f));
            nombreRival.resizeTextForBestFit = true; nombreRival.resizeTextMinSize = 24; nombreRival.resizeTextMaxSize = 28;
            Contorno(nombreRival, 2f);
            var cajaDecRival = Imagen("CajaDecRival", panel.rectTransform, Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice"), Color.white, new Vector2(280f, -142f), new Vector2(360f, 58f));
            if (cajaDecRival.sprite != null) cajaDecRival.type = Image.Type.Sliced;
            var decRival = Texto("DecisionRival", cajaDecRival.rectTransform, "Pensando...", 26, Tinta, Vector2.zero, new Vector2(340f, 48f));
            decRival.resizeTextForBestFit = true; decRival.resizeTextMinSize = 24; decRival.resizeTextMaxSize = 26;

            Button btnEmpate = null, btnDesempate = null;
            void ElegirVoto(EleccionEmpate eleccion)
            {
                if (!_votacionEmpate.VotarLocal((int)eleccion)) return;
                Sonido(eleccion == EleccionEmpate.Desempate ? 1.15f : 0.9f);
                if (_conRival) Enviar(NetworkPacketType.ChefVsChefTieVote, new ChefVsChefTieVotePayload { choice = (int)eleccion });
                else _votacionEmpate.RecibirVotoRival((int)eleccion); // la máquina siempre acepta lo que elija el jugador
                if (btnEmpate != null) btnEmpate.interactable = false;
                if (btnDesempate != null) btnDesempate.interactable = false;
            }

            btnEmpate = Boton("BtnQuedarEmpatados", panel.rectTransform, "QUEDAR EMPATADOS", "secondary", new Vector2(-245f, -264f), new Vector2(440f, 96f), () => ElegirVoto(EleccionEmpate.Empate));
            btnDesempate = Boton("BtnDesempateFinal", panel.rectTransform, "DESEMPATE FINAL · RONDA 4", "danger", new Vector2(245f, -264f), new Vector2(460f, 96f), () => ElegirVoto(EleccionEmpate.Desempate));

            var tBtnEmp = btnEmpate.GetComponentInChildren<Text>();
            tBtnEmp.fontSize = 28; tBtnEmp.resizeTextForBestFit = true; tBtnEmp.resizeTextMinSize = 24; tBtnEmp.resizeTextMaxSize = 28;
            var tBtnDes = btnDesempate.GetComponentInChildren<Text>();
            tBtnDes.fontSize = 28; tBtnDes.resizeTextForBestFit = true; tBtnDes.resizeTextMinSize = 24; tBtnDes.resizeTextMaxSize = 28;

            btnEmpate.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = btnDesempate, selectOnLeft = btnDesempate };
            btnDesempate.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = btnEmpate, selectOnRight = btnEmpate };
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(btnDesempate.gameObject);

            var txtEstado = Texto("EstadoVotacion", panel.rectTransform, "", 28, Crema, new Vector2(0f, -196f), new Vector2(960f, 40f));
            Contorno(txtEstado, 2f);

            // Mantener el botón de salir por encima del menú
            if (_botonSalir != null)
            {
                _botonSalir.SetActive(true);
                _botonSalir.transform.SetAsLastSibling();
            }

            float quedanLocal = DesempateVs.SegundosMenu;
            float esperaRed = DesempateVs.SegundosEsperaRed;
            bool qaYaVoto = false;

            while (!_votacionEmpate.Resuelta && !_rivalSeFue)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                if (PauseMenuUI.IsPaused && !_conRival)
                {
                    yield return null;
                    continue;
                }

                esperaRed -= dt;
                if (_votacionEmpate.MiEleccion == EleccionEmpate.Ninguna)
                {
                    quedanLocal = Mathf.Max(0f, quedanLocal - dt);
                    int seg = Mathf.CeilToInt(quedanLocal);
                    txtCuenta.text = seg + " s";
                    txtCuenta.color = seg <= 5 ? new Color(1f, 0.45f, 0.35f) : Dorado;

                    if (PeleaAutomatica && !qaYaVoto && quedanLocal <= DesempateVs.SegundosMenu - 1.2f)
                    {
                        qaYaVoto = true;
                        ElegirVoto(VotoEmpateQa);
                    }
                    else if (quedanLocal <= 0f && _votacionEmpate.AgotarTiempoLocal(out int choice))
                    {
                        if (_conRival) Enviar(NetworkPacketType.ChefVsChefTieVote, new ChefVsChefTieVotePayload { choice = choice });
                        else _votacionEmpate.RecibirVotoRival(choice);
                        btnEmpate.interactable = false;
                        btnDesempate.interactable = false;
                    }
                }
                else
                {
                    txtCuenta.text = "Esperando...";
                    txtCuenta.color = Crema;
                    // Consistencia al agotar 25 s: AgotarEsperaRival fija Empatados e ignora cualquier voto
                    // tardío que cruce después (Resuelta == true), mientras enviamos Empate al rival para
                    // que, si él estaba esperando o acababa de resolver Ronda 4 justo al límite, también cierre empatado.
                    if (_conRival && esperaRed <= 0f && _votacionEmpate.AgotarEsperaRival())
                    {
                        Enviar(NetworkPacketType.ChefVsChefTieVote, new ChefVsChefTieVotePayload { choice = (int)EleccionEmpate.Empate });
                    }
                }

                decYo.text = TextoDecision(_votacionEmpate.MiEleccion);
                decRival.text = TextoDecision(_votacionEmpate.SuEleccion);
                yield return null;
            }

            if (_rivalSeFue)
            {
                Destroy(velo.gameObject);
                Destroy(cine.gameObject);
                _abandono = true;
                yield break;
            }

            decYo.text = TextoDecision(_votacionEmpate.MiEleccion);
            decRival.text = TextoDecision(_votacionEmpate.SuEleccion);

            if (_votacionEmpate.Resolucion == ResolucionEmpate.JugarRonda4)
            {
                _jugoRonda4 = true;
                txtEstado.text = "¡Habrá Ronda 4 · Desempate Final!";
                txtEstado.color = Dorado;
            }
            else
            {
                _empatePorAcuerdo = true;
                txtEstado.text = "Quedaron empatados";
                txtEstado.color = Crema;
            }

            yield return new WaitForSecondsRealtime(1.0f);

            Destroy(velo.gameObject);
            Destroy(cine.gameObject);

            if (_rivalSeFue)
            {
                _abandono = true;
                yield break;
            }

            if (_empatePorAcuerdo)
            {
                _vs.ResolverResultadoFinal(ResultadoAsalto.Empate);
                Reportar();
            }
        }

        private string TextoMarcadorEmpate()
        {
            string pozo = _bolsa.Monto > 0 ? " · " + TextoPozo : "";
            switch (_vs.Modo)
            {
                case ModoVs.SoloPelea:
                    return $"Asaltos: {_asaltosAntesRonda4Local} a {_asaltosAntesRonda4Rival}{pozo}";
                case ModoVs.SoloConecta3:
                    return $"Rondas: {_vs.RondasLocal} a {_vs.RondasRival} · Ventas parejas{pozo}";
                default:
                    return $"Rondas: {_vs.RondasLocal} a {_vs.RondasRival} · ¡Empate en la pelea!{pozo}";
            }
        }

        private static string TextoDecision(EleccionEmpate eleccion)
        {
            switch (eleccion)
            {
                case EleccionEmpate.Empate: return "Quiere empate";
                case EleccionEmpate.Desempate: return "Quiere desempate";
                default: return "Pensando...";
            }
        }
    }
}
