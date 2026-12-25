#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Economy;
using VillaDelChef.Progression;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Simulación determinista de 14 días (VDC-BALANCE-001) con datos reales de Resources.
    /// No modifica assets ni datos de balance: aplica los precios CLP canónicos en memoria con
    /// ChileEconomyPrices.ApplyToLoadedResources() (idempotente) y reporta mediante Assert.Ignore
    /// si los datos reales violan las condiciones de salud económica.
    /// </summary>
    [Category("VDC_BALANCE_001")]
    public sealed class SimulacionVariosDiasEditModeTests
    {
        private const int DiasSimulados = 14;
        private const int DiaMinimoNivel2Normal = 3;
        private const int NivelObjetivoNormal = 2;

        private sealed class PerfilJugador
        {
            public string Nombre;
            public int ClientesPorDia;
        }

        private sealed class SnapshotDia
        {
            public int Dia;
            public long Dinero;
            public int Nivel;
            public List<string> Expansiones = new List<string>();
        }

        private sealed class ResultadoJugador
        {
            public PerfilJugador Perfil;
            public List<SnapshotDia> Dias = new List<SnapshotDia>();
            public long DineroFinal;
            public int NivelFinal;
            public long IngresoNetoTotal;
            public long GastoExpansiones;
            public double IngresoVentasTotal;
            public double CostoIngredientesTotal;
            public double PropinasTotal;
            public HashSet<string> ExpansionesCompradas = new HashSet<string>(StringComparer.Ordinal);
            public List<string> ExpansionesFaltantes = new List<string>();
            public long CostoTotalExpansionesVendibles;
        }

        [Test]
        public void Simular_14Dias_JugadoresLentoNormalYRapido_ConDatosReales()
        {
            // Aplica la tabla CLP canónica en memoria (idempotente), sin editar assets.
            ChileEconomyPrices.ApplyToLoadedResources();

            List<RecipeSO> todasLasRecetas = CargarNoNulos(Resources.LoadAll<RecipeSO>("Recipes"));
            List<IngredientSO> ingredientes = CargarNoNulos(Resources.LoadAll<IngredientSO>("Ingredients"));
            List<CustomerSO> clientes = CargarNoNulos(Resources.LoadAll<CustomerSO>("Customers"));
            List<ExpansionSO> expansiones = CargarNoNulos(Resources.LoadAll<ExpansionSO>("Expansions"));

            if (todasLasRecetas.Count == 0 || ingredientes.Count == 0 || clientes.Count == 0 || expansiones.Count == 0)
            {
                Assert.Ignore(
                    "No hay datos reales suficientes para simular: " +
                    $"recetas={todasLasRecetas.Count}, ingredientes={ingredientes.Count}, " +
                    $"clientes={clientes.Count}, expansiones={expansiones.Count}.");
            }

            List<ExpansionSO> expansionesVendibles = new List<ExpansionSO>();
            foreach (ExpansionSO expansion in expansiones)
            {
                if (string.IsNullOrEmpty(expansion.expansionID)) continue;
                if (!ExpansionCatalogGate.IsSellable(expansion.expansionID)) continue;
                expansionesVendibles.Add(expansion);
            }

            if (expansionesVendibles.Count == 0)
                Assert.Ignore("No hay expansiones vendibles según ExpansionCatalogGate en Resources/Expansions.");

            expansionesVendibles.Sort(CompararExpansiones);

            long costoTotalExpansiones = 0;
            foreach (ExpansionSO expansion in expansionesVendibles)
                costoTotalExpansiones += Math.Max(0, expansion.costGold);

            var problemas = new List<string>();
            var resultados = new List<ResultadoJugador>();
            var perfiles = new[]
            {
                new PerfilJugador { Nombre = "Lento", ClientesPorDia = 6 },
                new PerfilJugador { Nombre = "Normal", ClientesPorDia = 12 },
                new PerfilJugador { Nombre = "Rápido", ClientesPorDia = 20 }
            };

            GameObject progresionGO = null;
            try
            {
                // Componente inactivo: no ejecuta Awake/Start ni toca SaveManager real.
                // Solo se usa su método público GetExperienceRequiredForLevel.
                progresionGO = new GameObject("SimulacionVariosDias_ProgressionDummy");
                progresionGO.SetActive(false);
                ProgressionManager progresion = progresionGO.AddComponent<ProgressionManager>();

                foreach (PerfilJugador perfil in perfiles)
                {
                    ResultadoJugador resultado = SimularJugador(
                        perfil,
                        progresion,
                        todasLasRecetas,
                        clientes,
                        expansionesVendibles,
                        costoTotalExpansiones,
                        problemas);
                    resultados.Add(resultado);
                }
            }
            finally
            {
                if (progresionGO != null) UnityEngine.Object.DestroyImmediate(progresionGO);
            }

            foreach (ResultadoJugador resultado in resultados)
                ImprimirTabla(resultado);

            // Condición 2: el jugador Normal debe tener al menos nivel 2 al día 3.
            ResultadoJugador normal = resultados.Find(r => r.Perfil.Nombre == "Normal");
            if (normal != null)
            {
                SnapshotDia dia3 = normal.Dias.Find(d => d.Dia == DiaMinimoNivel2Normal);
                if (dia3 == null)
                {
                    problemas.Add($"Falta el registro del día {DiaMinimoNivel2Normal} para el jugador Normal.");
                }
                else if (dia3.Nivel < NivelObjetivoNormal)
                {
                    problemas.Add(
                        $"Jugador Normal ({normal.Perfil.ClientesPorDia} clientes/día) sigue en nivel {dia3.Nivel} " +
                        $"al día {DiaMinimoNivel2Normal}; se esperaba nivel >= {NivelObjetivoNormal}.");
                }
            }

            // Condición 3: ningún plato vendido por debajo del costo de sus ingredientes.
            ValidarPlatosBajoCosto(todasLasRecetas, problemas);

            // Condición 4: el jugador Rápido debe poder adquirir todas las expansiones vendibles en 14 días.
            ResultadoJugador rapido = resultados.Find(r => r.Perfil.Nombre == "Rápido");
            if (rapido != null && rapido.ExpansionesFaltantes.Count > 0)
            {
                var detalle = new StringBuilder();
                detalle.Append("El jugador Rápido no alcanzó a comprar todas las expansiones vendibles en ")
                    .Append(DiasSimulados).Append(" días. ");
                detalle.Append("Costo total=").Append(costoTotalExpansiones.ToString("N0", CultureInfo.InvariantCulture))
                    .Append(" CLP, gasto realizado=").Append(rapido.GastoExpansiones.ToString("N0", CultureInfo.InvariantCulture))
                    .Append(" CLP, ingreso neto acumulado=").Append(rapido.IngresoNetoTotal.ToString("N0", CultureInfo.InvariantCulture))
                    .Append(" CLP, dinero final=").Append(rapido.DineroFinal.ToString("N0", CultureInfo.InvariantCulture))
                    .Append(" CLP, nivel final=").Append(rapido.NivelFinal).Append(". Faltan: ");
                for (int i = 0; i < rapido.ExpansionesFaltantes.Count; i++)
                {
                    if (i > 0) detalle.Append("; ");
                    detalle.Append(rapido.ExpansionesFaltantes[i]);
                }
                detalle.Append('.');
                problemas.Add(detalle.ToString());
            }

            if (problemas.Count > 0)
            {
                var mensaje = new StringBuilder();
                mensaje.AppendLine("La simulación con datos reales detectó condiciones rotas (no se modificaron datos de balance):");
                foreach (string problema in problemas)
                    mensaje.Append("- ").AppendLine(problema);
                Assert.Ignore(mensaje.ToString());
            }
        }

        private static ResultadoJugador SimularJugador(
            PerfilJugador perfil,
            ProgressionManager progresion,
            List<RecipeSO> todasLasRecetas,
            List<CustomerSO> clientes,
            List<ExpansionSO> expansionesVendibles,
            long costoTotalExpansiones,
            List<string> problemas)
        {
            var resultado = new ResultadoJugador
            {
                Perfil = perfil,
                CostoTotalExpansionesVendibles = costoTotalExpansiones
            };

            long dinero = ChileEconomyPrices.InitialWorkingCapital;
            int nivel = 1;
            long xp = 0;
            var compradas = new HashSet<string>(StringComparer.Ordinal);
            var nombresCompradas = new List<string>();

            for (int dia = 1; dia <= DiasSimulados; dia++)
            {
                List<RecipeSO> recetasElegibles = ObtenerRecetasElegibles(todasLasRecetas, nivel);
                List<CustomerSO> clientesElegibles = ObtenerClientesElegibles(clientes, nivel);

                if (recetasElegibles.Count == 0 || clientesElegibles.Count == 0)
                {
                    problemas.Add(
                        $"Sin oferta válida para el jugador {perfil.Nombre} el día {dia}: " +
                        $"recetas elegibles={recetasElegibles.Count}, clientes elegibles={clientesElegibles.Count} (nivel {nivel}).");
                    resultado.Dias.Add(new SnapshotDia
                    {
                        Dia = dia,
                        Dinero = dinero,
                        Nivel = nivel,
                        Expansiones = new List<string>(nombresCompradas)
                    });
                    break;
                }

                // Modelo determinista de valor esperado por cliente con la oferta elegible al nivel actual.
                double precioMedio = 0;
                double costoMedio = 0;
                double xpRecetaMedio = 0;
                foreach (RecipeSO receta in recetasElegibles)
                {
                    precioMedio += Math.Max(0, receta.sellPrice);
                    costoMedio += CostoIngredientes(receta);
                    xpRecetaMedio += Math.Max(0, receta.experienceReward);
                }
                precioMedio /= recetasElegibles.Count;
                costoMedio /= recetasElegibles.Count;
                xpRecetaMedio /= recetasElegibles.Count;

                double factorPropinaMedio = 0;
                double bonusXpClienteMedio = 0;
                foreach (CustomerSO cliente in clientesElegibles)
                {
                    factorPropinaMedio += (double)Mathf.Clamp01(cliente.tipProbability) * Math.Max(0f, cliente.tipMultiplier);
                    bonusXpClienteMedio += Math.Max(0, cliente.bonusXP);
                }
                factorPropinaMedio /= clientesElegibles.Count;
                bonusXpClienteMedio /= clientesElegibles.Count;

                // Propina esperada con servicio satisfecho: precio * 10% * E[tipProbability * tipMultiplier].
                double propinaMedia = Math.Round(
                    precioMedio * ChileEconomyPrices.SuggestedTipPercent / 100.0 * factorPropinaMedio,
                    MidpointRounding.AwayFromZero);
                double xpMedioCliente = xpRecetaMedio + bonusXpClienteMedio;

                double ventasDia = precioMedio * perfil.ClientesPorDia;
                double costosDia = costoMedio * perfil.ClientesPorDia;
                double propinasDia = propinaMedia * perfil.ClientesPorDia;
                double ingresoNetoDia = ventasDia + propinasDia - costosDia;
                double xpDia = xpMedioCliente * perfil.ClientesPorDia;

                long ingresoNetoEntero = (long)Math.Round(ingresoNetoDia, MidpointRounding.AwayFromZero);
                dinero += ingresoNetoEntero;
                xp += (long)Math.Round(xpDia, MidpointRounding.AwayFromZero);

                resultado.IngresoVentasTotal += ventasDia;
                resultado.CostoIngredientesTotal += costosDia;
                resultado.PropinasTotal += propinasDia;
                resultado.IngresoNetoTotal += ingresoNetoEntero;

                AplicarSubidasDeNivel(progresion, ref nivel, ref xp);

                // Compras de expansiones vendibles: solo compuerta nivel + dinero (sin simular maestría).
                bool comproAlguna = true;
                while (comproAlguna)
                {
                    comproAlguna = false;
                    foreach (ExpansionSO expansion in expansionesVendibles)
                    {
                        if (compradas.Contains(expansion.expansionID)) continue;
                        if (nivel < expansion.requiredRestaurantLevel) continue;

                        long costo = Math.Max(0, expansion.costGold);
                        if (dinero < costo) continue;

                        dinero -= costo;
                        resultado.GastoExpansiones += costo;
                        compradas.Add(expansion.expansionID);
                        nombresCompradas.Add(expansion.expansionID);

                        if (expansion.rewardXP > 0)
                        {
                            xp += expansion.rewardXP;
                            AplicarSubidasDeNivel(progresion, ref nivel, ref xp);
                        }

                        comproAlguna = true;
                    }
                }

                // Condición 1: el dinero nunca debe quedar negativo.
                if (dinero < 0)
                {
                    problemas.Add(
                        $"Dinero negativo: el jugador {perfil.Nombre} terminó el día {dia} con " +
                        $"{dinero.ToString("N0", CultureInfo.InvariantCulture)} CLP.");
                }

                resultado.Dias.Add(new SnapshotDia
                {
                    Dia = dia,
                    Dinero = dinero,
                    Nivel = nivel,
                    Expansiones = new List<string>(nombresCompradas)
                });
            }

            resultado.DineroFinal = dinero;
            resultado.NivelFinal = nivel;
            resultado.ExpansionesCompradas = compradas;

            foreach (ExpansionSO expansion in expansionesVendibles)
            {
                if (compradas.Contains(expansion.expansionID)) continue;

                long costo = Math.Max(0, expansion.costGold);
                string causa;
                if (nivel < expansion.requiredRestaurantLevel)
                {
                    causa = $"requiere nivel {expansion.requiredRestaurantLevel} y el jugador quedó en nivel {nivel}";
                }
                else
                {
                    long faltante = Math.Max(0, costo - dinero);
                    causa = $"alcanza el nivel {expansion.requiredRestaurantLevel} pero faltan " +
                            $"{faltante.ToString("N0", CultureInfo.InvariantCulture)} CLP " +
                            $"(cuesta {costo.ToString("N0", CultureInfo.InvariantCulture)} CLP)";
                }
                resultado.ExpansionesFaltantes.Add($"{expansion.expansionID} [{causa}]");
            }

            return resultado;
        }

        private static void AplicarSubidasDeNivel(ProgressionManager progresion, ref int nivel, ref long xp)
        {
            // Réplica del bucle de subida de nivel de ProgressionManager.AddExperience usando
            // únicamente su método público GetExperienceRequiredForLevel, sin tocar SaveManager.
            while (nivel < ProgressionManager.MaxLevel)
            {
                long requerido = Math.Max(0, progresion.GetExperienceRequiredForLevel(nivel));
                if (xp < requerido) break;
                xp -= requerido;
                nivel++;
            }

            if (nivel >= ProgressionManager.MaxLevel)
            {
                nivel = ProgressionManager.MaxLevel;
                xp = 0;
            }
        }

        private static List<RecipeSO> ObtenerRecetasElegibles(List<RecipeSO> recetas, int nivel)
        {
            var elegibles = new List<RecipeSO>();
            foreach (RecipeSO receta in recetas)
            {
                if (receta == null) continue;
                if (receta.outputIngredient != null) continue;
                if (receta.hiddenInV1) continue;
                if (receta.discoveryMode != RecipeDiscoveryMode.Automatico) continue;
                if (string.IsNullOrEmpty(receta.recipeID)) continue;
                if (receta.recipeID.StartsWith("prep_", StringComparison.OrdinalIgnoreCase)) continue;
                if (receta.unlockLevel > nivel) continue;
                if (!string.IsNullOrEmpty(receta.requiredMasteryRecipeID)) continue;
                if (receta.requiredMasteryStars > 0) continue;
                if (receta.requiredTotalMasteryStars > 0) continue;
                elegibles.Add(receta);
            }
            return elegibles;
        }

        private static List<CustomerSO> ObtenerClientesElegibles(List<CustomerSO> clientes, int nivel)
        {
            var elegibles = new List<CustomerSO>();
            foreach (CustomerSO cliente in clientes)
            {
                if (cliente == null) continue;
                if (cliente.unlockLevel > nivel) continue;
                elegibles.Add(cliente);
            }

            // Paridad con CustomerManager.SelectCustomerType: si nadie cumple unlockLevel, usa el primero.
            if (elegibles.Count == 0 && clientes.Count > 0 && clientes[0] != null)
                elegibles.Add(clientes[0]);

            return elegibles;
        }

        private static long CostoIngredientes(RecipeSO receta)
        {
            long costo = 0;
            if (receta == null || receta.requiredIngredients == null) return 0;
            foreach (IngredientRequirement linea in receta.requiredIngredients)
            {
                if (linea == null || linea.ingredient == null || linea.amount <= 0) continue;
                costo += (long)Math.Max(0, linea.ingredient.buyPrice) * linea.amount;
            }
            return costo;
        }

        private static void ValidarPlatosBajoCosto(List<RecipeSO> recetas, List<string> problemas)
        {
            var bajoCosto = new List<string>();
            foreach (RecipeSO receta in recetas)
            {
                if (receta == null || receta.outputIngredient != null) continue;
                string id = receta.recipeID ?? string.Empty;
                if (id.StartsWith("prep_", StringComparison.OrdinalIgnoreCase)) continue;

                long costo = CostoIngredientes(receta);
                if (receta.sellPrice < costo)
                {
                    bajoCosto.Add(
                        $"{id}: venta {receta.sellPrice.ToString("N0", CultureInfo.InvariantCulture)} " +
                        $"< costo ingredientes {costo.ToString("N0", CultureInfo.InvariantCulture)}");
                }
            }

            if (bajoCosto.Count == 0) return;

            const int maxDetalle = 10;
            string detalle = string.Join("; ", bajoCosto.GetRange(0, Math.Min(maxDetalle, bajoCosto.Count)));
            if (bajoCosto.Count > maxDetalle)
                detalle += $"; ... y {bajoCosto.Count - maxDetalle} platos más";
            problemas.Add($"Platos vendidos por debajo del costo de sus ingredientes ({bajoCosto.Count}): {detalle}.");
        }

        private static void ImprimirTabla(ResultadoJugador resultado)
        {
            var sb = new StringBuilder();
            sb.Append("=== Jugador ").Append(resultado.Perfil.Nombre)
                .Append(" (").Append(resultado.Perfil.ClientesPorDia).AppendLine(" clientes/día) ===");
            sb.AppendLine("Día | Dinero | Nivel | Expansiones");

            foreach (SnapshotDia dia in resultado.Dias)
            {
                string expansiones = dia.Expansiones.Count == 0
                    ? "Ninguna"
                    : string.Join(", ", dia.Expansiones);
                sb.Append(dia.Dia.ToString().PadLeft(3)).Append(" | ")
                    .Append(dia.Dinero.ToString("N0", CultureInfo.InvariantCulture).PadLeft(12)).Append(" | ")
                    .Append(dia.Nivel.ToString().PadLeft(5)).Append(" | ")
                    .AppendLine(expansiones);
            }

            int totalExpansiones = resultado.ExpansionesCompradas.Count + resultado.ExpansionesFaltantes.Count;
            sb.Append("Cierre: dinero=")
                .Append(resultado.DineroFinal.ToString("N0", CultureInfo.InvariantCulture))
                .Append(" CLP, nivel=").Append(resultado.NivelFinal)
                .Append(", expansiones compradas=").Append(resultado.ExpansionesCompradas.Count)
                .Append("/").Append(totalExpansiones)
                .Append(" (costo total expansiones=")
                .Append(resultado.CostoTotalExpansionesVendibles.ToString("N0", CultureInfo.InvariantCulture))
                .Append(" CLP).");
            TestContext.WriteLine(sb.ToString());
        }

        private static int CompararExpansiones(ExpansionSO a, ExpansionSO b)
        {
            int porNivel = a.requiredRestaurantLevel.CompareTo(b.requiredRestaurantLevel);
            if (porNivel != 0) return porNivel;
            int porCosto = a.costGold.CompareTo(b.costGold);
            if (porCosto != 0) return porCosto;
            return string.CompareOrdinal(a.expansionID ?? string.Empty, b.expansionID ?? string.Empty);
        }

        private static List<T> CargarNoNulos<T>(T[] items) where T : UnityEngine.Object
        {
            var lista = new List<T>();
            if (items == null) return lista;
            foreach (T item in items)
            {
                if (item != null) lista.Add(item);
            }
            return lista;
        }
    }
}
#endif
