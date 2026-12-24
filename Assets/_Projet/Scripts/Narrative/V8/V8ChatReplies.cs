// Villa del Chef V8 — respuestas del jugador en chats explícitos con comensales.
// Tras la primera línea del cliente, el jugador elige una de 3 respuestas y el
// personaje reacciona. Datos puros (sin MonoBehaviour) para poder probarlos en EditMode.
using System;
using System.Collections.Generic;

namespace VillaDelChef.Narrative.V8
{
    public sealed class V8ChatReplyOption
    {
        public readonly string Label;        // texto del botón (lo que dice el jugador)
        public readonly string PlayerLine;   // línea completa del jugador
        public readonly string[] Reactions;  // reacciones posibles del personaje
        public readonly int AffinityDelta;   // ajuste pequeño de afinidad jugador↔personaje

        public V8ChatReplyOption(string label, string playerLine, int affinityDelta, params string[] reactions)
        {
            Label = label;
            PlayerLine = playerLine;
            AffinityDelta = affinityDelta;
            Reactions = reactions ?? Array.Empty<string>();
        }
    }

    public static class V8ChatReplies
    {
        public const string DishPlaceholder = "{plato}";
        public const string DefaultDish = "tu pedido";

        private static readonly Dictionary<string, V8ChatReplyOption[]> Bank =
            new Dictionary<string, V8ChatReplyOption[]>(StringComparer.OrdinalIgnoreCase)
            {
                ["solo_wait"] = new[]
                {
                    new V8ChatReplyOption("Ya casi sale",
                        "Tranqui, tu {plato} ya casi sale de la cocina.", 2,
                        "¡Buena! Ya me sonaba la guata, jaja.",
                        "Ya po, confío en ti. Huele demasiado rico.",
                        "Perfecto, así alcanzo a mandar un audio."),
                    new V8ChatReplyOption("¿Te traigo algo?",
                        "¿Te traigo un vasito de agua mientras esperas?", 3,
                        "Uy, qué amable. Sí, porfa, se agradece harto.",
                        "No te preocupes, pero gracias por preguntar.",
                        "¡Eso es atención! Con razón todos hablan de este lugar."),
                    new V8ChatReplyOption("Paciencia, se cocina con cariño",
                        "Lo bueno se hace con calma: tu {plato} va hecho con cariño.", 0,
                        "Bueno ya, pero que valga la pena, ¿ah?",
                        "Jaja, ok, ok. Me la juego por la espera.",
                        "Mmm... está bien, pero me estoy muriendo de hambre."),
                },
                ["solo_served"] = new[]
                {
                    new V8ChatReplyOption("¿Qué tal está?",
                        "¿Y? ¿Cómo te quedó el {plato}?", 2,
                        "¡Está la raja! Le diste justo en el punto.",
                        "Sabe a comida de casa. Me vas a ver seguido.",
                        "Bacán. Le falta poquito de sal, pero está muy rico."),
                    new V8ChatReplyOption("Es receta de la casa",
                        "Ese {plato} es receta de la casa, ¿sabías?", 1,
                        "Con razón tiene ese sabor tan especial.",
                        "¿En serio? Después me cuentas el secreto, jaja.",
                        "Se nota. Esto no lo encuentro en otro lado."),
                    new V8ChatReplyOption("Buen provecho",
                        "¡Buen provecho! Cualquier cosa me avisas.", 1,
                        "¡Gracias! Eres muy atento, de verdad.",
                        "Igualmente, chef. Ya estoy en lo mío, jaja.",
                        "Gracias, aquí uno se siente como en casa."),
                },
                ["solo_arrival"] = new[]
                {
                    new V8ChatReplyOption("¡Bienvenido!",
                        "¡Bienvenido! Siéntate tranquilo, ya te tomo el pedido.", 2,
                        "¡Gracias! Qué lindo quedó este lugar.",
                        "Vengo con hambre de verdad, así que prepárate, jaja.",
                        "Qué buena onda. Me habían recomendado harto este restaurante."),
                    new V8ChatReplyOption("Te recomiendo algo",
                        "Si no sabes qué pedir, hoy te recomiendo la especialidad.", 3,
                        "Ya, me dejo llevar por el chef. ¡Sorpréndeme!",
                        "Me tinca. Siempre hay que hacerle caso al que cocina.",
                        "Uy, ahora sí que se me abrió el apetito."),
                    new V8ChatReplyOption("Un momentito",
                        "Dame un momentito y voy contigo.", 0,
                        "Ningún problema, aquí espero.",
                        "Dale, sin apuro. Igual aprovecho de mirar la carta.",
                        "Ok... pero no te demores mucho, ¿ya?"),
                },
                ["solo_idle"] = new[]
                {
                    new V8ChatReplyOption("¿Cómo estuvo tu día?",
                        "¿Y cómo ha estado tu día?", 2,
                        "Largo, pero venir aquí lo mejora todo.",
                        "Bien po, tranquilito. ¿Y el tuyo, chef?",
                        "Pesado... pero ya se me está pasando."),
                    new V8ChatReplyOption("Gracias por venir",
                        "Gracias por venir, de verdad se agradece.", 3,
                        "¡Cómo no voy a venir! Si aquí se come increíble.",
                        "Gracias a ti por atender con tanto cariño.",
                        "Vuelvo seguro, ya me tienes de cliente fijo."),
                    new V8ChatReplyOption("¿Algo más?",
                        "¿Necesitas algo más?", 0,
                        "No, todo bien por ahora. Gracias.",
                        "Por ahora no, pero no te alejes mucho, jaja.",
                        "Estoy perfecto, gracias."),
                },
            };

        public static bool HasReplies(string soloKey) =>
            !string.IsNullOrWhiteSpace(soloKey) && Bank.ContainsKey(soloKey);

        public static IReadOnlyList<V8ChatReplyOption> GetOptions(string soloKey) =>
            HasReplies(soloKey) ? Bank[soloKey] : Array.Empty<V8ChatReplyOption>();

        public static IEnumerable<string> Keys => Bank.Keys;

        /// <summary>Reemplaza {plato} por el nombre del plato pedido o por "tu pedido".</summary>
        public static string FillDish(string text, string dishName)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            string dish = string.IsNullOrWhiteSpace(dishName) ? DefaultDish : dishName.Trim();
            string filled = text.Replace(DishPlaceholder, dish);
            // "tu tu pedido" cuando la frase ya tenía "tu" delante del placeholder.
            return filled.Replace("tu " + DefaultDish, DefaultDish).Replace("el " + DefaultDish, DefaultDish)
                         .Replace("Ese " + DefaultDish, "Ese plato");
        }

        /// <summary>Elige una reacción estable para el par (personaje, sesión).</summary>
        public static string PickReaction(V8ChatReplyOption option, string characterId, string sessionId, string dishName)
        {
            if (option == null || option.Reactions.Length == 0) return string.Empty;
            int hash = V8LegacyDialogueBank.PositiveHash((characterId ?? string.Empty) + "|" + (sessionId ?? string.Empty) + "|" + option.Label);
            return FillDish(option.Reactions[hash % option.Reactions.Length], dishName);
        }
    }
}
