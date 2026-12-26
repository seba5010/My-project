using System;
using VillaDelChef.Economy;
using VillaDelChef.Network.Protocol;

namespace VillaDelChef.Network.Modes
{
    /// <summary>
    /// El acuerdo de la apuesta antes de un VS. Hay un solo monto para los dos: si uno lo cambia, el otro tiene que volver a aceptar.
    /// Nadie puede poner más del 20 % de su plata, y manda el que tiene menos.
    /// </summary>
    public sealed class ApuestaVs
    {
        public const float Tope = 0.20f;

        public int Monto { get; private set; }
        public int MiTope { get; private set; }
        /// <summary>-1 mientras el otro equipo no haya respondido.</summary>
        public int SuTope { get; private set; } = -1;
        public bool Listo { get; private set; }
        public bool OtroListo { get; private set; }
        private int _aceptado = -1;

        public ApuestaVs(int misMonedas) => MiTope = TopeDe(misMonedas);

        public static int TopeDe(int monedas) => monedas <= 0 ? 0 : (int)(monedas * (double)Tope);

        public int Limite => SuTope < 0 ? MiTope : Math.Min(MiTope, SuTope);
        public bool Acordada => Listo && OtroListo;

        public void Cambiar(int monto)
        {
            monto = Math.Max(0, Math.Min(monto, Limite));
            if (monto != Monto) OtroListo = false;
            Monto = monto;
            Listo = false;
        }

        public void Aceptar()
        {
            Listo = true;
            _aceptado = Monto;
        }

        public ChefVsChefBetPayload Mensaje() => new ChefVsChefBetPayload { amount = Monto, max = MiTope, ready = Listo };

        public void Recibir(ChefVsChefBetPayload p)
        {
            if (p == null) return;
            SuTope = Math.Max(0, p.max);
            int monto = Math.Max(0, Math.Min(p.amount, Limite));
            if (monto != Monto) { Monto = monto; Listo = false; }
            OtroListo = p.ready && p.amount == Monto;
        }

        /// <summary>El anfitrión parte la partida; aquí se comprueba que sea por lo que este jugador aceptó.</summary>
        public bool Vale(int monto) => monto == 0 || (monto > 0 && monto == _aceptado && monto <= MiTope);
    }

    public enum FinApuesta { Ganada, Perdida, Devuelta }

    /// <summary>La plata apostada por este jugador. Se descuenta al partir y se cierra una sola vez.</summary>
    public sealed class BolsaApuesta
    {
        public int Monto { get; private set; }
        public bool Cerrada { get; private set; } = true;
        public FinApuesta Fin { get; private set; } = FinApuesta.Devuelta;
        public int Pozo => Monto * 2;

        public bool Poner(int monto)
        {
            if (monto <= 0) return true;
            if (!Cerrada || EconomyManager.Instance == null || !EconomyManager.Instance.SpendCoins(monto)) return false;
            Monto = monto;
            Cerrada = false;
            return true;
        }

        /// <summary>Devuelve true solo la primera vez, cuando de verdad movió la plata.</summary>
        public bool Cerrar(FinApuesta fin, string rival)
        {
            if (Cerrada) return false;
            Cerrada = true;
            Fin = fin;
            int vuelve = fin == FinApuesta.Ganada ? Pozo : fin == FinApuesta.Devuelta ? Monto : 0;
            // No cuenta como venta del día ni para las misiones de ganar plata.
            if (vuelve > 0 && EconomyManager.Instance != null) EconomyManager.Instance.SettleDeferredIncome(vuelve);
            if (fin == FinApuesta.Ganada) RestaurantPayments.AnotarMovimiento($"Apuesta ganada a {rival}", Monto);
            else if (fin == FinApuesta.Perdida) RestaurantPayments.AnotarMovimiento($"Apuesta perdida con {rival}", -Monto);
            return true;
        }
    }
}
