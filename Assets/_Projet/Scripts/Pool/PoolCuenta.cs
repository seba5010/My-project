using System;
using System.Collections.Generic;
using VillaDelChef.Economy;
using VillaDelChef.Save;

namespace VillaDelChef.Pool
{
    public readonly struct TacoPoolInfo
    {
        public readonly string Id;
        public readonly string Nombre;
        public readonly int Precio;

        public TacoPoolInfo(string id, string nombre, int precio)
        {
            Id = id;
            Nombre = nombre;
            Precio = precio;
        }
    }

    public readonly struct DetalleCobroPool
    {
        public readonly bool TienePartida;
        public readonly int CostoEntrada;
        public readonly int CostoEquipo;
        public readonly bool TieneTacoPropio;

        public int Total => CostoEntrada + CostoEquipo;
        public bool RequierePago => TienePartida && Total > 0;

        public DetalleCobroPool(bool tienePartida, int costoEntrada, int costoEquipo, bool tieneTacoPropio)
        {
            TienePartida = tienePartida;
            CostoEntrada = costoEntrada;
            CostoEquipo = costoEquipo;
            TieneTacoPropio = tieneTacoPropio;
        }
    }

    /// <summary>
    /// Lógica pura de pago diario del local de pool (entrada $1.500 + arriendo de equipo $5.000 salvo taco propio)
    /// y compra/selección de tacos propios en Tienda El Cachivache.
    /// Se persiste en el mismo pool.json mediante PoolRegistro.
    /// </summary>
    public sealed class PoolCuenta
    {
        public const int CostoEntrada = 1500;
        public const int CostoArriendoEquipo = 5000;
        public const string TacoArrendadoId = "pool_taco";

        public static readonly TacoPoolInfo[] CatalogoTacos =
        {
            new TacoPoolInfo("pool_taco_pino", "Taco de Pino", 25000),
            new TacoPoolInfo("pool_taco_lenga", "Taco de Lenga", 60000),
            new TacoPoolInfo("pool_taco_maestro", "Taco del Maestro", 150000)
        };

        public static PoolCuenta Actual => new PoolCuenta(PoolRegistro.Actual);

        private readonly PoolRegistro _registro;

        public PoolCuenta(PoolRegistro registro = null)
        {
            _registro = registro ?? PoolRegistro.Actual;
        }

        public static int ObtenerDiaActual()
        {
            return SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null
                ? SaveManager.Instance.CurrentSave.currentDay
                : -1;
        }

        public static bool TienePartidaCargada()
        {
            return SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null;
        }

        public bool TieneTacoPropio
        {
            get
            {
                var lista = _registro.Datos.tacosComprados;
                return lista != null && lista.Count > 0;
            }
        }

        public bool TieneTaco(string tacoId)
        {
            if (string.IsNullOrWhiteSpace(tacoId)) return false;
            var lista = _registro.Datos.tacosComprados;
            for (int i = 0; i < lista.Count; i++)
            {
                if (string.Equals(lista[i], tacoId, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        public string TacoActivoId()
        {
            string elegido = _registro.Datos.tacoElegido;
            if (TieneTaco(elegido)) return elegido;
            var lista = _registro.Datos.tacosComprados;
            if (lista != null && lista.Count > 0) return lista[0];
            return TacoArrendadoId;
        }

        public static bool TryObtenerInfoTaco(string tacoId, out TacoPoolInfo info)
        {
            for (int i = 0; i < CatalogoTacos.Length; i++)
            {
                if (string.Equals(CatalogoTacos[i].Id, tacoId, StringComparison.OrdinalIgnoreCase))
                {
                    info = CatalogoTacos[i];
                    return true;
                }
            }
            info = default;
            return false;
        }

        public DetalleCobroPool CalcularCobroIngreso(int? diaOverride = null)
        {
            bool tienePartida = diaOverride.HasValue || TienePartidaCargada();
            if (!tienePartida)
                return new DetalleCobroPool(false, 0, 0, TieneTacoPropio);

            int dia = diaOverride ?? ObtenerDiaActual();
            if (dia < 0)
                return new DetalleCobroPool(false, 0, 0, TieneTacoPropio);

            var d = _registro.Datos;
            bool tienePropio = TieneTacoPropio;
            int entrada = d.ultimoDiaEntrada != dia ? CostoEntrada : 0;
            int equipo = (!tienePropio && d.ultimoDiaEquipo != dia) ? CostoArriendoEquipo : 0;
            return new DetalleCobroPool(true, entrada, equipo, tienePropio);
        }

        public bool IntentarPagarIngreso(EconomyManager economy, out string mensajeError, int? diaOverride = null)
        {
            mensajeError = string.Empty;
            var detalle = CalcularCobroIngreso(diaOverride);
            if (!detalle.TienePartida || !detalle.RequierePago)
                return true;

            if (economy == null)
            {
                mensajeError = "No hay caja disponible para cobrar.";
                return false;
            }

            if (economy.Coins < detalle.Total)
            {
                mensajeError = $"No te alcanza la plata. Necesitas {ChileanCurrency.Format(detalle.Total)} y tienes {ChileanCurrency.Format(economy.Coins)}.";
                return false;
            }

            if (!economy.SpendCoins(detalle.Total, CoinSpendSource.Otro))
            {
                mensajeError = $"No te alcanza la plata. Necesitas {ChileanCurrency.Format(detalle.Total)}.";
                return false;
            }

            int dia = diaOverride ?? ObtenerDiaActual();
            var d = _registro.Datos;
            if (detalle.CostoEntrada > 0) d.ultimoDiaEntrada = dia;
            if (detalle.CostoEquipo > 0) d.ultimoDiaEquipo = dia;
            _registro.Guardar();
            return true;
        }

        public bool ComprarTaco(string tacoId, EconomyManager economy, out string mensajeError)
        {
            mensajeError = string.Empty;
            if (!TryObtenerInfoTaco(tacoId, out var info))
            {
                mensajeError = "Ese taco no existe en el catálogo.";
                return false;
            }

            if (TieneTaco(info.Id))
            {
                mensajeError = "Ya compraste este taco.";
                return false;
            }

            if (economy == null || economy.Coins < info.Precio)
            {
                int actual = economy != null ? economy.Coins : 0;
                mensajeError = $"No te alcanza la plata. Cuesta {ChileanCurrency.Format(info.Precio)} y tienes {ChileanCurrency.Format(actual)}.";
                return false;
            }

            if (!economy.SpendCoins(info.Precio, CoinSpendSource.Otro))
            {
                mensajeError = $"No te alcanza la plata para comprar {info.Nombre}.";
                return false;
            }

            _registro.Datos.tacosComprados.Add(info.Id);
            _registro.Datos.tacoElegido = info.Id;
            _registro.Guardar();
            return true;
        }

        public bool ElegirTaco(string tacoId)
        {
            if (!TieneTaco(tacoId)) return false;
            _registro.Datos.tacoElegido = tacoId;
            _registro.Guardar();
            return true;
        }
    }
}
