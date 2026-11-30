using System;
using System.Collections.Generic;
using Layers.Core;
using UnityEngine;

namespace Layers.Walls
{
    /// <summary>
    /// Wall gameplay logic: builds the WallState from WallSettings and applies damage.
    /// No visuals here. WallView listens to the events below.
    /// The wall is centered on this transform; rotation and scale are not supported.
    /// </summary>
    public class Wall : MonoBehaviour, IScrapeSurface
    {
        // Safety cap on sweep samples per call, in case the scraper jumps a huge distance in one frame.
        private const int MaxSweepSteps = 512;

        [Tooltip("Grid, layer stack and look of this wall.")]
        [SerializeField] private WallSettings settings;

        /// <summary>The wall was rebuilt from scratch (new grid or layer stack).</summary>
        public event Action Rebuilt;

        /// <summary>Only visual tuning changed (colors, chunk size...). State is unchanged.</summary>
        public event Action AppearanceChanged;

        /// <summary>A chunk lost HP: cell, layer, remaining HP fraction (0..1).</summary>
        public event Action<int, int, float> ChunkDamaged;

        /// <summary>A chunk reached zero HP: cell, layer that was cleared.</summary>
        public event Action<int, int> ChunkCleared;

        private readonly List<WallMaterialDefinition> layers = new List<WallMaterialDefinition>();
        private readonly List<float> maxHp = new List<float>();
        private int builtColumns;
        private int builtRows;
        private bool tuningChanged;

        // Cleared chunks per layer. Derived from State (see RecountProgress), so it never needs saving.
        private int[] clearedCounts = Array.Empty<int>();

        /// <summary>
        /// The only layer that can take damage: the topmost layer that isn't finished.
        /// Equals LayerCount once every layer is finished.
        /// </summary>
        public int ActiveLayer { get; private set; }

        public WallSettings Settings => settings;
        public WallState State { get; private set; }
        public int LayerCount => layers.Count;
        public float ChunkSize => settings.ChunkSize;

        public Vector2 Size => State == null
            ? Vector2.zero
            : new Vector2(State.Columns, State.Rows) * settings.ChunkSize;

        public Vector2 Center => transform.position;
        public Vector2 BottomLeft => Center - Size * 0.5f;

        public WallMaterialDefinition GetLayer(int layer) => layers[layer];
        public float GetMaxHp(int layer) => maxHp[layer];

        private void Awake() => Build();

        private void OnEnable()
        {
            if (settings != null) settings.Changed += OnTuningChanged;
            WallMaterialDefinition.AnyChanged += OnTuningChanged;
        }

        private void OnDisable()
        {
            if (settings != null) settings.Changed -= OnTuningChanged;
            WallMaterialDefinition.AnyChanged -= OnTuningChanged;
        }

        /// <summary>Rebuilds the wall at full HP from the current settings.</summary>
        [ContextMenu("Rebuild Wall")]
        public void Build()
        {
            if (settings == null)
            {
                Debug.LogError("Wall has no WallSettings assigned.", this);
                return;
            }

            layers.Clear();
            maxHp.Clear();
            IReadOnlyList<WallMaterialDefinition> source = settings.Layers;
            for (int i = 0; i < source.Count; i++)
            {
                if (source[i] == null) continue;
                layers.Add(source[i]);
                maxHp.Add(source[i].ChunkHp);
            }

            builtColumns = settings.Columns;
            builtRows = settings.Rows;
            State = new WallState(builtColumns, builtRows, maxHp.ToArray());
            RecountProgress();
            Rebuilt?.Invoke();
        }

        /// <summary>Damages the topmost remaining layer of a cell. Returns true if that layer was cleared.</summary>
        public bool ApplyDamage(int cell, float amount)
        {
            if (State == null || amount <= 0f || ActiveLayer >= layers.Count) return false;

            // Deeper layers showing through gaps are locked until the active layer is finished.
            int layer = State.GetTopLayer(cell);
            if (layer != ActiveLayer) return false;

            float hp = Mathf.Max(0f, State.GetHp(layer, cell) - amount);
            State.SetHp(layer, cell, hp);
            ChunkDamaged?.Invoke(cell, layer, hp / maxHp[layer]);

            if (hp > 0f) return false;
            ChunkCleared?.Invoke(cell, layer);
            clearedCounts[layer]++;
            TryFinishActiveLayer();
            return true;
        }

        // Once enough of the active layer is removed, clears its leftovers and unlocks the layer below.
        private void TryFinishActiveLayer()
        {
            if (State == null || ActiveLayer >= layers.Count) return;

            int cellCount = State.CellCount;
            int required = Mathf.Clamp(Mathf.CeilToInt(settings.LayerFinishThreshold * cellCount), 1, cellCount);
            int layer = ActiveLayer;
            if (clearedCounts[layer] < required) return;

            for (int cell = 0; cell < cellCount; cell++)
            {
                if (State.GetHp(layer, cell) <= 0f) continue;
                State.SetHp(layer, cell, 0f);
                ChunkCleared?.Invoke(cell, layer);
            }

            clearedCounts[layer] = cellCount;
            ActiveLayer = layer + 1;
        }

        // Rebuilds cleared counts and the active layer from State.
        private void RecountProgress()
        {
            clearedCounts = new int[layers.Count];
            ActiveLayer = layers.Count;

            for (int layer = layers.Count - 1; layer >= 0; layer--)
            {
                int cleared = 0;
                for (int cell = 0; cell < State.CellCount; cell++)
                {
                    if (State.GetHp(layer, cell) <= 0f) cleared++;
                }

                clearedCounts[layer] = cleared;
                if (cleared < State.CellCount) ActiveLayer = layer;
            }
        }

        /// <summary>
        /// Sweeps a round scraper head along a path. Damage is per distance travelled, so one full
        /// pass over a chunk deals the same damage at any speed, and holding still deals none.
        /// </summary>
        public void Scrape(Vector2 from, Vector2 to, float radius, float damagePerUnit)
        {
            if (State == null || radius <= 0f || damagePerUnit <= 0f) return;

            float distance = Vector2.Distance(from, to);
            if (distance <= 0f) return;

            // Sample often enough that no chunk is skipped between samples.
            float maxStep = Mathf.Max(0.001f, Mathf.Min(settings.ChunkSize, radius) * 0.5f);
            int steps = Mathf.Clamp(Mathf.CeilToInt(distance / maxStep), 1, MaxSweepSteps);
            float damagePerStep = damagePerUnit * distance / steps;

            for (int i = 0; i < steps; i++)
            {
                Vector2 point = Vector2.Lerp(from, to, (i + 0.5f) / steps);
                DamageCircle(point, radius, damagePerStep);
            }
        }

        // Damages every cell whose square overlaps the circle.
        private void DamageCircle(Vector2 worldCenter, float radius, float amount)
        {
            float size = settings.ChunkSize;
            Vector2 local = worldCenter - BottomLeft;

            int minColumn = Mathf.Max(0, Mathf.FloorToInt((local.x - radius) / size));
            int maxColumn = Mathf.Min(State.Columns - 1, Mathf.FloorToInt((local.x + radius) / size));
            int minRow = Mathf.Max(0, Mathf.FloorToInt((local.y - radius) / size));
            int maxRow = Mathf.Min(State.Rows - 1, Mathf.FloorToInt((local.y + radius) / size));
            float radiusSquared = radius * radius;

            for (int row = minRow; row <= maxRow; row++)
            {
                float closestY = Mathf.Clamp(local.y, row * size, (row + 1) * size);
                float dy = local.y - closestY;

                for (int column = minColumn; column <= maxColumn; column++)
                {
                    float closestX = Mathf.Clamp(local.x, column * size, (column + 1) * size);
                    float dx = local.x - closestX;
                    if (dx * dx + dy * dy > radiusSquared) continue;

                    ApplyDamage(State.CellIndex(column, row), amount);
                }
            }
        }

        // Called from OnValidate, where creating or destroying objects is not allowed, so defer to Update.
        private void OnTuningChanged() => tuningChanged = true;

        private void Update()
        {
            if (!tuningChanged || State == null) return;
            tuningChanged = false;

            if (StructureChanged())
            {
                Build();
                return;
            }

            // A lowered finish threshold may already be met.
            TryFinishActiveLayer();
            AppearanceChanged?.Invoke();
        }

        // True when the grid, the layer stack or any layer's HP no longer matches what was built.
        private bool StructureChanged()
        {
            if (settings.Columns != builtColumns || settings.Rows != builtRows) return true;

            IReadOnlyList<WallMaterialDefinition> source = settings.Layers;
            int built = 0;
            for (int i = 0; i < source.Count; i++)
            {
                WallMaterialDefinition material = source[i];
                if (material == null) continue;
                if (built >= layers.Count || layers[built] != material) return true;
                if (!Mathf.Approximately(maxHp[built], material.ChunkHp)) return true;
                built++;
            }
            return built != layers.Count;
        }
    }
}
