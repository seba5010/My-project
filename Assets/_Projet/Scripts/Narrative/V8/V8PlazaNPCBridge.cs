// Villa del Chef V8 — puente de conversaciones ambientales de plaza.
// Sólo reúne NPC físicamente próximos y visibles para la cámara. No inventa
// festivales ni eventos: el coordinador consulta SeasonManager/WorldClock.
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.URBAN;

namespace VillaDelChef.Narrative.V8
{
    public static class V8PlazaNPCBridge
    {
        private const float MaxGroupDistance = 4.5f;
        private const float MaxCameraDistance = 22f;

        /// <summary>
        /// Elige 2 o 3 peatones visibles y próximos entre sí. No crea NPCs.
        /// </summary>
        public static bool TryFindGroup(IList<PedestrianWalker> candidates,
            out List<PedestrianWalker> group)
        {
            group = null;
            if (candidates == null || candidates.Count < 2) return false;

            string playerId = V8IdentityResolver.PlayerCharacterId;
            string helperId = V8IdentityResolver.HelperCharacterId;
            var eligible = new List<PedestrianWalker>();
            var seenIds = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            foreach (var walker in candidates)
            {
                if (walker == null || !walker.gameObject.activeInHierarchy || walker.Character == null)
                    continue;
                string id = V8IdentityResolver.NormalizeId(walker.Character.characterID);
                if (string.IsNullOrEmpty(id)) continue;
                if (V8IdentityResolver.IsPlayerOrHelper(id, playerId, helperId)) continue;
                if (!seenIds.Add(id)) continue;
                if (!IsVisibleFromCamera(walker.transform.position)) continue;
                eligible.Add(walker);
            }
            if (eligible.Count < 2) return false;

            for (int attempt = 0; attempt < 20; attempt++)
            {
                int count = eligible.Count >= 3 && UnityEngine.Random.value < 0.45f ? 3 : 2;
                var chosen = new List<PedestrianWalker>(count);
                var used = new HashSet<int>();
                while (chosen.Count < count)
                {
                    int index = UnityEngine.Random.Range(0, eligible.Count);
                    if (!used.Add(index)) continue;
                    chosen.Add(eligible[index]);
                }

                bool closeEnough = true;
                for (int i = 0; i < chosen.Count && closeEnough; i++)
                {
                    for (int j = i + 1; j < chosen.Count; j++)
                    {
                        if (Vector3.Distance(chosen[i].transform.position,
                                chosen[j].transform.position) > MaxGroupDistance)
                        {
                            closeEnough = false;
                            break;
                        }
                    }
                }
                if (!closeEnough) continue;

                group = chosen;
                return true;
            }
            return false;
        }

        public static bool IsVisibleFromCamera(Vector3 worldPosition)
        {
            Camera camera = VillaDelChef.Core.MainCameraCache.Get();
            // Sin cámara no se puede demostrar que el NPC sea visible; no se
            // inventa una conversación ambiental.
            if (camera == null) return false;
            Vector3 viewport = camera.WorldToViewportPoint(worldPosition);
            if (viewport.z <= 0.02f) return false;
            if (viewport.x < 0.02f || viewport.x > 0.98f ||
                viewport.y < 0.02f || viewport.y > 0.98f) return false;
            return Vector3.Distance(camera.transform.position, worldPosition) <= MaxCameraDistance;
        }
    }
}
