using System;

namespace VillaDelChef.Social
{
    /// <summary>Error HTTP del contrato /api/v1/social/.</summary>
    [Serializable]
    public sealed class SocialErrorDto
    {
        public string error = "";
        public string detail = "";
    }

    /// <summary>Mensaje individual entre dos amigos.</summary>
    [Serializable]
    public sealed class SocialMessage
    {
        public long id;
        public long @from;
        public long to;
        public string text = "";
        public string created_at = "";
        public bool read;
        public string client_id = "";
    }

    /// <summary>Perfil de un amigo o del propio jugador (GET/PATCH me incluye code y accept_requests).</summary>
    [Serializable]
    public sealed class SocialProfile
    {
        public long user_id;
        public string name = "";
        public string character_id = "";
        public int level = 1;
        public int wins;
        public int losses;
        public bool online;
        public int unread;
        public SocialMessage last_message;
        public string code = "";
        public bool accept_requests = true;

        public bool HasLastMessage => last_message != null && last_message.id > 0;
    }

    /// <summary>Solicitud de amistad entrante o saliente.</summary>
    [Serializable]
    public sealed class SocialFriendRequest
    {
        public long id;
        public long user_id;
        public string name = "";
        public string character_id = "";
        public string created_at = "";
    }

    /// <summary>Respuesta de GET /api/v1/social/friends.</summary>
    [Serializable]
    public sealed class SocialFriendsOverview
    {
        public SocialProfile[] friends;
        public SocialFriendRequest[] incoming;
        public SocialFriendRequest[] outgoing;
    }

    /// <summary>Respuesta de POST /api/v1/social/requests (puede devolver solicitud o amistad directa).</summary>
    [Serializable]
    public sealed class SocialSendRequestResponse
    {
        public SocialProfile friend;
        public long id;
        public long user_id;
        public string name = "";
        public string character_id = "";
        public string created_at = "";

        public bool EsAmigoDirecto => friend != null && friend.user_id > 0;
    }

    /// <summary>Respuesta de POST /api/v1/social/requests/{id}/accept.</summary>
    [Serializable]
    public sealed class SocialFriendResponse
    {
        public SocialProfile friend;
    }

    /// <summary>Entrada de usuario bloqueado.</summary>
    [Serializable]
    public sealed class SocialBlockEntry
    {
        public long user_id;
        public string name = "";
    }

    /// <summary>Respuesta de GET /api/v1/social/blocks.</summary>
    [Serializable]
    public sealed class SocialBlocksResponse
    {
        public SocialBlockEntry[] blocks;
    }

    /// <summary>Página de conversación de GET /api/v1/social/messages/{user_id}.</summary>
    [Serializable]
    public sealed class SocialMessagesPage
    {
        public SocialMessage[] messages;
        public bool more;
    }

    /// <summary>Transferencia de plata del juego entre amigos (pendiente, recibida o devuelta).</summary>
    [Serializable]
    public sealed class SocialTransferencia
    {
        public long id;
        public long from_user_id;
        public long to_user_id;
        public string from_name = "";
        public string to_name = "";
        public int amount;
        public string estado = "pendiente";
        public string client_id = "";
        public string created_at = "";
        public string resolved_at = "";
    }

    /// <summary>Respuesta de GET /api/v1/social/transfers.</summary>
    [Serializable]
    public sealed class SocialTransferenciasPage
    {
        public SocialTransferencia[] transfers;
        public long saldo;
    }

    /// <summary>Respuesta de POST /api/v1/social/transfers/{id}/receive.</summary>
    [Serializable]
    public sealed class SocialTransferenciaCobro
    {
        public SocialTransferencia transfer;
        public bool acreditado;
    }

    // ---------- Cuerpos de envío HTTP ----------

    [Serializable]
    public sealed class SocialSendTransferBody
    {
        public long to_user_id;
        public int amount;
        public string client_id = "";
        public int balance;
    }

    [Serializable]
    public sealed class SocialReceiveTransferBody
    {
        public int balance;
    }

    [Serializable]
    public sealed class SocialPatchProfileBody
    {
        public string name = "";
        public string character_id = "";
    }

    [Serializable]
    public sealed class SocialPatchAcceptBody
    {
        public bool accept_requests = true;
    }

    [Serializable]
    public sealed class SocialCodeBody
    {
        public string code = "";
    }

    [Serializable]
    public sealed class SocialUserIdBody
    {
        public long user_id;
    }

    [Serializable]
    public sealed class SocialSendMessageBody
    {
        public string text = "";
        public string client_id = "";
    }

    [Serializable]
    public sealed class SocialMarkReadBody
    {
        public long up_to;
    }

    [Serializable]
    public sealed class SocialReportBody
    {
        public long user_id;
        public string reason = "otro";
        public string text = "";
    }

    [Serializable]
    public sealed class SocialReportMessageBody
    {
        public long user_id;
        public string reason = "otro";
        public long message_id;
        public string text = "";
    }

    // ---------- Mensajes WebSocket ws/social/ ----------

    [Serializable]
    public sealed class SocialWsIncoming
    {
        public string t = "";
        public int unread;
        public int requests;
        public SocialMessage message;
        public string name = "";
        public long user_id;
        public long up_to;
        public SocialFriendRequest request;
        public SocialProfile friend;
        public bool online;
        public string call = "";
        public string character_id = "";
        public string reason = "";
        public string err = "";
        public string detail = "";
        public string room = "";
        public string mode = "";
        public int transfers;
        public SocialTransferencia transfer;
    }

    /// <summary>Persona con quien se compartió sala (GET social/recent).</summary>
    [Serializable]
    public sealed class SocialRecent
    {
        public long user_id;
        public string name = "";
        public string character_id = "";
        public int level = 1;
        public string mode = "";
        public string played_at = "";
        public string relacion = "ninguna";
    }

    [Serializable]
    public sealed class SocialRecentResponse
    {
        public SocialRecent[] recent;
    }

    [Serializable]
    public sealed class SocialWsInvite
    {
        public string t = "invite";
        public long to;
        public string room = "";
        public string mode = "";
    }

    /// <summary>Invitación recibida: vale 60 s desde que llegó.</summary>
    public sealed class SocialInvitacion
    {
        public long UserId;
        public string Name = "";
        public string CharacterId = "";
        public string Room = "";
        public string Mode = "";
        public double Vence;
    }

    [Serializable]
    public sealed class SocialWsPing
    {
        public string t = "ping";
    }

    [Serializable]
    public sealed class SocialWsCallStart
    {
        public string t = "call.start";
        public long to;
    }

    [Serializable]
    public sealed class SocialWsCallAction
    {
        public string t = "";
        public string call = "";
    }

    // ---------- Estado local de llamada ----------

    public enum SocialCallState
    {
        Inactiva = 0,
        Llamando = 1,
        Entrante = 2,
        Activa = 3,
        Terminada = 4
    }

    public sealed class SocialCallInfo
    {
        public SocialCallState State = SocialCallState.Inactiva;
        public string CallId = "";
        public long PeerUserId;
        public string PeerName = "";
        public string PeerCharacterId = "";
        public string EndReason = "";
    }
}
