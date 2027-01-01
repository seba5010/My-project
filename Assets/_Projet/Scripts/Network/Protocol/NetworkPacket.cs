using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace VillaDelChef.Network.Protocol
{
    public enum NetworkPacketType
    {
        None = 0,
        HelloHandshake = 1,
        PlayerTransformSync = 2,
        StationInteractionSync = 3,
        ChefVsChefScoreSync = 4,
        RecipeTradeOffer = 5,
        RecipeTradeConfirm = 6,
        MusicSyncNotification = 7,
        PingPong = 8,
        Disconnect = 9,
        CoopKitchenLayoutSync = 10,
        ChefVsChefStart = 11,
        ChefVsChefSwap = 12,
        ChefVsChefPunch = 13,
        ChefVsChefBet = 14,
        ChefVsChefTieVote = 15,
        PoolTiro = 16,
        PoolApunta = 17,
        PoolEstado = 18,
        PoolOtra = 19,
        PoolApuesta = 20,
        PoolParte = 21
    }

    [Serializable]
    public class NetworkPacket
    {
        public int packetType;
        public string senderId;
        public long timestamp;
        public string payloadJson;

        public NetworkPacketType Type => (NetworkPacketType)packetType;

        public NetworkPacket() { }

        public NetworkPacket(NetworkPacketType type, string senderId, object payload = null)
        {
            this.packetType = (int)type;
            this.senderId = senderId ?? "";
            this.timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            this.payloadJson = payload != null ? JsonUtility.ToJson(payload) : "";
        }

        public T GetPayload<T>()
        {
            if (string.IsNullOrEmpty(payloadJson)) return default;
            return JsonUtility.FromJson<T>(payloadJson);
        }
    }

    [Serializable]
    public class HandshakePayload
    {
        public string playerName;
        public string characterId;
        public string outfit;
        public string gameMode; // "Coop", "ChefVsChef", "RecipeTrading"
        public int vsMode; // 0 = Completo, 1 = SoloConecta3, 2 = SoloPelea
        public int protocolVersion = 2;
        public string[] escenarios; // descargados y listos ("codigo:hash"); las versiones viejas no lo mandan
    }

    [Serializable]
    public class TransformSyncPayload
    {
        public float posX;
        public float posY;
        public float moveX;
        public float moveY;
        public bool isCooking;
        public string heldDishId;
    }

    [Serializable]
    public class StationInteractionPayload
    {
        public string stationId;
        public string stationType;
        public string actionType; // "Start", "Progress", "Complete", "Pickup"
        public string recipeId;
        public float progress;
    }

    [Serializable]
    public class ChefVsChefPayload
    {
        public int round; // 0 = la ronda en juego
        public float remainingTimeSeconds;
        public int score;
        public int totalSalesCoins; // Monedas acumuladas por venta de platos y propinas (el que venda mas gana)
        public int dishesCompleted;
        public float satisfactionAverage;
        public bool isMatchOver;
        public string winnerId;
    }

    /// <summary>El anfitrión reparte la semilla para que los dos reciban los mismos pedidos.</summary>
    [Serializable]
    public class ChefVsChefStartPayload
    {
        public int seed;
        public int bet; // lo que pone cada uno; 0 = sin apuesta
        public int vsMode; // 0 = Completo, 1 = SoloConecta3, 2 = SoloPelea
        public string[] escenarios; // los que tienen los dos, en el orden del anfitrión
    }

    /// <summary>Lo que un equipo propone apostar. El monto es uno solo para los dos.</summary>
    [Serializable]
    public class ChefVsChefBetPayload
    {
        public int amount, max;
        public bool ready;
    }

    /// <summary>Una jugada del tablero; el otro equipo la repite para mostrar cómo va el rival.</summary>
    [Serializable]
    public class ChefVsChefSwapPayload
    {
        public int round; // 0 = la ronda en juego
        public int x1, y1, x2, y2;
    }

    [Serializable]
    public class ChefVsChefPunchPayload
    {
        // Estado del chef que lo manda, unas 20 veces por segundo.
        public float x, y, vx, vy, t;
        public int face, state, chain, hp;
        public float guard;
        // Golpe que acaba de conectar (hit cuenta los golpes; 0 = ninguno en este mensaje).
        public int hit, damage, combo;
        public float push, stun, lift;
        public bool knock, safe;
        // Número de asalto, desde 1; 0 = mensaje viejo, vale como 1.
        public int fight;
        // El anfitrión decide el final para que los dos equipos vean al mismo ganador.
        public bool over, hostWins, tie;
    }

    /// <summary>Voto tras empatar la partida: 1 = quedar empatados, 2 = desempate final (Ronda 4).</summary>
    [Serializable]
    public class ChefVsChefTieVotePayload
    {
        public int choice;
    }

    [Serializable]
    public class PoolTiroPayload
    {
        public float angulo;
        public float fuerza;
        public float efectoX;
        public float efectoY;
        public float blancaX;
        public float blancaY;
        public bool colocoBlanca;
        public int numeroTiro;
    }

    [Serializable]
    public class PoolApuntaPayload
    {
        public float angulo;
        public float efectoX;
        public float efectoY;
        public float blancaX;
        public float blancaY;
        public bool bolaEnMano;
        public string tacoId;
    }

    [Serializable]
    public class PoolEstadoPayload
    {
        public float[] posX;
        public float[] posY;
        public bool[] enMesa;
        public int turnoActual;
        public int grupo0;
        public int grupo1;
        public bool esSaque;
        public bool bolaEnMano;
        public int estado;
        public int ganador;
        public string mensajeEstado;
        public string ultimaFalta;
        public int ultimoSuceso;
        public int actorSuceso;
        public int numeroTiro;
        public int[] metidas0;
        public int[] metidas1;
    }

    [Serializable]
    public class PoolOtraPayload
    {
        public bool pideRevancha;
        public int jugadorQueSaca;
    }

    [Serializable]
    public class PoolPartePayload
    {
        public int monto;
        public int jugadorQueSaca;
        public bool sinPlata;
    }

    [Serializable]
    public class RecipeTradePayload
    {
        public string tradeId;
        public string offeredRecipeId;
        public bool isConfirmed;
        public bool isCancelled;
    }

    [Serializable]
    public class MusicSyncPayload
    {
        public string title;
        public string artist;
        public string genre;
        public bool isPlaying;
    }

    [Serializable]
    public class CoopKitchenLayoutPayload
    {
        public string chefName;
        public string kitchenTheme;
        public System.Collections.Generic.List<CoopFurnitureItem> furnitureItems = new System.Collections.Generic.List<CoopFurnitureItem>();
    }

    [Serializable]
    public class CoopFurnitureItem
    {
        public string furnitureID;
        public int gridX;
        public int gridY;
        public int rotationDegrees;
    }

    /// <summary>
    /// Framing seguro para streaming TCP / sockets.
    /// Prefija cada paquete con 4 bytes (Int32 Big-Endian) que indican la longitud exacta del payload UTF-8.
    /// Resuelve de raíz el problema clásico de fragmentación o concatenación de paquetes TCP.
    /// </summary>
    public static class NetworkMessageFraming
    {
        public const int MaxPacketSize = 65536; // 64 KB límite de seguridad

        public static byte[] Pack(NetworkPacket packet)
        {
            if (packet == null) throw new ArgumentNullException(nameof(packet));
            string json = JsonUtility.ToJson(packet);
            byte[] jsonBytes = Encoding.UTF8.GetBytes(json);
            if (jsonBytes.Length > MaxPacketSize)
            {
                throw new InvalidOperationException($"Paquete excede el tamaño máximo permitido: {jsonBytes.Length} > {MaxPacketSize}");
            }

            byte[] framed = new byte[4 + jsonBytes.Length];
            // Escribir longitud en 4 bytes (Big-Endian)
            framed[0] = (byte)((jsonBytes.Length >> 24) & 0xFF);
            framed[1] = (byte)((jsonBytes.Length >> 16) & 0xFF);
            framed[2] = (byte)((jsonBytes.Length >> 8) & 0xFF);
            framed[3] = (byte)(jsonBytes.Length & 0xFF);

            Buffer.BlockCopy(jsonBytes, 0, framed, 4, jsonBytes.Length);
            return framed;
        }

        public static bool TryUnpack(byte[] buffer, int availableBytes, out NetworkPacket packet, out int bytesConsumed)
        {
            packet = null;
            bytesConsumed = 0;

            if (buffer == null || availableBytes < 4)
            {
                return false;
            }

            int length = (buffer[0] << 24) | (buffer[1] << 16) | (buffer[2] << 8) | buffer[3];
            if (length <= 0 || length > MaxPacketSize)
            {
                throw new InvalidDataException($"Longitud de paquete de red corrupta o excede límite: {length}");
            }

            if (availableBytes < 4 + length)
            {
                // Todavía no ha llegado el paquete completo
                return false;
            }

            string json = Encoding.UTF8.GetString(buffer, 4, length);
            packet = JsonUtility.FromJson<NetworkPacket>(json);
            bytesConsumed = 4 + length;
            return true;
        }
    }
}
