using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Souls
{
    /// <summary>
    /// Streams the open world: keeps the zones (additive scenes) loaded that are
    /// near the player and drops the ones that are far away. Lives in the persistent
    /// scene. Also the single entry point for fast-travel: pre-loads the destination
    /// cell so teleporting can never land in unloaded geometry.
    /// </summary>
    public class WorldStreaming : MonoBehaviour
    {
        public static WorldStreaming Instance { get; private set; }

        [Tooltip("Load a cell when the player gets within this distance of its bounds.")]
        public float loadPad = 50f;
        [Tooltip("Unload a cell when the player has moved this far from its bounds.")]
        public float cullPad = 140f;

        private readonly Dictionary<string, bool> loaded = new Dictionary<string, bool>();
        private readonly HashSet<string> forced = new HashSet<string>();
        private readonly Dictionary<string, AsyncOperation> pending = new Dictionary<string, AsyncOperation>();
        private float streamTimer;
        private Transform player;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            foreach (WorldDatabase.CellDef cell in WorldDatabase.Cells)
                loaded[cell.id] = false;
        }

        private void Update()
        {
            streamTimer -= Time.deltaTime;
            if (streamTimer > 0f) return;
            streamTimer = 0.2f;

            if (player == null)
            {
                if (GameManager.Instance != null && GameManager.Instance.playerController != null)
                    player = GameManager.Instance.playerController.transform;
                if (player == null) return;
            }

            StreamAround(player.position);
        }

        private void StreamAround(Vector3 pos)
        {
            foreach (WorldDatabase.CellDef cell in WorldDatabase.Cells)
            {
                if (!loaded[cell.id] && WithinDistance(cell, pos, loadPad))
                    LoadCell(cell.id);
                else if (loaded[cell.id] && !forced.Contains(cell.id) && !WithinDistance(cell, pos, cullPad))
                    UnloadCell(cell.id);
            }

            // A forced (fast-travel) cell releases its lock once the player stands in it.
            if (forced.Count > 0)
            {
                string[] stillForced = new string[forced.Count];
                forced.CopyTo(stillForced);
                foreach (string id in stillForced)
                {
                    WorldDatabase.CellDef cell = WorldDatabase.CellByID(id);
                    if (cell != null && PlayerInside(cell, pos)) forced.Remove(id);
                }
            }
        }

        private bool WithinDistance(WorldDatabase.CellDef cell, Vector3 p, float pad)
        {
            // Distance from a point to an AABB.
            float dx = Mathf.Max(cell.min.x - p.x, 0f, p.x - cell.max.x);
            float dy = Mathf.Max(cell.min.y - p.y, 0f, p.y - cell.max.y);
            float dz = Mathf.Max(cell.min.z - p.z, 0f, p.z - cell.max.z);
            return dx * dx + dy * dy + dz * dz <= pad * pad;
        }

        /// <summary>Force the cell containing this position to be loaded (respawn).</summary>
        public void EnsureCellForPosition(Vector3 pos)
        {
            WorldDatabase.CellDef cell = WorldDatabase.CellAt(pos);
            if (cell != null) LoadCell(cell.id);
        }

        /// <summary>Fast travel: make sure the destination cell is loaded and held.</summary>
        public void PrepareDestination(string cellId)
        {
            WorldDatabase.CellDef cell = WorldDatabase.CellByID(cellId);
            if (cell == null) return;
            forced.Add(cell.id);
            LoadCell(cell.id);
        }

        /// <summary>
        /// Fast travel: load the destination cell if needed, wait for it, then run
        /// onArrived (the caller teleports the player there). The cell keeps a forced
        /// hold until the player actually stands inside it, so he never lands in air.
        /// </summary>
        public void Travel(WorldDatabase.BonfireInfo dest, System.Action onArrived)
        {
            StartCoroutine(TravelRoutine(dest, onArrived));
        }

        private IEnumerator TravelRoutine(WorldDatabase.BonfireInfo dest, System.Action onArrived)
        {
            WorldDatabase.CellDef cell = dest != null ? WorldDatabase.CellByID(dest.cellId) : null;
            if (cell == null)
            {
                onArrived?.Invoke();
                yield break;
            }

            forced.Add(cell.id);
            if (!loaded[cell.id])
            {
                LoadCell(cell.id);
                while (pending.ContainsKey(cell.id)) yield return null;
                if (!loaded[cell.id])
                {
                    forced.Remove(cell.id);   // the load failed; don't hold a ghost
                    onArrived?.Invoke();
                    yield break;
                }
            }

            onArrived?.Invoke();
        }

        private void LoadCell(string cellId)
        {
            WorldDatabase.CellDef cell = WorldDatabase.CellByID(cellId);
            if (cell == null) return;
            if (loaded[cell.id]) return;
            if (pending.ContainsKey(cell.id)) return;

            if (player != null && PlayerInside(cell, player.position)) forced.Add(cell.id);
            loaded[cell.id] = true;      // mark now so we never double-queue
            AsyncOperation op = SceneManager.LoadSceneAsync(cell.scenePath, LoadSceneMode.Additive);
            if (op == null)
            {
                Debug.LogWarning("[WorldStreaming] Cannot load " + cell.scenePath + " (not in Build Settings?)");
                loaded[cell.id] = false;
                pending.Remove(cell.id);
                return;
            }
            pending[cell.id] = op;
            op.completed += _ => pending.Remove(cell.id);
        }

        private void UnloadCell(string cellId)
        {
            if (!loaded[cellId] || pending.ContainsKey(cellId)) return;
            loaded[cellId] = false;
            SceneManager.UnloadSceneAsync(WorldDatabase.CellByID(cellId).scenePath);
        }

        private static bool PlayerInside(WorldDatabase.CellDef cell, Vector3 p)
        {
            return p.x >= cell.min.x && p.x <= cell.max.x &&
                   p.z >= cell.min.z && p.z <= cell.max.z;
        }

        public bool IsLoaded(string cellId) => loaded.ContainsKey(cellId) && loaded[cellId];
    }
}