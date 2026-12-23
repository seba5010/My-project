using System;
using System.Linq;

namespace VillaDelChef.EditorTools
{
    internal enum LaunchScope { Completo, SoloRestaurante }

    internal static class BuildSwitches
    {
        internal const LaunchScope DefaultScope = LaunchScope.Completo;
        internal const bool DefaultAab = false;
        internal const int DefaultTargetSdk = 0; // Auto

        private const string Root = "Assets/_Projet/Scenes/";
        private const string Boot = Root + "00_Boot.unity";
        private const string Menu = Root + "01_MainMenu.unity";
        private const string Prologue = Root + "03_Prologue.unity";
        private const string Restaurant = Root + "02_Restaurant.unity";
        internal const string Plaza = Root + "02_Restaurant_Plaza.unity";
        private const string Shop = Root + "04_ShopInterior.unity";

        internal static string[] RequiredScenes(LaunchScope scope)
        {
            return scope == LaunchScope.SoloRestaurante
                ? new[] { Boot, Menu, Prologue, Restaurant }
                : new[] { Boot, Menu, Restaurant, Prologue, Plaza, Shop };
        }

        internal static string[] SelectScenes(string[] enabled, string[] args)
        {
            var scope = DefaultScope;
            string value = ReadValue(args, "-scope");
            if (value != null)
            {
                if (value.Equals(nameof(LaunchScope.SoloRestaurante), StringComparison.OrdinalIgnoreCase))
                    scope = LaunchScope.SoloRestaurante;
                else if (value.Equals(nameof(LaunchScope.Completo), StringComparison.OrdinalIgnoreCase))
                    scope = LaunchScope.Completo;
                else
                    throw new ArgumentException("Usa -scope Completo o -scope SoloRestaurante.");
            }

            var required = RequiredScenes(scope);
            string missing = required.FirstOrDefault(path => !enabled.Contains(path));
            if (missing != null)
                throw new ArgumentException($"Falta una escena obligatoria en Build Settings: {missing}");

            // En Completo se conserva el orden de Build Settings, incluidas las escenas opcionales.
            return scope == LaunchScope.Completo ? enabled : required;
        }

        internal static bool UseAab(string[] args) =>
            DefaultAab || args.Contains("-aab", StringComparer.OrdinalIgnoreCase);

        internal static int TargetSdk(string[] args)
        {
            string value = ReadValue(args, "-targetSdk");
            if (value == null) return DefaultTargetSdk;
            if (!int.TryParse(value, out int sdk) || sdk < 26)
                throw new ArgumentException("Usa -targetSdk con un nivel de API entero de 26 o superior.");
            return sdk;
        }

        private static string ReadValue(string[] args, string flag)
        {
            int index = Array.FindIndex(args, arg => flag.Equals(arg, StringComparison.OrdinalIgnoreCase));
            if (index < 0) return null;
            if (index + 1 == args.Length || args[index + 1].StartsWith("-"))
                throw new ArgumentException($"Falta el valor de {flag}.");
            return args[index + 1];
        }
    }
}
