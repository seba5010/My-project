using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Core;

namespace VillaDelChef.Restaurant
{
    /// <summary>
    /// Servicio centralizado que gestiona la asignación y numeración correlativa de mesas (1..N).
    /// Asegura que todas las mesas del restaurante tengan un número único determinista y su display actualizado.
    /// </summary>
    public class TableNumberingService : MonoBehaviour
    {
        public static TableNumberingService Instance { get; private set; }

        private readonly List<Table> registeredTables = new List<Table>();

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }
        }

        private void Start()
        {
            GameEvents.OnBuildModeToggled += HandleBuildModeToggled;
            RefreshAllTableNumbers();
        }

        private void OnDestroy()
        {
            GameEvents.OnBuildModeToggled -= HandleBuildModeToggled;
            if (Instance == this) Instance = null;
        }

        private void HandleBuildModeToggled(bool inBuildMode)
        {
            // Al salir del modo construcción, reordenar y renumerar mesas
            if (!inBuildMode)
            {
                RefreshAllTableNumbers();
            }
        }

        /// <summary>
        /// Escanea y numera todas las mesas del restaurante correlativamente (1, 2, 3...)
        /// ordenadas espacialmente de arriba a abajo y de izquierda a derecha.
        /// </summary>
        public void RefreshAllTableNumbers()
        {
            registeredTables.Clear();

            // 1. Obtener mesas desde BuildManager si está disponible
            if (BuildManager.Instance != null && BuildManager.Instance.activeFurniture != null)
            {
                foreach (var item in BuildManager.Instance.activeFurniture)
                {
                    if (item is Table table && table != null && !registeredTables.Contains(table))
                    {
                        registeredTables.Add(table);
                    }
                }
            }

            // 2. Fallback de escena
            if (registeredTables.Count == 0)
            {
                Table[] sceneTables = Object.FindObjectsByType<Table>();
                foreach (var table in sceneTables)
                {
                    if (table != null && !registeredTables.Contains(table))
                    {
                        registeredTables.Add(table);
                    }
                }
            }

            // 3. Ordenar espacialmente: mayor Y primero (arriba), menor X primero (izquierda)
            registeredTables.Sort((a, b) =>
            {
                if (a == null && b == null) return 0;
                if (a == null) return 1;
                if (b == null) return -1;

                int yCompare = b.gridPosition.y.CompareTo(a.gridPosition.y);
                if (yCompare != 0) return yCompare;
                return a.gridPosition.x.CompareTo(b.gridPosition.x);
            });

            // 4. Asignar números 1..N
            for (int i = 0; i < registeredTables.Count; i++)
            {
                Table t = registeredTables[i];
                if (t != null)
                {
                    t.SetTableNumber(i + 1);
                }
            }
        }

        /// <summary>
        /// Obtiene una mesa según su número visible (1-indexed).
        /// </summary>
        public Table GetTableByNumber(int number)
        {
            if (number <= 0) return null;
            foreach (var t in registeredTables)
            {
                if (t != null && t.tableNumber == number) return t;
            }

            // Búsqueda en escena si aún no está registrada
            Table[] sceneTables = Object.FindObjectsByType<Table>();
            foreach (var t in sceneTables)
            {
                if (t != null && t.tableNumber == number) return t;
            }

            return null;
        }

        /// <summary>
        /// Asegura que el servicio exista en tiempo de ejecución.
        /// </summary>
        public static TableNumberingService EnsureServiceExists()
        {
            if (Instance != null) return Instance;

            GameObject go = new GameObject("TableNumberingService");
            return go.AddComponent<TableNumberingService>();
        }
    }
}
