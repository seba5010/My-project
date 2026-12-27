using System.Collections.Generic;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>
    /// Lo que dice cada chef al ganar o perder una partida. Están escritas a propósito como habla cada uno,
    /// con sus muletillas, su risa y su ortografía: no corregirlas. Sin emojis, porque la letra del juego no los tiene.
    /// </summary>
    public static class FrasesVs
    {
        private sealed class Voz
        {
            public readonly string[] Gana, Pierde;
            public Voz(string[] gana, string[] pierde) { Gana = gana; Pierde = pierde; }
        }

        private static readonly Dictionary<string, Voz> Voces = new Dictionary<string, Voz>
        {
            ["andrea"] = new Voz(
                new[] { "Yayaaa, te gané pooo jajajaj", "Aloooo, ¿hay alguien cocinando ahí? jajaja", "Jajajaja qué pasa, ¿tan luego perdiste?", "Siiii, lloraaa jajajaj" },
                new[] { "Nooo pooo, no se vale jajajaj", "Buaaaa, oyeee, estaba nerviosa", "Pesaooo, me ganaste jajaja", "Ya, sorry, no cacho qué pasó jajaja" }),
            ["bastian"] = new Voz(
                new[] { "Buenísima señorrr jajaja", "Siiii, dale nomás jajaja", "Jajaja yaaa, ¿jugamos otra señor?", "Fantástico jaja, menosmal que practiqué" },
                new[] { "Nopuedeser jaja", "Chuuu, ¿enserió señor?", "Ono, señorrr, me ganó jajaja", "Yaaa, me avisas pa la revancha jaja" }),
            ["belial"] = new Voz(
                new[] { "Jsjsjsjsjs provecho compañero", "Vale, ya toy, ¿quién sigue?", "La mea vola que te pegué mano", "Mish, ni transpiré jsjsjs" },
                new[] { "Xuxa", "Mano, fue el lag", "Vale vale, ganaste, calmao", "A ya, perdí por que toy con hambre" }),
            ["benja_bacaba"] = new Voz(
                new[] { "JSJSKDJDJ ya ahí ves tu papi", "Mish, gané djsjshd", "Wena, otra ahora nomás pu", "Hecho bolsa, pero gané jslsbd" },
                new[] { "Ando vivo x desgracia djsjshd", "Parece presagio de mal augurio weón", "Perdí, pero al menos tengo dignidad", "Mi mente anda en todas partes, encima casi se me quema el arroz" }),
            ["camilo"] = new Voz(
                new[] { "Jejeje todo un crack el bro", "Bdksvsks qué rico ganar", "Ooh buena, me alegro mucho por mí jsjsjs", "Uff, wapo y ganador hdksvsks" },
                new[] { "Chale", "Bucha, y yo que gano jsjsjs", "Csm jajajaja bueno, te quiero igual", "Yapo, otra, ¿y cuándo nos vamos a ver pu?" }),
            ["carlos"] = new Voz(
                new[] { "Perdiste de una Jajajajaja", "En efecto, gané", "Wenardo jsjsjsjsjs", "Tay viejo loco Jajajajaja" },
                new[] { "Xd'nt", "Chucha", "No weonnn, qué estás haciendo", "Y re perdí Jajajajaja" }),
            ["conny"] = new Voz(
                new[] { "Yiaa, gané jdjdjd", "Shilamediavola, k buena kdkdkd", "Aaa buenaa, quedó filete", "Weno, ¿y dónde tai ahora? jdkdk" },
                new[] { "Shuu, k paso jdjdj", "Ah ya, weno, ganaste", "Jdjdj aún no entiendo como perdí", "Oye pero toi segura k iba ganando kdkd" }),
            ["dana"] = new Voz(
                new[] { "yiaah, gané sjdj", "txuu, perdiste perkin dbdb", "yaap, ahora vamos a comer", "eeeco, así se hace bro sjsj" },
                new[] { "txuu", "noo pero porque sjjd", "umm, naah, ese no es mi rubro", "ya yo te aviso y me das la revancha djdj" }),
            ["diego_serena"] = new Voz(
                new[] { "Locura JAJSBAB", "Como debe ser", "Uff, esa valió sus 2 millones JABSBAJ", "Otra inversión a largooo plazo jajsjs" },
                new[] { "Que lata wn", "Nah pero porcierto, se me cortó la señal", "Ta bien si jajsjs habrá que ver", "Tuve una pelea algo nefasta kajsnsn" }),
            ["diego_vallenar"] = new Voz(
                new[] { "Buena, yo igual gané", "Siiii, ya está listo", "Ta bueno kdkdld", "Okayy, cayó con el anzuelo" },
                new[] { "Ahh ?", "Tranqui, todo bien", "Que pasho", "Yaya, cuando quieras otra" }),
            ["erin"] = new Voz(
                new[] { "INGENIERO", "Wenaa ajsjsjsj", "Good, así que joya para mí", "Jajajssj sipo, gané" },
                new[] { "Ma helada esa wea", "Un random me ganó xd", "Ta weno wn, ganaste ajajjs", "Ahh yayya, es que el mouse era imitación" }),
            ["jorge"] = new Voz(
                new[] { "chiii, gané JAJAJAJAJ", "todo bienn, gracias a dios gané", "un placer ganarle a usted mi estimado", "muack, pa la casita papi JAJAJAJJA" },
                new[] { "qué miedo JAJAJAJ", "basta, acepto que perdí", "yo toi que me desmayo del hambre, por eso perdí", "q triste mi situación JAJAJAJJAJA" }),
            ["juan"] = new Voz(
                new[] { "Brigido jaksjsks", "Wena, onda, te gané fácil mano", "Toy bien rey jakajaka", "Weno primo, a mimir jsksjsks" },
                new[] { "Puca el wn", "O sea, onda, emmm, me dejé jaksjsks", "En fin, ya te tocará a ti", "Ta bien gil, pero otra jakajsks" }),
            ["mario"] = new Voz(
                new[] { "Eko jajaja", "Buena, valió la pena jajaja", "Exacto jajaja, así nomás", "Mira tú, gané jajaja" },
                new[] { "Shu que fome", "Tocó nomás", "Uy jajaja, pero bueno", "Igual me dio flojera jajaja" }),
            ["maty_hermano"] = new Voz(
                new[] { "Obio", "Vale, esa era tranqui", "Wena, ¿jugarás otra o qué?", "Esperaba este momento jajakaj" },
                new[] { "Wn, me bajonié caleta", "Calmao, calmao, puede ser", "En fin, si tranqui, ganaste", "Ahh ya veo, sorry" }),
            ["millaray"] = new Voz(
                new[] { "Siooo jajaja estoy más fiera", "Wena rey, pero gané yo kajaksjs", "Jajaja apura loco, te quedaste", "Q loco, gané kajakajak" },
                new[] { "No cacho qué pasó jajajsj", "Rata jajajaj", "Me dio hambre loco, por eso perdí", "Se pasan jajajaj q mal" }),
            ["nico"] = new Voz(
                new[] { "Wenaaa sjsjsjs", "Okey okey, gané", "Lo sé", "Ta bn, osea, era obvio" },
                new[] { "Mmmm pero weno", "Okey, entiendo, perdí", "Osea, ¿qué pasó?", "Dame un rato y va otra" }),
            ["nikol"] = new Voz(
                new[] { "Holis, gané jsjsjsjs", "Siii, y eso que estoy trabajando", "Okis, el siguiente", "Yaa, la que acepta soy yo jsjsjs" },
                new[] { "Calmacion", "Oyee nooo jsjsjsjs", "Jajaja la wea más rara que he visto", "Pucha, están con ansiedad por ganarme" }),
            ["rafa"] = new Voz(
                new[] { "Buenisima XDDD", "Dale dale, llevo otra sjjsjsja", "Wena esclavo del gpt XDDD", "Ya gané, voy saliendo" },
                new[] { "XDDD ni idea qué pasó", "Aaaah, se me había olvidado defender ksjsjs", "Te juro que no lo vi jsjasjs", "Dale, si tranqui, te aviso pa la otra" }),
            ["seba"] = new Voz(
                new[] { "Olle, gané hdjsjsjsu", "Helou, dale dale, el que sigue", "Yaya, con esto toy feliz", "Sipu, si por eso gané sjsjsusu" },
                new[] { "Avers, ¿qué pasó ahí?", "Mmmm ya veo", "Pero en fin, estuvo buena wn", "Olle, no, eso no vale jdjsjsus" }),
            ["sebas"] = new Voz(
                new[] { "Sipo zapallo, era noma JAJSJAJSJA", "Joya", "Ea el zapallo jajsjajsja", "Rápida la wea noma, hermano" },
                new[] { "Eeeeh, no, era yo noma", "Uta, yo no quería venir hoy", "Nah, mejor no te digo nah jajsjajsja", "Ta bien si, igual buena por ahí hermano" }),
            ["tori"] = new Voz(
                new[] { "KSKDKDKDKD", "Mejor te enseño a pelear por ds sksks", "Gracias mano, gracias", "La llevo ocupando casi 4 años ya sksks" },
                new[] { "Explica mejor", "Dkdkd taba raja, perdón wn", "Perame, toy almorzando", "E calmao, después va la otra" }),
            ["zack"] = new Voz(
                new[] { "Esooo JAJAJA", "Okis, gané", "Ya que feo amigo, perdiste", "Yapis, ¿otra?" },
                new[] { "Horror", "Nooo, ya que feo", "Nope, calmao, otra", "Me dormí JAJAJA" })
        };

        /// <summary>Para quienes todavía no tienen su manera de hablar anotada.</summary>
        private static readonly Voz Comun = new Voz(
            new[] { "¡Buena! Esa salió redonda", "¡Se sirvió calentito!", "Buena pelea, ¿va otra?", "¡Orden lista y entregada!" },
            new[] { "Ya, me ganaste bien", "Pucha, para la otra sale", "Me faltó un poco de sal", "Buena, quiero la revancha" });

        public static IEnumerable<string> ConVoz => Voces.Keys;

        public static string[] De(string id, bool gana)
        {
            var voz = id != null && Voces.TryGetValue(id, out var v) ? v : Comun;
            return gana ? voz.Gana : voz.Pierde;
        }

        /// <summary>Con la misma semilla los dos equipos leen la misma frase.</summary>
        public static string Elegir(string id, bool gana, int semilla)
        {
            var frases = De(id, gana);
            return frases[(int)((uint)semilla % (uint)frases.Length)];
        }
    }
}
