using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using VillaDelChef.Network.Transport;

namespace VillaDelChef.Social
{
    /// <summary>Lo social de las salas: recientes, agregar sin código e invitaciones (villa_chef_api/SOCIAL.md).</summary>
    public sealed partial class SocialClient
    {
        public const float SegundosInvitacion = 60f;

        public readonly List<SocialRecent> Recientes = new List<SocialRecent>();

        private SocialInvitacion _invitacion;

        /// <summary>La invitación sin responder; null si no hay o ya venció.</summary>
        public SocialInvitacion InvitacionVigente
        {
            get
            {
                if (_invitacion != null && EsperaServidor.Reloj() >= _invitacion.Vence) _invitacion = null;
                return _invitacion;
            }
        }

        public void DescartarInvitacion() => _invitacion = null;

        public async Task<SocialHttpResult<SocialRecentResponse>> CargarRecientesAsync()
        {
            var res = await EnviarHttpAsync<SocialRecentResponse>("GET", "recent", null);
            if (res.Ok && res.Data != null)
            {
                Recientes.Clear();
                if (res.Data.recent != null) Recientes.AddRange(res.Data.recent);
            }
            return res;
        }

        /// <summary>amigos, pendiente_enviada, pendiente_recibida o ninguna, según las listas cargadas.</summary>
        public string RelacionCon(long userId)
        {
            if (Amigos.Exists(a => a.user_id == userId)) return "amigos";
            if (SolicitudesSalientes.Exists(r => r.user_id == userId)) return "pendiente_enviada";
            if (SolicitudesEntrantes.Exists(r => r.user_id == userId)) return "pendiente_recibida";
            return "ninguna";
        }

        /// <summary>Solo sirve con alguien con quien se compartió sala.</summary>
        public async Task<SocialHttpResult<SocialSendRequestResponse>> AgregarPorIdAsync(long userId)
        {
            var res = await EnviarHttpAsync<SocialSendRequestResponse>("POST", "requests", JsonUtility.ToJson(new SocialUserIdBody { user_id = userId }));
            if (res.Ok && res.Data != null)
            {
                if (res.Data.EsAmigoDirecto)
                {
                    InsertarOActualizarAmigo(res.Data.friend);
                    SolicitudesEntrantes.RemoveAll(r => r.user_id == userId);
                    SolicitudesPendientes = SolicitudesEntrantes.Count;
                    EmitirNoLeidos();
                }
                else if (res.Data.id > 0)
                {
                    SolicitudesSalientes.Insert(0, new SocialFriendRequest
                    {
                        id = res.Data.id,
                        user_id = res.Data.user_id,
                        name = res.Data.name,
                        character_id = res.Data.character_id,
                        created_at = res.Data.created_at
                    });
                }
                InvocarSeguro(AmistadCambio, nameof(AmistadCambio));
            }
            return res;
        }

        public bool Invitar(long userId, string sala, string modo)
        {
            if (!EstaConectado || userId <= 0 || string.IsNullOrEmpty(sala)) return false;
            _ = EnviarTextoWsAsync(JsonUtility.ToJson(new SocialWsInvite { to = userId, room = sala, mode = modo }));
            return true;
        }

        private void ProcesarInvitacion(SocialWsIncoming m)
        {
            if (m.user_id <= 0 || string.IsNullOrEmpty(m.room)) return;
            _invitacion = new SocialInvitacion
            {
                UserId = m.user_id,
                Name = m.name ?? "",
                CharacterId = m.character_id ?? "",
                Room = m.room,
                Mode = m.mode ?? "",
                Vence = EsperaServidor.Reloj() + SegundosInvitacion
            };
        }

        /// <summary>Bloquear también cierra el chat, la llamada y la invitación que hubiera.</summary>
        private void OlvidarBloqueado(long userId)
        {
            Recientes.RemoveAll(r => r.user_id == userId);
            if (_invitacion != null && _invitacion.UserId == userId) _invitacion = null;
            if (ConversacionAbiertaUserId == userId) ConversacionAbiertaUserId = 0;
            if (LlamadaActual != null && LlamadaActual.State != SocialCallState.Inactiva && LlamadaActual.PeerUserId == userId)
                ColgarLlamadaWs(LlamadaActual.CallId);
        }
    }
}
