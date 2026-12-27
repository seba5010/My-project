using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Discovery
{
    /// <summary>
    /// Resultado de comparar una mezcla ofrecida contra una receta experimental objetivo.
    /// </summary>
    public sealed class ResultadoComparacion
    {
        public RecipeSO receta;
        public readonly List<IngredientSO> ingredientesQueSiVan = new List<IngredientSO>();
        public readonly List<IngredientSO> ingredientesQueNoVan = new List<IngredientSO>();
        public int faltantesDistintos;
        public bool cantidadesDeAcertadosBien;
        public bool tecnicaCorrecta;

        public bool EsMezclaExacta =>
            receta != null &&
            ingredientesQueSiVan.Count > 0 &&
            ingredientesQueNoVan.Count == 0 &&
            faltantesDistintos == 0 &&
            cantidadesDeAcertadosBien;

        public bool EsDescubrimientoExacto => EsMezclaExacta && tecnicaCorrecta;
    }

    /// <summary>
    /// Lógica pura (sin MonoBehaviour) para comparar intentos de experimentación,
    /// elegir receta objetivo, generar pistas cortas y adivinanzas.
    /// </summary>
    public static class PistasExperimento
    {
        public const int MaxCombinacionesGuardadas = 40;

        /// <summary>
        /// Compara la oferta y técnica del jugador contra una receta objetivo.
        /// </summary>
        public static ResultadoComparacion Comparar(
            IList<IngredientRequirement> oferta,
            RecipeSO receta,
            CookingMethod tecnica)
        {
            var resultado = new ResultadoComparacion
            {
                receta = receta,
                tecnicaCorrecta = receta != null && receta.experimentMethod == tecnica
            };

            var mapaOferta = AgregarPorID(oferta, out var ingredientesOferta);
            if (receta == null)
            {
                foreach (var par in mapaOferta)
                {
                    if (ingredientesOferta.TryGetValue(par.Key, out var ing) && ing != null)
                        resultado.ingredientesQueNoVan.Add(ing);
                }
                return resultado;
            }

            var mapaReceta = AgregarPorID(receta.requiredIngredients, out _);
            bool todasCantidadesBien = true;

            foreach (var par in mapaOferta)
            {
                if (!ingredientesOferta.TryGetValue(par.Key, out var ing) || ing == null) continue;
                if (mapaReceta.TryGetValue(par.Key, out int reqAmount))
                {
                    resultado.ingredientesQueSiVan.Add(ing);
                    if (par.Value != reqAmount)
                        todasCantidadesBien = false;
                }
                else
                {
                    resultado.ingredientesQueNoVan.Add(ing);
                }
            }

            int faltantes = 0;
            foreach (var par in mapaReceta)
            {
                if (!mapaOferta.ContainsKey(par.Key))
                    faltantes++;
            }

            resultado.faltantesDistintos = faltantes;
            resultado.cantidadesDeAcertadosBien = resultado.ingredientesQueSiVan.Count > 0 && todasCantidadesBien;
            return resultado;
        }

        /// <summary>
        /// Elige la receta contra la cual dar pistas:
        /// 1. Si el jugador eligió una página, usa esa receta.
        /// 2. Si no, busca la receta experimental no aprendida y permitida por nivel con más ingredientes acertados (desempate por recipeID).
        /// </summary>
        public static RecipeSO ElegirRecetaObjetivo(
            IEnumerable<RecipeSO> catalogo,
            IList<IngredientRequirement> oferta,
            RecipeSO paginaElegida,
            int nivelJugador,
            Func<RecipeSO, bool> estaAprendida)
        {
            if (paginaElegida != null) return paginaElegida;
            if (catalogo == null) return null;

            var mapaOferta = AgregarPorID(oferta, out _);
            var candidatas = new List<RecipeSO>();
            foreach (var r in catalogo)
            {
                if (r == null || string.IsNullOrEmpty(r.recipeID) || r.outputIngredient != null || r.hiddenInV1)
                    continue;
                if (r.discoveryMode != RecipeDiscoveryMode.Experimentacion &&
                    r.discoveryMode != RecipeDiscoveryMode.ExperimentoOFragmentos)
                    continue;
                if (estaAprendida != null && estaAprendida(r))
                    continue;
                int nivelReq = Math.Max(1, Math.Max(r.unlockLevel, r.minExperimentLevel));
                if (nivelJugador < nivelReq)
                    continue;
                candidatas.Add(r);
            }

            if (candidatas.Count == 0) return null;

            RecipeSO mejor = null;
            int mejorAciertos = -1;

            foreach (var r in candidatas)
            {
                var mapaReceta = AgregarPorID(r.requiredIngredients, out _);
                int aciertos = 0;
                foreach (var id in mapaOferta.Keys)
                {
                    if (mapaReceta.ContainsKey(id))
                        aciertos++;
                }

                if (aciertos > mejorAciertos ||
                    (aciertos == mejorAciertos && mejor != null && string.CompareOrdinal(r.recipeID, mejor.recipeID) < 0))
                {
                    mejor = r;
                    mejorAciertos = aciertos;
                }
            }

            return mejor;
        }

        /// <summary>
        /// Genera un mensaje corto de cocina con concordancia singular/plural y nombres reales de ingredientes.
        /// </summary>
        public static string Mensaje(ResultadoComparacion comparacion)
        {
            if (comparacion == null || comparacion.receta == null || comparacion.ingredientesQueSiVan.Count == 0)
                return "Nada de esto va en esta receta.";

            int aciertos = comparacion.ingredientesQueSiVan.Count;
            int sobrantes = comparacion.ingredientesQueNoVan.Count;
            int faltan = comparacion.faltantesDistintos;

            if (faltan == 0 && sobrantes == 0)
            {
                if (!comparacion.cantidadesDeAcertadosBien)
                    return "Los ingredientes son esos, cambia la cantidad.";
                if (!comparacion.tecnicaCorrecta)
                    return "La mezcla es correcta, pero no se cocina así.";
                return "La mezcla es correcta.";
            }

            if (sobrantes > 0 && faltan == 0 && comparacion.cantidadesDeAcertadosBien)
                return "Tienes todo lo que lleva, pero sobra algo.";

            var sb = new StringBuilder();
            string nombres = UnirNombres(comparacion.ingredientesQueSiVan);
            sb.Append(nombres);
            sb.Append(aciertos == 1 ? " va en esta receta." : " van en esta receta.");

            if (faltan == 1)
                sb.Append(" Te falta 1 ingrediente.");
            else if (faltan > 1)
                sb.Append(" Te faltan ").Append(faltan).Append(" ingredientes.");

            if (sobrantes > 0)
                sb.Append(" Sobra algo que no va.");
            else if (!comparacion.cantidadesDeAcertadosBien)
                sb.Append(" Revisa las cantidades.");

            return sb.ToString();
        }

        /// <summary>
        /// Devuelve la adivinanza de la receta secreta.
        /// </summary>
        public static string Adivinanza(string recipeID, RecipeSO receta = null)
        {
            if (!string.IsNullOrEmpty(recipeID))
            {
                switch (recipeID)
                {
                    case "rec_dulce_papaya_elqui":
                        return "Un postre de abuela: fruta amarilla bien dulce y algo ácido que la despierta.";
                    case "rec_churrasca_queso_cabra":
                        return "Pan dorado a las brasas con algo blanco y salado que viene del cerro.";
                    case "rec_empanada_secreta_elqui":
                        return "La de siempre, pero con un secreto de familia adentro. Se cierra y va al horno.";
                    case "rec_cabrito_al_jugo":
                        return "Carne de fiesta guisada con paciencia. Le falta algo naranjo y dulce de la tierra.";
                }

                if (receta == null ||
                    receta.discoveryMode == RecipeDiscoveryMode.Fragmentos ||
                    receta.discoveryMode == RecipeDiscoveryMode.ExperimentoOFragmentos)
                {
                    var clues = Resources.LoadAll<SecretRecipeClueSO>("RecipeDiscovery/Clues")
                        .Where(c => c != null && c.recipeID == recipeID && !string.IsNullOrWhiteSpace(c.publicHint))
                        .OrderBy(c => c.fragmentID, StringComparer.Ordinal)
                        .Select(c => c.publicHint.Trim())
                        .ToList();
                    if (clues.Count > 0)
                        return string.Join(" ", clues);
                }
            }

            if (receta != null && !string.IsNullOrWhiteSpace(receta.description))
                return receta.description;

            return "Combina ingredientes de tu despensa para descubrir esta receta.";
        }

        public static string Adivinanza(RecipeSO receta) =>
            Adivinanza(receta != null ? receta.recipeID : null, receta);

        /// <summary>
        /// Firma ordenada determinista de una combinación + técnica (p. ej. ing_a x2|ing_b x1@4).
        /// </summary>
        public static string ConstruirFirma(IList<IngredientRequirement> oferta, CookingMethod tecnica)
        {
            var mapa = AgregarPorID(oferta, out _);
            if (mapa.Count == 0) return string.Empty;
            var ids = new List<string>(mapa.Keys);
            ids.Sort(StringComparer.Ordinal);
            var sb = new StringBuilder();
            for (int i = 0; i < ids.Count; i++)
            {
                if (i > 0) sb.Append('|');
                sb.Append(ids[i]).Append('x').Append(mapa[ids[i]]);
            }
            sb.Append('@').Append((int)tecnica);
            return sb.ToString();
        }

        /// <summary>
        /// Nombre legible en español normal de una técnica culinaria.
        /// </summary>
        public static string NombreTecnica(CookingMethod tecnica)
        {
            switch (tecnica)
            {
                case CookingMethod.Ninguno: return "Mezclar";
                case CookingMethod.Asado: return "Asar";
                case CookingMethod.Frito: return "Freír";
                case CookingMethod.Cocido: return "Cocer";
                case CookingMethod.Horneado: return "Hornear";
                default: return tecnica.ToString();
            }
        }

        private static Dictionary<string, int> AgregarPorID(
            IList<IngredientRequirement> lista,
            out Dictionary<string, IngredientSO> porID)
        {
            var totales = new Dictionary<string, int>(StringComparer.Ordinal);
            porID = new Dictionary<string, IngredientSO>(StringComparer.Ordinal);
            if (lista == null) return totales;

            for (int i = 0; i < lista.Count; i++)
            {
                var req = lista[i];
                if (req == null || req.ingredient == null || string.IsNullOrEmpty(req.ingredient.ingredientID) || req.amount <= 0)
                    continue;
                string id = req.ingredient.ingredientID;
                if (!porID.ContainsKey(id)) porID[id] = req.ingredient;
                totales[id] = totales.TryGetValue(id, out int prev) ? prev + req.amount : req.amount;
            }
            return totales;
        }

        private static string UnirNombres(List<IngredientSO> ingredientes)
        {
            var nombres = new List<string>(ingredientes.Count);
            for (int i = 0; i < ingredientes.Count; i++)
            {
                var ing = ingredientes[i];
                if (ing == null) continue;
                string n = !string.IsNullOrWhiteSpace(ing.ingredientName) ? ing.ingredientName : ing.ingredientID;
                if (!string.IsNullOrWhiteSpace(n)) nombres.Add(n);
            }
            if (nombres.Count == 0) return "Eso";
            if (nombres.Count == 1) return nombres[0];
            if (nombres.Count == 2) return nombres[0] + " y " + nombres[1];
            return string.Join(", ", nombres.Take(nombres.Count - 1)) + " y " + nombres[nombres.Count - 1];
        }
    }
}
