using System;
using System.Collections.Generic;
using VillaDelChef.Economy;
using VillaDelChef.Phone;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Characters
{
    /// <summary>
    /// Afinidad musical por personaje.
    /// TABLA POR CONFIRMAR: el dueño preguntará a cada persona real qué música le gusta.
    /// Mientras tanto los géneros quedan neutros para no asumir gustos.
    /// </summary>
    public static class AfinidadMusical
    {
        public const float BonusPacienciaMaximo = 0.10f;

        [Serializable]
        public sealed class PerfilAfinidad
        {
            public string characterId;
            public string[] generosQueLeGustan;
            public string[] generosQueNoLeGustan;
            public bool confirmadoPorPersona;

            public PerfilAfinidad(string characterId, string[] gustan, string[] noGustan, bool confirmado = false)
            {
                this.characterId = characterId;
                generosQueLeGustan = gustan ?? Array.Empty<string>();
                generosQueNoLeGustan = noGustan ?? Array.Empty<string>();
                confirmadoPorPersona = confirmado;
            }
        }

        // EDITABLE: agregar o ajustar gustos cuando el dueño confirme con cada persona.
        // Por ahora todos neutros (sin gustos ni rechazos) para no inventar preferencias.
        private static readonly PerfilAfinidad[] Tabla =
        {
            new PerfilAfinidad("lily", Array.Empty<string>(), Array.Empty<string>()),
            new PerfilAfinidad("marina", Array.Empty<string>(), Array.Empty<string>()),
            new PerfilAfinidad("diego", Array.Empty<string>(), Array.Empty<string>()),
            new PerfilAfinidad("tomas", Array.Empty<string>(), Array.Empty<string>()),
            new PerfilAfinidad("cristobal", Array.Empty<string>(), Array.Empty<string>()),
            new PerfilAfinidad("gabriel", Array.Empty<string>(), Array.Empty<string>()),
            new PerfilAfinidad("elena", Array.Empty<string>(), Array.Empty<string>()),
            new PerfilAfinidad("ignacio", Array.Empty<string>(), Array.Empty<string>()),
            new PerfilAfinidad("maria", Array.Empty<string>(), Array.Empty<string>()),
            new PerfilAfinidad("david", Array.Empty<string>(), Array.Empty<string>()),
            new PerfilAfinidad("brian", Array.Empty<string>(), Array.Empty<string>()),
            new PerfilAfinidad("sofia", Array.Empty<string>(), Array.Empty<string>()),
            new PerfilAfinidad("alexander", Array.Empty<string>(), Array.Empty<string>()),
            new PerfilAfinidad("doctor_danilo", Array.Empty<string>(), Array.Empty<string>()),
        };

        public static PerfilAfinidad ObtenerPerfilDesde(CharacterSO personaje)
        {
            if (personaje == null || string.IsNullOrWhiteSpace(personaje.characterID)) return null;
            if (personaje.preferredMusicGenres == null || personaje.preferredMusicGenres.Count == 0) return null;
            return new PerfilAfinidad(personaje.characterID, personaje.preferredMusicGenres.ToArray(), Array.Empty<string>());
        }

        public static PerfilAfinidad ObtenerPerfil(string characterId)
        {
            string id = VillaDelChef.Narrative.V8.V8IdentityResolver.NormalizeId(characterId);
            if (string.IsNullOrEmpty(id)) return null;
            var desdeDato = ObtenerPerfilDesde(CharacterCatalog.Load(id));
            if (desdeDato != null) return desdeDato;
            for (int i = 0; i < Tabla.Length; i++)
            {
                if (string.Equals(Tabla[i].characterId, id, StringComparison.OrdinalIgnoreCase))
                    return Tabla[i];
            }
            return null;
        }

        public static bool LeGustaGenero(string characterId, string genero)
        {
            PerfilAfinidad perfil = ObtenerPerfil(characterId);
            if (perfil == null || perfil.generosQueLeGustan == null || perfil.generosQueLeGustan.Length == 0)
                return false;
            return MusicTasteTipPolicy.IsGenreCompatible(genero, perfil.generosQueLeGustan);
        }

        public static bool NoLeGustaGenero(string characterId, string genero)
        {
            PerfilAfinidad perfil = ObtenerPerfil(characterId);
            if (perfil == null || perfil.generosQueNoLeGustan == null || perfil.generosQueNoLeGustan.Length == 0)
                return false;
            return MusicTasteTipPolicy.IsGenreCompatible(genero, perfil.generosQueNoLeGustan);
        }

        /// <summary>
        /// Calcula la reacción de llegada según la música que suena ahora.
        /// No inventa gustos: solo reacciona si la tabla tiene géneros confirmados/cargados.
        /// </summary>
        public static bool TryGetReaccionLlegada(string characterId, out float multiplicadorPaciencia, out string comentario)
        {
            multiplicadorPaciencia = 1f;
            comentario = null;
            if (string.IsNullOrWhiteSpace(characterId)) return false;
            if (!MusicTasteTipPolicy.TryGetEffectiveTrack(out VillaMusicTrack track, out _)) return false;
            if (track == null || string.IsNullOrWhiteSpace(track.genre)) return false;

            if (LeGustaGenero(characterId, track.genre))
            {
                multiplicadorPaciencia = 1f + BonusPacienciaMaximo;
                comentario = ComentarioPositivo(track.genre);
                return true;
            }

            return false;
        }

        public static string ComentarioPositivo(string genero)
        {
            // Corto, amable y sin emojis nuevos.
            return "Me gusta la música que suena.";
        }
    }
}
