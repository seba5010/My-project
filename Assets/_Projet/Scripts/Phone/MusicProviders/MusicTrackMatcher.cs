using System;
using System.Globalization;
using System.Text;

namespace VillaDelChef.Phone.MusicProviders
{
    public static class MusicTrackMatcher
    {
        public static int Score(string term, string titleValue, string artistValue, string genreValue)
        {
            string query = Normalize(term);
            string title = Normalize(titleValue);
            string artist = Normalize(artistValue);
            string genre = Normalize(genreValue);
            if (query.Length == 0) return 0;
            if (artist == query || title == query) return 120;
            if (artist.StartsWith(query, StringComparison.Ordinal) || title.StartsWith(query, StringComparison.Ordinal)) return 100;
            if (artist.Contains(query) || title.Contains(query)) return 85;
            if (genre == query) return 65;

            string[] terms = (term ?? string.Empty).Split(new[] { ' ', '-', ',' }, StringSplitOptions.RemoveEmptyEntries);
            if (terms.Length > 1)
            {
                string combined = title + artist;
                bool all = true;
                foreach (string raw in terms)
                {
                    string normalized = Normalize(raw);
                    if (normalized.Length == 0 || !combined.Contains(normalized)) { all = false; break; }
                }
                if (all) return 75;
            }

            if (query.Length >= 7 && artist.Length >= 7 && artist.Length <= 80 && EditDistance(query, artist) <= 2)
                return 60;
            return 0;
        }

        public static string DedupeKey(VillaMusicTrack track)
        {
            return track == null ? string.Empty : Normalize(track.title) + "|" + Normalize(track.artist);
        }

        public static string Normalize(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            string text = value.Normalize(NormalizationForm.FormD).ToLowerInvariant();
            var builder = new StringBuilder(text.Length);
            foreach (char c in text)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                if (char.IsLetterOrDigit(c)) builder.Append(c);
            }
            return builder.ToString();
        }

        private static int EditDistance(string a, string b)
        {
            int[] previous = new int[b.Length + 1];
            int[] current = new int[b.Length + 1];
            for (int j = 0; j <= b.Length; j++) previous[j] = j;
            for (int i = 1; i <= a.Length; i++)
            {
                current[0] = i;
                for (int j = 1; j <= b.Length; j++)
                    current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1),
                        previous[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
                int[] swap = previous;
                previous = current;
                current = swap;
            }
            return previous[b.Length];
        }
    }
}
