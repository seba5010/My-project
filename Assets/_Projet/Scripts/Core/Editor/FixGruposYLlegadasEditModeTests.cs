#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Regresiones de FIX_GRUPOS_Y_LLEGADAS:
    /// 1) Una mesa de grupo ya servida debe quedar sucia y limpiable aunque la reserva
    ///    la cancele un tercero (ServiceRecoveryPresenter) antes que el grupo.
    /// 2) La música sonando solo ajusta levemente el peso de los tipos de cliente
    ///    afines; sin música o sin género el reparto queda igual.
    /// </summary>
    [Category("VDC_FIX_GRUPOS_LLEGADAS")]
    public sealed class FixGruposYLlegadasEditModeTests
    {
        private const BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;

        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null) UnityEngine.Object.DestroyImmediate(createdObjects[i]);
            }
            createdObjects.Clear();
        }

        private T Track<T>(T createdObject) where T : UnityEngine.Object
        {
            createdObjects.Add(createdObject);
            return createdObject;
        }

        private T CreateComponent<T>(string name) where T : Component
        {
            GameObject go = Track(new GameObject(name));
            return go.AddComponent<T>();
        }

        private Table CreateTable(int capacity, int chairCount)
        {
            Table table = CreateComponent<Table>($"FixGrupos_Table_{capacity}_{chairCount}_{createdObjects.Count}");
            FurnitureSO furniture = Track(ScriptableObject.CreateInstance<FurnitureSO>());
            furniture.furnitureID = $"fix_grupos_table_{capacity}";
            furniture.sizeX = 2;
            furniture.sizeY = 2;
            furniture.maxDinersCapacity = capacity;
            table.furnitureData = furniture;

            for (int i = 0; i < chairCount; i++)
            {
                Chair chair = CreateComponent<Chair>($"FixGrupos_Chair_{i}_{createdObjects.Count}");
                chair.attachedTable = table;
                table.chairs.Add(chair);
            }
            return table;
        }

        private CustomerPartyController CreateParty(int size)
        {
            CustomerPartyController party = CreateComponent<CustomerPartyController>($"FixGrupos_Party_{size}_{createdObjects.Count}");
            for (int i = 0; i < size; i++)
            {
                CustomerController member = CreateComponent<CustomerController>($"FixGrupos_Member_{i}_{createdObjects.Count}");
                member.partyController = party;
                member.isPartyMember = true;
                party.members.Add(member);
            }
            return party;
        }

        // ------------------------------------------------------------------
        // 1) Rescate de pedido: el presentador cancela la reserva del grupo
        //    antes que el grupo y la mesa servida no puede quedar Available.
        // ------------------------------------------------------------------

        [Test]
        public void RescateDePedido_UltimoMiembroDeGrupo_MesaQuedaSuciaYLimpia()
        {
            Table table = CreateTable(4, 4);
            CustomerPartyController party = CreateParty(2);
            List<Chair> reserved = table.ReserveForParty(party, 2);
            Assert.AreEqual(2, reserved.Count, "La mesa de 4 sillas debe reservar 2.");
            Assert.AreSame(party, table.currentParty);

            // Servicio ya realizado sobre la mesa (puesto servido).
            table.surfaceSlots.Add(new TableSurfaceSlot
            {
                slotId = "QA_Served",
                servingState = TableSlotServingState.Served
            });

            CustomerController affected = party.members[0];
            affected.assignedTable = table;
            affected.assignedChair = reserved[0];

            MethodInfo release = typeof(ServiceRecoveryPresenter)
                .GetMethod("ReleaseOnlyAffectedGroupMember", PrivateStatic);
            Assert.IsNotNull(release, "ServiceRecoveryPresenter.ReleaseOnlyAffectedGroupMember no encontrado");
            release.Invoke(null, new object[] { table, affected });

            Assert.IsNull(table.currentParty, "La mesa no debe quedar reservada por el grupo.");
            Assert.IsFalse(table.isReserved);
            Assert.IsTrue(table.needsCleaning,
                "Una mesa servida no puede quedar Available con puestos servidos.");
            Assert.AreEqual(TableState.Dirty, table.tableState);
            Assert.IsTrue(table.chairs.TrueForAll(chair => chair == null || !chair.isOccupied),
                "Todas las sillas deben liberarse.");

            table.StartCleaning();
            table.FinishCleaning();

            Assert.AreEqual(TableState.Available, table.tableState);
            Assert.IsFalse(table.needsCleaning);
            Assert.IsTrue(table.surfaceSlots.TrueForAll(slot => slot == null || slot.servingState == TableSlotServingState.Empty));
        }

        [Test]
        public void CancelacionDeGrupoSinServicio_MesaQuedaDisponible()
        {
            Table table = CreateTable(4, 4);
            CustomerPartyController party = CreateParty(2);
            table.ReserveForParty(party, 2);

            table.CancelPartyReservation(party);

            Assert.IsNull(table.currentParty);
            Assert.IsFalse(table.isReserved);
            Assert.IsFalse(table.needsCleaning, "Sin servicio la mesa debe quedar limpia y disponible.");
            Assert.AreEqual(TableState.Available, table.tableState);
        }

        // ------------------------------------------------------------------
        // 2) Preferencia leve de llegada según la música sonando
        // ------------------------------------------------------------------

        [Test]
        public void PesoDeLlegada_GeneroMusicalConocido_PrefiereTiposAfines()
        {
            CustomerSO gourmet = Track(ScriptableObject.CreateInstance<CustomerSO>());
            gourmet.archetype = CustomerArchetype.Gourmet; // jazz / acústica por defecto

            MethodInfo apply = typeof(CustomerManager).GetMethod("ApplyMusicPreferenceWeight", PrivateStatic);
            Assert.IsNotNull(apply, "CustomerManager.ApplyMusicPreferenceWeight no encontrado");

            const float baseWeight = 10f;

            float jazz = (float)apply.Invoke(null, new object[] { baseWeight, "Jazz", gourmet });
            Assert.AreEqual(baseWeight * MusicTasteTipPolicy.ArrivalGenreWeightMultiplier, jazz, 0.0001f,
                "El género afín debe subir el peso levemente.");

            float rock = (float)apply.Invoke(null, new object[] { baseWeight, "Rock", gourmet });
            Assert.AreEqual(baseWeight, rock, 0.0001f,
                "Un género no afín no debe alterar el peso.");

            float noMusic = (float)apply.Invoke(null, new object[] { baseWeight, null, gourmet });
            Assert.AreEqual(baseWeight, noMusic, 0.0001f,
                "Sin música sonando todo queda igual que antes.");

            float blocked = (float)apply.Invoke(null, new object[] { 0f, "Jazz", gourmet });
            Assert.AreEqual(0f, blocked, 0.0001f,
                "Un tipo con peso 0 (reputación insuficiente) no debe desbloquearse por música.");
        }

        [Test]
        public void PesoDeLlegada_GustosDelCustomerSO_PrioritariosSobreArquetipo()
        {
            CustomerSO type = Track(ScriptableObject.CreateInstance<CustomerSO>());
            type.archetype = CustomerArchetype.Gourmet;
            type.preferredMusicGenres.Add("cumbia");

            MethodInfo apply = typeof(CustomerManager).GetMethod("ApplyMusicPreferenceWeight", PrivateStatic);
            Assert.IsNotNull(apply, "CustomerManager.ApplyMusicPreferenceWeight no encontrado");

            const float baseWeight = 10f;

            float cumbia = (float)apply.Invoke(null, new object[] { baseWeight, "Cumbia", type });
            Assert.AreEqual(baseWeight * MusicTasteTipPolicy.ArrivalGenreWeightMultiplier, cumbia, 0.0001f,
                "Debe mandar el gusto explícito del CustomerSO.");

            float jazz = (float)apply.Invoke(null, new object[] { baseWeight, "Jazz", type });
            Assert.AreEqual(baseWeight, jazz, 0.0001f,
                "Con gustos explícitos en el CustomerSO ya no aplica el respaldo del arquetipo.");
        }

        [Test]
        public void MultiplicadorDeLlegada_EsLeve()
        {
            Assert.Greater(MusicTasteTipPolicy.ArrivalGenreWeightMultiplier, 1f,
                "Debe ser una preferencia, no un filtro.");
            Assert.LessOrEqual(MusicTasteTipPolicy.ArrivalGenreWeightMultiplier, 1.5f,
                "El ajuste debe mantenerse leve.");
        }
    }
}
#endif
