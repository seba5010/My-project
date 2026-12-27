using System.Collections.Generic;

namespace VillaDelChef.StoryEpisodes
{
    public enum RecuerdoSpeaker
    {
        Seba = 0,
        Zapallo = 1
    }

    public sealed class RecuerdoLinea
    {
        public RecuerdoSpeaker hablante;
        public string texto;

        public RecuerdoLinea(RecuerdoSpeaker hablante, string texto)
        {
            this.hablante = hablante;
            this.texto = texto;
        }
    }

    public sealed class RecuerdoDefinicion
    {
        public string id;
        public string titulo;
        public RecuerdoSpeaker hablantePrincipal;
        public RecuerdoLinea[] lineas;
        public string opcionATexto;
        public string opcionBTexto;
        public string fraseFinalA;
        public string fraseFinalB;
        public string recetaRequeridaId;
        public bool requiereMicroondas;
        public bool requiereClienteCompleto;
        public bool requiereMesaGrupo3;
        public bool esDeCiudad;
        public bool llegaPorTelefono;
    }

    /// <summary>
    /// Catálogo en código de los Recuerdos validados por el dueño (HISTORIAS_232).
    /// </summary>
    public static class RecuerdosDefiniciones
    {
        private static readonly List<RecuerdoDefinicion> Todas = new List<RecuerdoDefinicion>
        {
            new RecuerdoDefinicion
            {
                id = "rec_v2_1",
                titulo = "Cuánto puede demorar un completo",
                hablantePrincipal = RecuerdoSpeaker.Zapallo,
                lineas = new[]
                {
                    new RecuerdoLinea(RecuerdoSpeaker.Zapallo, "¿Cuánto puede demorar un completo?"),
                    new RecuerdoLinea(RecuerdoSpeaker.Seba, "Ya sale, ya sale.")
                },
                opcionATexto = "Ofrecerle una bebida de la casa",
                opcionBTexto = "Pedir que lo prioricen",
                fraseFinalA = "Le ofreces una bebida de la casa; espera más tranquilo.",
                fraseFinalB = "Pides prioridad en cocina; el completo avanza rápido.",
                requiereClienteCompleto = true
            },
            new RecuerdoDefinicion
            {
                id = "rec_v2_2",
                titulo = "Te dejé el almuerzo en el microondas",
                hablantePrincipal = RecuerdoSpeaker.Seba,
                lineas = new[]
                {
                    new RecuerdoLinea(RecuerdoSpeaker.Seba, "Está en el microondas… si huele raro, no lo comas.")
                },
                opcionATexto = "Recalentarlo con calma",
                opcionBTexto = "Servirlo frío",
                fraseFinalA = "Objetivo listo: toca el microondas para recalentar el plato 6 segundos.",
                fraseFinalB = "Lo sirves frío sin arriesgar el servicio.",
                requiereMicroondas = true
            },
            new RecuerdoDefinicion
            {
                id = "rec_v2_6",
                titulo = "Carne mechada para la noche",
                hablantePrincipal = RecuerdoSpeaker.Seba,
                lineas = new[]
                {
                    new RecuerdoLinea(RecuerdoSpeaker.Seba, "La mechada es la reina de la mesa."),
                    new RecuerdoLinea(RecuerdoSpeaker.Zapallo, "¿Y el puré?")
                },
                opcionATexto = "Servir una mesa grande",
                opcionBTexto = "Platos individuales",
                fraseFinalA = "Cena familiar: la mesa grande comparte y sube su afinidad.",
                fraseFinalB = "Sirves platos individuales y la mesa gana 10 % más de paciencia.",
                recetaRequeridaId = "rec_carne_mechada",
                requiereMesaGrupo3 = true
            },
            new RecuerdoDefinicion
            {
                id = "rec_v2_7",
                titulo = "Mis palitos de pollo",
                hablantePrincipal = RecuerdoSpeaker.Seba,
                lineas = new[]
                {
                    new RecuerdoLinea(RecuerdoSpeaker.Seba, "Quiero mis palitos, de pollo."),
                    new RecuerdoLinea(RecuerdoSpeaker.Zapallo, "A lo Zapallo nomás.")
                },
                opcionATexto = "Aceptar",
                opcionBTexto = "Proponer otra cosa",
                fraseFinalA = "Tienes 2 días de juego para entregar palitos de pollo desde el teléfono.",
                fraseFinalB = "Propones otro plato preparado del menú.",
                recetaRequeridaId = "rec_palitos_pollo",
                llegaPorTelefono = true
            },
            new RecuerdoDefinicion
            {
                id = "rec_v2_3",
                titulo = "El pan de la mamá",
                hablantePrincipal = RecuerdoSpeaker.Seba,
                lineas = new[]
                {
                    new RecuerdoLinea(RecuerdoSpeaker.Seba, "Yo paso a la ferretería, tú el pan."),
                    new RecuerdoLinea(RecuerdoSpeaker.Zapallo, "¿Y el candado?")
                },
                opcionATexto = "Traer pan amasado fresco del puesto de Tomás",
                opcionBTexto = "Traer pan del día anterior de la despensa",
                fraseFinalA = "El pan amasado fresco de Tomás llega calentito a la mesa.",
                fraseFinalB = "Ahorras tiempo con el pan de la despensa.",
                esDeCiudad = true
            },
            new RecuerdoDefinicion
            {
                id = "rec_v2_5",
                titulo = "La fiesta de la challa",
                hablantePrincipal = RecuerdoSpeaker.Seba,
                lineas = new[]
                {
                    new RecuerdoLinea(RecuerdoSpeaker.Seba, "Con este calor, solo mote con huesillos helado."),
                    new RecuerdoLinea(RecuerdoSpeaker.Zapallo, "¿Y para el que no tiene?")
                },
                opcionATexto = "Repartir vasos gratis a los primeros diez",
                opcionBTexto = "Subir el precio por la demanda",
                fraseFinalA = "La plaza celebra el mote con huesillos helado bajo el sol.",
                fraseFinalB = "Subes el precio por la demanda de la tarde.",
                esDeCiudad = true
            },
            new RecuerdoDefinicion
            {
                id = "rec_v2_8",
                titulo = "La tienda escondida del café",
                hablantePrincipal = RecuerdoSpeaker.Zapallo,
                lineas = new[]
                {
                    new RecuerdoLinea(RecuerdoSpeaker.Zapallo, "Está cerca del hospital, no sé cómo decírtelo.")
                },
                opcionATexto = "Acompañarlo hasta la tienda",
                opcionBTexto = "Dibujarle un mapa en una servilleta",
                fraseFinalA = "Encuentran juntos la tienda escondida de café cerca del hospital.",
                fraseFinalB = "Le dibujas un mapa rápido en una servilleta.",
                esDeCiudad = true
            }
        };

        public static IReadOnlyList<RecuerdoDefinicion> ObtenerTodas() => Todas;

        public static RecuerdoDefinicion ObtenerPorId(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < Todas.Count; i++)
            {
                if (Todas[i].id == id) return Todas[i];
            }
            return null;
        }

        public static string SpeakerCharacterId(RecuerdoSpeaker speaker)
            => speaker == RecuerdoSpeaker.Zapallo ? "sebas" : "seba";

        public static string SpeakerDisplayName(RecuerdoSpeaker speaker)
            => speaker == RecuerdoSpeaker.Zapallo ? "Zapallo" : "Seba";
    }
}
