using System;
using System.Text;
using VillaDelChef.Save;

namespace VillaDelChef.Economy
{
    /// <summary>
    /// Números ficticios de 16 dígitos para las tarjetas del Banco Patito (siempre empiezan con 5010).
    /// </summary>
    public static class NumeroTarjeta
    {
        public const string Prefijo = "5010";
        public const int Largo = 16;

        private static readonly System.Random Azar = new System.Random();

        public static string Generar(System.Random azar)
        {
            System.Random rng = azar ?? Azar;
            char[] digitos = new char[Largo];
            for (int i = 0; i < Prefijo.Length; i++)
                digitos[i] = Prefijo[i];
            for (int i = Prefijo.Length; i < Largo; i++)
                digitos[i] = (char)('0' + rng.Next(0, 10));

            // Número de mentira a propósito: si por azar resultara válido según Luhn,
            // cambiamos el último dígito para que NO sea válido y jamás coincida con una tarjeta real.
            if (PasaLuhn(new string(digitos)))
            {
                int ultimo = digitos[Largo - 1] - '0';
                digitos[Largo - 1] = (char)('0' + ((ultimo + 1) % 10));
            }

            return new string(digitos);
        }

        public static bool EsValidoParaElJuego(string numero)
        {
            if (string.IsNullOrEmpty(numero) || numero.Length != Largo)
                return false;
            if (!numero.StartsWith(Prefijo, StringComparison.Ordinal))
                return false;
            for (int i = 0; i < Largo; i++)
            {
                char c = numero[i];
                if (c < '0' || c > '9') return false;
            }
            return !PasaLuhn(numero);
        }

        public static string Debito(SaveData save)
        {
            if (save == null) return Generar(Azar);
            if (EsValidoParaElJuego(save.debitCardNumber) && save.debitCardNumber != save.creditCardNumber)
                return save.debitCardNumber;

            string nuevo;
            do
            {
                nuevo = Generar(Azar);
            } while (nuevo == save.creditCardNumber);

            save.debitCardNumber = nuevo;
            MarcarSucio();
            return nuevo;
        }

        public static string Ctm(SaveData save)
        {
            if (save == null) return Generar(Azar);
            if (EsValidoParaElJuego(save.creditCardNumber) && save.creditCardNumber != save.debitCardNumber)
                return save.creditCardNumber;

            string nuevo;
            do
            {
                nuevo = Generar(Azar);
            } while (nuevo == save.debitCardNumber);

            save.creditCardNumber = nuevo;
            MarcarSucio();
            return nuevo;
        }

        public static string EnGrupos(string numero)
        {
            if (string.IsNullOrEmpty(numero)) return string.Empty;
            var sb = new StringBuilder(numero.Length + 3);
            for (int i = 0; i < numero.Length; i++)
            {
                if (i > 0 && i % 4 == 0) sb.Append(' ');
                sb.Append(numero[i]);
            }
            return sb.ToString();
        }

        private static void MarcarSucio()
        {
            SaveManager existing = SaveManager.ExistingInstance;
            if (existing != null) existing.MarkDirty();
        }

        private static bool PasaLuhn(string numero)
        {
            int suma = 0;
            bool duplicar = false;
            for (int i = numero.Length - 1; i >= 0; i--)
            {
                int d = numero[i] - '0';
                if (duplicar)
                {
                    d *= 2;
                    if (d > 9) d -= 9;
                }
                suma += d;
                duplicar = !duplicar;
            }
            return suma % 10 == 0;
        }
    }
}
