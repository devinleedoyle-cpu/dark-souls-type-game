using System;
using UnityEngine;

namespace Souls
{
    /// <summary>
    /// Static registry for the open world: streaming "cells" (additive scenes that
    /// hold zone content), fast-travel bonfires, and the god shards/weapons. Scene
    /// paths must match the files the editor builder writes, and the builder adds
    /// every cell scene to Build Settings so StreamManager can load them at runtime.
    /// </summary>
    public static class WorldDatabase
    {
        [Serializable]
        public class CellDef
        {
            public string id;               // "coast_south"
            public string scenePath;        // "Assets/Scenes/Zones/Coast_South.unity"
            public Vector3 min;             // world-space AABB (must include playable area)
            public Vector3 max;
            public bool isPlaceholder;      // ashen peak etc - near-empty cells
        }

        [Serializable]
        public class BonfireInfo
        {
            public string id;               // "shore"
            public string displayName;      // "Shore Bonfire"
            public string cellId;           // which zone scene hosts it
            public Vector3 position;        // fast-travel arrival point
        }

        // Cells tile next to each other; terrain lives in the persistent scene so
        // the seams never gap. The Sea-God Shrine arena is in the persistent scene
        // (cellId ""), so it is not listed here - only the streaming zones are.
        public static readonly CellDef[] Cells =
        {
            new CellDef
            {
                id = "coast_south", scenePath = "Assets/Scenes/Zones/Coast_South.unity",
                min = new Vector3(-45f, -5f, -55f), max = new Vector3(45f, 25f, 10f)
            },
            new CellDef
            {
                id = "ashen_peak", scenePath = "Assets/Scenes/Zones/Ashen_Peak.unity",
                min = new Vector3(210f, -5f, -20f), max = new Vector3(290f, 30f, 100f),
                isPlaceholder = true
            }
        };

        public static readonly BonfireInfo[] Bonfires =
        {
            new BonfireInfo { id = "shore",  displayName = "Drowned Shore",  cellId = "coast_south", position = new Vector3(0f, 0f, -30f) },
            new BonfireInfo { id = "tide",   displayName = "Tide Hollow",    cellId = "coast_south", position = new Vector3(-30f, 0f, -43f) },
            new BonfireInfo { id = "town",   displayName = "Shorehaven",     cellId = "",            position = new Vector3(0f, 0f, 30f) },
            new BonfireInfo { id = "shrine", displayName = "Sea-God Shrine", cellId = "",            position = new Vector3(-7f, 1.1f, 241f) }
        };

        public static CellDef CellByID(string id)
        {
            foreach (CellDef c in Cells) if (c.id == id) return c;
            return null;
        }

        public static CellDef CellAt(Vector3 position)
        {
            foreach (CellDef c in Cells)
                if (position.x >= c.min.x && position.x <= c.max.x &&
                    position.z >= c.min.z && position.z <= c.max.z) return c;
            return null;
        }

        public static BonfireInfo BonfireByID(string id)
        {
            foreach (BonfireInfo b in Bonfires) if (b.id == id) return b;
            return null;
        }
    }
}