using System;
using UnityEngine;

namespace VillaDelChef.ScriptableObjects
{
    public enum SocketKind
    {
        Cubierta = 0,
        Hornilla = 1,
        Repisa = 2,
        Bandeja = 3
    }

    [Serializable]
    public class FurnitureSocket
    {
        public string id = "cubierta_1";
        public SocketKind kind = SocketKind.Cubierta;
        public Vector2 localPos = Vector2.zero;
        public int sortingOffset = 1;

        public FurnitureSocket()
        {
        }

        public FurnitureSocket(string id, SocketKind kind, Vector2 localPos, int sortingOffset = 1)
        {
            this.id = id;
            this.kind = kind;
            this.localPos = localPos;
            this.sortingOffset = sortingOffset;
        }
    }
}
