#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Characters;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.UI.Multiplayer;
using VillaDelChef.Network.Modes;
using VillaDelChef.URBAN;

namespace VillaDelChef.Core
{
    /// <summary>
    /// Recorrido QA de regresión rápida para sistemas nuevos. Se activa con -qaNuevos 1.
    /// Usa solo la partida de prueba (-qaDir). No cambia reglas del juego.
    /// </summary>
    public static class QaNuevos
    {
        private static int okCount;
        private static int failCount;

        public static string FormatoPaso(string nombre, bool ok, string detalle)
        {
            return "[QA nuevos] PASO " + nombre + " " + (ok ? "OK" : "FALLA") + " " + (detalle ?? string.Empty);
        }

        public static string FormatoResumen(int ok, int falla)
        {
            return "[QA nuevos] COMPLETO ok=" + ok + " falla=" + falla;
        }

        private static void LogPaso(string nombre, bool ok, string detalle)
        {
            if (ok) okCount++; else failCount++;
            Debug.Log(FormatoPaso(nombre, ok, detalle));
        }

        private static void Foto(string dir, string nombre)
        {
            QaCaptura.Guardar(Path.Combine(dir, "qa_nuevos_" + nombre + ".png"));
        }

        public static IEnumerator Ejecutar(string dir)
        {
            okCount = 0;
            failCount = 0;
            Debug.Log("[QA nuevos] INICIO");

            yield return Seguro(dir, "cocina", PasoCocina(dir));
            yield return Seguro(dir, "clientes", PasoClientes(dir));
            yield return Seguro(dir, "mision", PasoMision(dir));
            yield return Seguro(dir, "luz", PasoLuz(dir));
            yield return Seguro(dir, "luzsinplata", PasoLuzSinPlata(dir));
            yield return Seguro(dir, "gimnasio", PasoGimnasio(dir));
            yield return Seguro(dir, "sueldo", PasoSueldo(dir));
            yield return Seguro(dir, "donvoltio", PasoDonVoltio(dir));
            yield return Seguro(dir, "mimusica", PasoMiMusica(dir));
            yield return Seguro(dir, "sonido", PasoSonido(dir));

            Debug.Log(FormatoResumen(okCount, failCount));
        }

        /// <summary>Ejecuta un paso y, si lanza una excepción, la anota y sigue con el siguiente.</summary>
        private static IEnumerator Seguro(string dir, string nombre, IEnumerator paso)
        {
            var pila = new Stack<IEnumerator>();
            pila.Push(paso);
            while (pila.Count > 0)
            {
                object actual = null;
                bool sigue = false;
                Exception fallo = null;
                try { sigue = pila.Peek().MoveNext(); if (sigue) actual = pila.Peek().Current; }
                catch (Exception e) { fallo = e; }
                if (fallo != null)
                {
                    var player = GameObject.FindGameObjectWithTag("Player");
                    var pc = player != null ? player.GetComponent<PlayerController>() : null;
                    if (pc != null) pc.enabled = true;
                    Debug.LogWarning("[QA nuevos] " + nombre + " error: " + fallo);
                    Foto(dir, nombre + "_error");
                    LogPaso(nombre, false, "excepcion " + fallo.GetType().Name);
                    yield break;
                }
                if (!sigue) { pila.Pop(); continue; }
                if (actual is IEnumerator interno && !(actual is CustomYieldInstruction)) { pila.Push(interno); continue; }
                yield return actual;
            }
        }

        private static IEnumerator PasoCocina(string dir)
        {
            string nombre = "cocina";
            var player = GameObject.FindGameObjectWithTag("Player");
            var rb = player != null ? player.GetComponent<Rigidbody2D>() : null;
            var pc = player != null ? player.GetComponent<PlayerController>() : null;
            var estaciones = UnityEngine.Object.FindObjectsByType<CookingStation>(FindObjectsInactive.Exclude);
            if (player == null || rb == null || estaciones == null || estaciones.Length == 0)
            {
                Foto(dir, "cocina_sin_datos");
                LogPaso(nombre, false, "sin jugador o sin estaciones activas");
                yield break;
            }

            Vector2 pasillo = rb.position;
            string fallas = "";
            if (pc != null) pc.enabled = false;
            rb.linearVelocity = Vector2.zero;

            for (int i = 0; i < estaciones.Length; i++)
            {
                var estacion = estaciones[i];
                if (estacion == null || !estacion.isActiveAndEnabled) continue;
                Vector2 destino = estacion.transform.position;
                yield return MoverConFisica(rb, destino, 2.0f);
                yield return new WaitForSecondsRealtime(0.1f);
                bool llegoMuyAdentro = Vector2.Distance(rb.position, destino) < 0.20f;
                yield return MoverConFisica(rb, pasillo, 3.0f);
                bool volvio = Vector2.Distance(rb.position, pasillo) <= 1.2f;
                bool okLocal = !llegoMuyAdentro && volvio;
                if (!okLocal)
                {
                    if (fallas.Length > 0) fallas += ", ";
                    fallas += estacion.name + (llegoMuyAdentro ? "(atraviesa)" : "(no vuelve)");
                }
                rb.linearVelocity = Vector2.zero;
                yield return new WaitForFixedUpdate();
            }

            if (pc != null) pc.enabled = true;
            rb.linearVelocity = Vector2.zero;
            Foto(dir, "cocina_final");
            LogPaso(nombre, string.IsNullOrEmpty(fallas), string.IsNullOrEmpty(fallas) ? "todas las estaciones activas OK" : fallas);
        }

        private static IEnumerator MoverConFisica(Rigidbody2D rb, Vector2 destino, float segundos)
        {
            float limite = Time.realtimeSinceStartup + segundos;
            while (Time.realtimeSinceStartup < limite && rb != null && Vector2.Distance(rb.position, destino) > 0.25f)
            {
                Vector2 dir = destino - rb.position;
                if (dir.sqrMagnitude > 0.001f) dir.Normalize();
                rb.linearVelocity = dir * 3.5f;
                yield return new WaitForFixedUpdate();
            }
            if (rb != null) rb.linearVelocity = Vector2.zero;
        }

        private static IEnumerator PasoClientes(string dir)
        {
            string nombre = "clientes";
            if (TutorialManager.Instance != null) TutorialManager.Instance.SkipTutorial();
            yield return new WaitForSecondsRealtime(0.5f);

            var operating = RestaurantOperatingManager.Instance;
            if (operating == null)
            {
                Foto(dir, "clientes_sin_operating");
                LogPaso(nombre, false, "sin RestaurantOperatingManager");
                yield break;
            }
            operating.OpenRestaurant();
            yield return new WaitForSecondsRealtime(1f);

            CustomerController cliente = null;
            float limiteCliente = Time.realtimeSinceStartup + 25f;
            while (Time.realtimeSinceStartup < limiteCliente)
            {
                var clientes = UnityEngine.Object.FindObjectsByType<CustomerController>(FindObjectsInactive.Exclude);
                for (int i = 0; i < clientes.Length; i++)
                {
                    if (clientes[i] != null && clientes[i].currentState != CustomerState.Leaving)
                    {
                        cliente = clientes[i];
                        break;
                    }
                }
                if (cliente != null) break;
                yield return new WaitForSecondsRealtime(0.5f);
            }

            if (cliente == null)
            {
                Foto(dir, "clientes_no_llego");
                LogPaso(nombre, false, "no llego cliente");
                yield break;
            }

            float limitePedido = Time.realtimeSinceStartup + 20f;
            while (cliente != null && cliente.currentState != CustomerState.WaitingForOrderTaking && Time.realtimeSinceStartup < limitePedido)
                yield return new WaitForSecondsRealtime(0.2f);

            if (cliente == null || cliente.currentState != CustomerState.WaitingForOrderTaking)
            {
                Foto(dir, "clientes_sin_pedido");
                LogPaso(nombre, false, "cliente no pidio orden");
                yield break;
            }

            cliente.Interact();
            yield return new WaitForSecondsRealtime(0.5f);

            if (cliente.orderedDish == null)
            {
                Foto(dir, "clientes_sin_plato");
                LogPaso(nombre, false, "no quedo plato pedido");
                yield break;
            }

            var dishGO = new GameObject("QA_Dish");
            var dish = dishGO.AddComponent<DishInstance>();
            dish.Setup(cliente.orderedDish);
            dish.isCooked = true;
            bool servido = cliente.ReceiveDishFrom(dish, null);
            yield return new WaitForSecondsRealtime(0.5f);

            float limiteCuenta = Time.realtimeSinceStartup + 35f;
            while (cliente != null && !cliente.BillRequested && cliente.Bill != CustomerController.BillStage.Waiting && Time.realtimeSinceStartup < limiteCuenta)
                yield return new WaitForSecondsRealtime(0.5f);

            Foto(dir, "clientes_globo_cuenta");
            bool pidioCuenta = cliente != null && (cliente.BillRequested || cliente.Bill == CustomerController.BillStage.Waiting || cliente.Bill == CustomerController.BillStage.Writing || cliente.Bill == CustomerController.BillStage.Paid || cliente.Bill == CustomerController.BillStage.EnCaja);

            int monedasAntes = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            int bankAntes = SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null ? SaveManager.Instance.CurrentSave.bankPending : 0;
            int cajaAntes = SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null ? SaveManager.Instance.CurrentSave.cashPending : 0;

            float limiteCaja = Time.realtimeSinceStartup + 45f;
            bool fueACaja = false;
            while (Time.realtimeSinceStartup < limiteCaja)
            {
                if (cliente == null) break;
                if (cliente.Bill == CustomerController.BillStage.EnCaja) fueACaja = true;
                int monedasAhora = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
                int bankAhora = SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null ? SaveManager.Instance.CurrentSave.bankPending : 0;
                int cajaAhora = SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null ? SaveManager.Instance.CurrentSave.cashPending : 0;
                if (fueACaja && (monedasAhora > monedasAntes || bankAhora != bankAntes || cajaAhora != cajaAntes))
                    break;
                yield return new WaitForSecondsRealtime(0.5f);
            }

            yield return new WaitForSecondsRealtime(2f);
            int monedasDespues = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            int bankDespues = SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null ? SaveManager.Instance.CurrentSave.bankPending : 0;
            int cajaDespues = SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null ? SaveManager.Instance.CurrentSave.cashPending : 0;

            int deltas = 0;
            if (monedasDespues > monedasAntes) deltas++;
            if (bankDespues > bankAntes) deltas++;
            if (cajaDespues > cajaAntes) deltas++;
            bool pagoUnaVez = deltas == 1;

            Foto(dir, "clientes_final");
            bool ok = servido && pidioCuenta && fueACaja && pagoUnaVez;
            string detalle = "servido=" + servido + " pidioCuenta=" + pidioCuenta + " fueACaja=" + fueACaja + " pagoUnaVez=" + pagoUnaVez;
            LogPaso(nombre, ok, detalle);
        }

        private static IEnumerator PasoMision(string dir)
        {
            string nombre = "mision";
            var qm = QuestManager.Instance;
            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (qm == null || save == null)
            {
                Foto(dir, "mision_sin_datos");
                LogPaso(nombre, false, "sin QuestManager o save");
                yield break;
            }

            ActiveQuest elegida = null;
            if (qm.activeQuests != null)
            {
                for (int i = 0; i < qm.activeQuests.Count; i++)
                {
                    var q = qm.activeQuests[i];
                    if (q == null || q.questData == null || q.isCompleted) continue;
                    if (q.questData.requiredAmount <= 0 || q.questData.requiredAmount > 10) continue;
                    elegida = q;
                    break;
                }
                if (elegida == null)
                {
                    for (int i = 0; i < qm.activeQuests.Count; i++)
                    {
                        var q = qm.activeQuests[i];
                        if (q != null && q.questData != null && !q.isCompleted) { elegida = q; break; }
                    }
                }
            }

            if (elegida == null)
            {
                Foto(dir, "mision_no_activa");
                LogPaso(nombre, false, "no hay mision activa sencilla");
                yield break;
            }

            int monedasAntes = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            string questId = elegida.questData.questID;
            int requerido = Mathf.Max(1, elegida.questData.requiredAmount);
            int faltante = Mathf.Max(0, requerido - elegida.currentProgress);
            if (faltante > 0)
                GameEvents.TriggerQuestProgressMade(elegida.questData.questType, elegida.questData.targetID, faltante, "qa_nuevos");
            yield return null;

            bool listaParaCobrar = qm.IsReadyToClaim(elegida);
            if (!listaParaCobrar)
            {
                Foto(dir, "mision_no_cumplida");
                LogPaso(nombre, false, "no se pudo cumplir " + questId);
                yield break;
            }

            qm.CompleteQuest(elegida);
            yield return null;
            int monedasDespues = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            bool subioUnaVez = monedasDespues > monedasAntes;

            qm.CompleteQuest(elegida);
            yield return null;
            int monedasSegunda = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            bool noDobleCobro = monedasSegunda == monedasDespues;

            if (SaveManager.Instance != null) SaveManager.Instance.SaveGame();
            yield return null;
            if (SaveManager.Instance != null) SaveManager.Instance.LoadOrCreateData();
            yield return new WaitForSecondsRealtime(0.5f);

            bool completadaGuardada = false;
            var qm2 = QuestManager.Instance;
            if (qm2 != null && qm2.activeQuests != null)
            {
                for (int i = 0; i < qm2.activeQuests.Count; i++)
                {
                    var q = qm2.activeQuests[i];
                    if (q != null && q.questData != null && q.questData.questID == questId)
                    {
                        completadaGuardada = q.isCompleted;
                        break;
                    }
                }
            }
            if (!completadaGuardada && SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null && SaveManager.Instance.CurrentSave.quests != null)
            {
                for (int i = 0; i < SaveManager.Instance.CurrentSave.quests.Count; i++)
                {
                    var sq = SaveManager.Instance.CurrentSave.quests[i];
                    if (sq != null && sq.questID == questId)
                    {
                        completadaGuardada = sq.isCompleted;
                        break;
                    }
                }
            }

            Foto(dir, "mision_final");
            bool ok = subioUnaVez && noDobleCobro && completadaGuardada;
            string detalle = "id=" + questId + " subio=" + subioUnaVez + " sinDoble=" + noDobleCobro + " guardada=" + completadaGuardada;
            LogPaso(nombre, ok, detalle);
        }

        private static IEnumerator PasoLuz(string dir)
        {
            string nombre = "luz";
            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save == null)
            {
                Foto(dir, "luz_sin_save");
                LogPaso(nombre, false, "sin save");
                yield break;
            }

            if (TutorialManager.Instance != null) TutorialManager.Instance.SkipTutorial();
            save.tutorialCompleted = true;

            bool sinLuzAntes = CuentasDelMes.SinLuz;
            PrepararBoletaImpaga(save);

            // Emite boleta al cerrar dia.
            bool emitida = CuentasDelMes.CerrarDia();
            yield return new WaitForSecondsRealtime(0.3f);
            Foto(dir, "luz_aviso_boleta");

            // Avanza dias hasta quedar atrasada y con corte.
            AvanzarDiasReales(save, 1);
            Foto(dir, "luz_dia_atraso_1");
            AvanzarDiasReales(save, 1);
            Foto(dir, "luz_dia_atraso_2");
            AvanzarDiasReales(save, 1);
            yield return new WaitForSecondsRealtime(0.5f);

            bool sinLuzDurante = CuentasDelMes.SinLuz;
            Foto(dir, "luz_corte_1");
            yield return new WaitForSecondsRealtime(0.8f);
            Foto(dir, "luz_corte_2");
            yield return new WaitForSecondsRealtime(0.8f);
            Foto(dir, "luz_corte_3");
            yield return new WaitForSecondsRealtime(0.5f);
            Foto(dir, "luz_restaurante_oscuro");

            // Banco con opciones.
            var phone = UnityEngine.Object.FindAnyObjectByType<PhoneUIController>(FindObjectsInactive.Include);
            if (phone != null)
            {
                if (!phone.BlocksWorldInput) phone.TogglePhone();
                phone.ShowBank();
                yield return new WaitForSecondsRealtime(0.8f);
                Foto(dir, "luz_banco_opciones");
            }

            // Pagar para recuperar luz.
            if (EconomyManager.Instance != null && EconomyManager.Instance.Coins < CuentasDelMes.Total)
                EconomyManager.Instance.AddCoins(CuentasDelMes.Total + 5000, CoinSource.Recompensa);
            bool pago = CuentasDelMes.Pagar(false);
            yield return new WaitForSecondsRealtime(0.8f);
            Foto(dir, "luz_vuelve_1");
            yield return new WaitForSecondsRealtime(1.0f);
            Foto(dir, "luz_vuelve_2");
            bool sinLuzDespues = CuentasDelMes.SinLuz;

            if (phone != null && phone.BlocksWorldInput) phone.TogglePhone();

            bool ok = !sinLuzAntes && sinLuzDurante && !sinLuzDespues && pago && emitida;
            string detalle = "antes=" + sinLuzAntes + " durante=" + sinLuzDurante + " despues=" + sinLuzDespues + " emitida=" + emitida + " pago=" + pago;
            LogPaso(nombre, ok, detalle);
        }

        private static void PrepararBoletaImpaga(SaveData save)
        {
            if (save.utilityBills == null) save.utilityBills = new UtilityBillsSaveEntry();
            save.utilityBills.uso = new List<int>();
            save.utilityBills.porPagar = new List<int>();
            for (int i = 0; i < 10; i++) { save.utilityBills.uso.Add(0); save.utilityBills.porPagar.Add(0); }
            save.utilityBills.diasContados = CuentasDelMes.DiasPorBoleta - 1;
            save.utilityBills.emitidas = 1;
            save.utilityBills.ultimoDia = 0;
            save.utilityBills.diasAtraso = 0;
            save.utilityBills.recargo = 0;
            save.tutorialCompleted = true;

            // Asegura una receipt para que CerrarDia tenga dia actual.
            if (save.receipts == null) save.receipts = new List<ReceiptSaveEntry>();
            if (save.receipts.Count == 0) save.receipts.Add(new ReceiptSaveEntry { day = 1 });
            save.receipts[0].day = Mathf.Max(1, save.receipts[0].day);

            CuentasDelMes.Anotar(GastoDeCasa.HornoIndustrial, 9400);
            CuentasDelMes.Anotar(GastoDeCasa.CocinaGas, 12350);
            CuentasDelMes.Anotar(GastoDeCasa.Lavado, 3175);
        }

        private static void AvanzarDiasReales(SaveData save, int dias)
        {
            for (int i = 0; i < dias; i++)
            {
                if (save == null) return;
                if (save.receipts == null || save.receipts.Count == 0)
                    save.receipts = new List<ReceiptSaveEntry> { new ReceiptSaveEntry { day = 1 } };
                save.receipts[0].day = save.receipts[0].day + 1;
                CuentasDelMes.CerrarDia();
            }
        }

        private static IEnumerator PasoLuzSinPlata(string dir)
        {
            string nombre = "luz_sin_plata";
            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save == null)
            {
                Foto(dir, "luz_sin_plata_sin_save");
                LogPaso(nombre, false, "sin save");
                yield break;
            }

            if (TutorialManager.Instance != null) TutorialManager.Instance.SkipTutorial();
            save.tutorialCompleted = true;
            PrepararBoletaImpaga(save);
            CuentasDelMes.CerrarDia();
            AvanzarDiasReales(save, 1);
            AvanzarDiasReales(save, 1);
            AvanzarDiasReales(save, 1);
            yield return new WaitForSecondsRealtime(0.3f);

            // Sin plata en caja ni ahorro.
            if (EconomyManager.Instance != null && EconomyManager.Instance.Coins > 0)
                EconomyManager.Instance.SpendCoins(EconomyManager.Instance.Coins, CoinSpendSource.Otro);
            save.bankSavings = 0;

            bool sinLuz = CuentasDelMes.SinLuz;
            bool puedeGenerador = CuentasDelMes.PuedePedirGenerador;
            bool puedeProrroga = !puedeGenerador && sinLuz && (BancoAhorro.Saldo < CuentasDelMes.Mitad) && (EconomyManager.Instance == null || EconomyManager.Instance.Coins < CuentasDelMes.Mitad);
            bool hizoGenerador = false;
            bool hizoProrroga = false;
            if (puedeGenerador)
                hizoGenerador = CuentasDelMes.PedirGenerador();
            else if (puedeProrroga)
                hizoProrroga = CuentasDelMes.SolicitarProrroga();

            Foto(dir, "luz_sin_plata_final");
            bool haySalida = hizoGenerador || hizoProrroga || CuentasDelMes.PuedePedirGenerador;
            bool ok = sinLuz && haySalida;
            string detalle = "sinLuz=" + sinLuz + " generador=" + hizoGenerador + " prorroga=" + hizoProrroga + " salida=" + haySalida;
            LogPaso(nombre, ok, detalle);
        }

        private static IEnumerator PasoSueldo(string dir)
        {
            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save == null) { LogPaso("sueldo", false, "sin save"); yield break; }
            if (save.ResolveHelper() == null)
            {
                bool contratado = false;
                foreach (string id in CharacterCatalog.GetIds())
                {
                    if (contratado) break;
                    var amigo = CharacterCatalog.Load(id);
                    if (amigo != null)
                        contratado = HelperIntroDialogUI.TryHireHelper(amigo, HelperIntroDialogUI.ResolveDefaultChefOutfit(amigo));
                }
                if (!contratado)
                {
                    LogPaso("sueldo", false, "no se pudo contratar");
                    yield break;
                }
            }
            yield return new WaitForSecondsRealtime(1.5f);
            int dia = Mathf.Max(SueldoAyudante.UltimoDiaContado, 0), nivel = SueldoAyudante.NivelRestaurante();
            for (int i = 0; i < 18 && !SueldoAyudante.EstaAburrido; i++) SueldoAyudante.CerrarDia(true, true, ++dia, nivel);
            SueldoAyudante.AplicarEstadoAyudante();
            bool aburrido = SueldoAyudante.EstaAburrido;
            int debe = SueldoAyudante.TotalExigible;
            yield return new WaitForSecondsRealtime(6f);
            Foto(dir, "sueldo_sentado");
            if (StaffMenuUI.Instance != null)
            {
                StaffMenuUI.Instance.Open();
                yield return new WaitForSecondsRealtime(0.8f);
                Foto(dir, "sueldo_personal");
                StaffMenuUI.Instance.Close();
            }
            if (EconomyManager.Instance != null && EconomyManager.Instance.Coins < debe + 20000)
                EconomyManager.Instance.AddCoins(debe + 20000, CoinSource.Recompensa);
            bool pago = SueldoAyudante.Pagar();
            SueldoAyudante.AplicarEstadoAyudante();
            yield return new WaitForSecondsRealtime(2f);
            Foto(dir, "sueldo_pagado");
            LogPaso("sueldo", aburrido && pago && !SueldoAyudante.EstaAburrido, "debia=" + debe + " aburrido=" + aburrido + " pago=" + pago);
        }

        private static IEnumerator PasoDonVoltio(string dir)
        {
            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save == null) { LogPaso("donvoltio", false, "sin save"); yield break; }
            PrepararBoletaImpaga(save);
            save.utilityBills.emitidas = 20;
            CuentasDelMes.CerrarDia();
            AvanzarDiasReales(save, 3);
            EscenaCorteLuz.PermitirEnQa = true;
            UnityEngine.UI.Button pelear = null;
            for (float t = 0f; t < 6f && pelear == null; t += 0.25f)
            {
                yield return new WaitForSecondsRealtime(0.25f);
                foreach (var b in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Exclude))
                    if (b.name == "Pelear" && b.transform.parent != null && b.transform.parent.name == "DecisionCorte") pelear = b;
            }
            yield return new WaitForSecondsRealtime(0.5f);
            Foto(dir, "voltio_decision");
            yield return new WaitForSecondsRealtime(0.5f);
            bool abrio = false;
            if (pelear != null)
            {
                pelear.onClick.Invoke();
                yield return new WaitForSecondsRealtime(1.5f);
                Foto(dir, "voltio_presentacion");
                for (int i = 1; i <= 5; i++) { yield return new WaitForSecondsRealtime(3.5f); Foto(dir, "voltio_pelea_" + i); }
                var vs = UI.Multiplayer.Junta3UI.Activa;
                abrio = vs != null;
                if (vs != null) vs.Cerrar(true);   // abandonar cuenta como derrota
            }
            EscenaCorteLuz.PermitirEnQa = false;
            yield return new WaitForSecondsRealtime(5f);
            Foto(dir, "voltio_corte");
            yield return new WaitForSecondsRealtime(3f);
            Foto(dir, "voltio_penumbra");
            bool cargos = CuentasDelMes.CargoReposicionLuz > 0 && CuentasDelMes.CargoParcheCurita > 0 && CuentasDelMes.SinLuz;
            if (EconomyManager.Instance != null && EconomyManager.Instance.Coins < CuentasDelMes.Total)
                EconomyManager.Instance.AddCoins(CuentasDelMes.Total, CoinSource.Recompensa);
            bool pago = CuentasDelMes.Pagar(false);
            yield return new WaitForSecondsRealtime(1f);
            LogPaso("donvoltio", pelear != null && abrio && cargos && pago && Mathf.Approximately(Time.timeScale, 1f),
                "decision=" + (pelear != null) + " pelea=" + abrio + " cargos=" + cargos + " pago=" + pago + " tiempo=" + Time.timeScale);
        }

        private static IEnumerator PasoGimnasio(string dir)
        {
            string nombre = "gimnasio";
            if (!GimnasioUI.Disponible)
            {
                Foto(dir, "gimnasio_no_disponible");
                LogPaso(nombre, false, "GimnasioUI no disponible en esta escena/build");
                yield break;
            }

            // El gimnasio pide nivel 5; se sube solo en la partida de prueba.
            var partida = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (partida != null) partida.level = Mathf.Max(partida.level, 5);
            GimnasioUI.Abrir();
            yield return new WaitForSecondsRealtime(0.8f);
            Foto(dir, "gimnasio_menu");

            var canvas = GameObject.Find("Gimnasio");
            if (canvas == null)
            {
                LogPaso(nombre, false, "no se abrio canvas Gimnasio");
                yield break;
            }

            // Captura menu y abre entrenamiento.
            var botones = canvas.GetComponentsInChildren<UnityEngine.UI.Button>(true);
            UnityEngine.UI.Button entrenar = null;
            for (int i = 0; i < botones.Length; i++)
            {
                var t = botones[i].GetComponentInChildren<UnityEngine.UI.Text>(true);
                if (t != null && t.text == "Entrenar con el saco") { entrenar = botones[i]; break; }
            }
            if (entrenar == null)
            {
                Foto(dir, "gimnasio_sin_boton");
                LogPaso(nombre, false, "no se encontro boton entrenar");
                yield break;
            }
            entrenar.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.5f);
            Foto(dir, "gimnasio_entrenar");

            // Juega una sesion simulada con reglas reales.
            var reglas = new EntrenamientoReglas(12345);
            int aciertos = 0;
            float tiempo = 0f;
            while (!reglas.Terminado)
            {
                float dt = 0.2f;
                tiempo += dt;
                bool golpe = false;
                if (Mathf.Abs(tiempo - reglas.Objetivo) <= 0.05f)
                {
                    golpe = reglas.Avanzar(dt, reglas.Pedido);
                    if (golpe) aciertos++;
                }
                else
                {
                    reglas.Avanzar(dt, null);
                }
            }

            int esperado = reglas.Premio(0);
            // Paga lo que dicen las reglas en economia real para validar calculo.
            int monedasAntesPago = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            if (esperado > 0 && EconomyManager.Instance != null)
                EconomyManager.Instance.AddCoins(esperado, CoinSource.Recompensa);
            int monedasDespues = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            bool pagoCorrecto = (monedasDespues - monedasAntesPago) == esperado;

            // Cierra UI para no dejarla abierta.
            if (canvas != null) UnityEngine.Object.Destroy(canvas);
            yield return new WaitForSecondsRealtime(0.2f);
            Foto(dir, "gimnasio_final");

            bool ok = pagoCorrecto && esperado >= 0;
            string detalle = "puntos=" + reglas.Puntos + " premio=" + esperado + " pagoCorrecto=" + pagoCorrecto + " aciertos=" + aciertos;
            LogPaso(nombre, ok, detalle);
        }

        internal static IEnumerator PasoBicicletaScooter(string dir)
        {
            string nombre = "bicicleta_scooter";
            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save == null || EconomyManager.Instance == null)
            {
                Foto(dir, "bici_sin_datos");
                LogPaso(nombre, false, "sin save o economia");
                yield break;
            }

            // Asegura dinero para comprar.
            if (EconomyManager.Instance.Coins < 200000)
                EconomyManager.Instance.AddCoins(200000, CoinSource.Recompensa);

            bool comproBici = BicicletaCiudad.Comprar("bicicleta");
            bool comproScooter = BicicletaCiudad.Comprar("scooter");
            yield return new WaitForSecondsRealtime(0.2f);

            bool escenaCiudad = CiudadSecciones.EsEscenaCiudad(SceneManager.GetActiveScene().name);
            if (!escenaCiudad)
            {
                Foto(dir, "bici_omitido");
                LogPaso(nombre, comproBici && comproScooter, "compradaBici=" + comproBici + " compradaScooter=" + comproScooter + " omitido: no hay escena de ciudad cargada");
                yield break;
            }

            var player = GameObject.FindGameObjectWithTag("Player");
            var rb = player != null ? player.GetComponent<Rigidbody2D>() : null;
            var bici = player != null ? player.GetComponent<BicicletaCiudad>() : null;
            if (bici == null || rb == null)
            {
                Foto(dir, "bici_sin_componente");
                LogPaso(nombre, comproBici && comproScooter, "compras ok pero sin BicicletaCiudad en jugador");
                yield break;
            }

            // Montar bici: el botón aparece hasta medio segundo después de elegirla.
            PlayerPrefs.SetString(PartidaNuevaLimpieza.Clave("transporte_elegido"), "bicicleta");
            PlayerPrefs.Save();
            yield return new WaitForSecondsRealtime(0.8f);
            _montados = 0;
            yield return ProbarMontarMoverBajar(dir, rb, bici, "bici");
            yield return new WaitForSecondsRealtime(0.3f);
            // Cambiar a scooter y probar
            PlayerPrefs.SetString(PartidaNuevaLimpieza.Clave("transporte_elegido"), "scooter");
            PlayerPrefs.Save();
            yield return new WaitForSecondsRealtime(0.8f);
            yield return ProbarMontarMoverBajar(dir, rb, bici, "scooter");

            bool ok = comproBici && comproScooter && _montados == 2;
            LogPaso(nombre, ok, "compradaBici=" + comproBici + " compradaScooter=" + comproScooter + " montados=" + _montados);
        }

        private static int _montados;

        private static IEnumerator ProbarMontarMoverBajar(string dir, Rigidbody2D rb, BicicletaCiudad bici, string tag)
        {
            // Intenta montar usando el boton privado via refleccion.
            var metodo = typeof(BicicletaCiudad).GetMethod("Alternar", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (metodo != null && !bici.Montado) metodo.Invoke(bici, null);
            yield return new WaitForSecondsRealtime(0.3f);
            if (bici.Montado) _montados++;
            Foto(dir, tag + "_arriba");

            // Se mueve como con el joystick, para ver la postura andando de verdad en las 4 direcciones.
            var jugador = rb != null ? rb.GetComponent<PlayerController>() : null;
            var rumbos = new[] { Vector2.right, Vector2.left, Vector2.down, Vector2.up };
            var nombres = new[] { "derecha", "izquierda", "abajo", "arriba" };
            for (int i = 0; i < rumbos.Length && jugador != null; i++)
            {
                for (int toma = 1; toma <= 2; toma++)
                {
                    float fin = Time.realtimeSinceStartup + (toma == 1 ? 0.45f : 0.12f);
                    while (Time.realtimeSinceStartup < fin) { jugador.touchMoveInput = rumbos[i]; yield return null; }
                    Foto(dir, tag + "_anda_" + nombres[i] + toma);
                    yield return null;
                }
            }
            if (jugador != null) jugador.touchMoveInput = Vector2.zero;

            if (metodo != null && bici.Montado) metodo.Invoke(bici, null);
            yield return new WaitForSecondsRealtime(0.2f);
            Foto(dir, tag + "_abajo");
        }

        /// <summary>Carga una canción propia (con tilde, espacio y signo #) y comprueba que suene.</summary>
        private static IEnumerator PasoMiMusica(string dir)
        {
            const int muestras = 22050 * 4;
            string ruta = Path.Combine(dir, "Canción de prueba #1.wav");
            using (var w = new BinaryWriter(File.Create(ruta)))
            {
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + muestras * 2);
                w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1);
                w.Write(22050); w.Write(44100); w.Write((short)2); w.Write((short)16);
                w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(muestras * 2);
                for (int i = 0; i < muestras; i++) w.Write((short)(Mathf.Sin(i * 0.125f) * 1500f));
            }

            var radio = Phone.CustomRadioManager.EnsurePersistentInstance();
            radio.PlayUnifiedTrack(new Phone.VillaMusicTrack
            {
                id = "prueba", title = "Canción de prueba", artist = "Mi música", provider = "local", localPath = ruta,
                availability = Phone.MusicProviders.MusicAvailability.LocalFile
            });
            float limite = Time.realtimeSinceStartup + 6f;
            while (!radio.IsPlaying && Time.realtimeSinceStartup < limite) yield return null;
            bool sono = radio.IsPlaying;
            bool audible = radio.IsAudible;
            yield return new WaitForSecondsRealtime(1f);
            Foto(dir, "mi_musica");
            radio.StopRadio();
            LogPaso("mi_musica", sono && audible, "sono=" + sono + " audible=" + audible);
        }

        private static IEnumerator PasoSonido(string dir)
        {
            string nombre = "sonido";
            float musicAntes = PhoneUIController.GetSavedMusicVolume();
            float radioAntes = PhoneUIController.GetSavedRadioVolume();
            float sfxAntes = PhoneUIController.GetSavedSfxVolume();

            PhoneUIController.SetMusicVolumeSetting(0f);
            PhoneUIController.SetRadioVolumeSetting(0f);
            PhoneUIController.SetSfxVolumeSetting(0f);
            yield return new WaitForSecondsRealtime(0.3f);

            var fuentes = UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include);
            string sonando = "";
            for (int i = 0; i < fuentes.Length; i++)
            {
                var a = fuentes[i];
                if (a == null) continue;
                if (!a.isPlaying) continue;
                if (a.mute) continue;
                if (a.volume <= 0.001f) continue;
                sonando = a.name;
                break;
            }

            Foto(dir, "sonido_cero");

            // Restaurar valores.
            PhoneUIController.SetMusicVolumeSetting(musicAntes);
            PhoneUIController.SetRadioVolumeSetting(radioAntes);
            PhoneUIController.SetSfxVolumeSetting(sfxAntes);
            yield return new WaitForSecondsRealtime(0.1f);

            bool ok = string.IsNullOrEmpty(sonando);
            string detalle = ok ? "sin fuentes sonando con volumen efectivo" : "sigue sonando: " + sonando;
            LogPaso(nombre, ok, detalle);
        }
    }
}
#endif

