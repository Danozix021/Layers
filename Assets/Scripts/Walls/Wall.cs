using System;
using System.Collections.Generic;
using UnityEngine;

namespace Layers.Walls
{
    /// <summary>
    /// Wall gameplay logic: builds the WallState from WallSettings and applies damage.
    /// No visuals here. WallView listens to the events below.
    /// The wall is centered on this transform; rotation and scale are not supported.
    /// </summary>
    public class Wall : MonoBehaviour
    {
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
            Rebuilt?.Invoke();
        }

        /// <summary>Damages the topmost remaining layer of a cell. Returns true if that layer was cleared.</summary>
        public bool ApplyDamage(int cell, float amount)
        {
            if (State == null || amount <= 0f) return false;

            int layer = State.GetTopLayer(cell);
            if (layer >= layers.Count) return false;

            float hp = Mathf.Max(0f, State.GetHp(layer, cell) - amount);
            State.SetHp(layer, cell, hp);
            ChunkDamaged?.Invoke(cell, layer, hp / maxHp[layer]);

            if (hp > 0f) return false;
            ChunkCleared?.Invoke(cell, layer);
            return true;
        }

        // Called from OnValidate, where creating or destroying objects is not allowed, so defer to Update.
        private void OnTuningChanged() => tuningChanged = true;

        private void Update()
        {
            if (!tuningChanged || State == null) return;
            tuningChanged = false;

            if (StructureChanged()) Build();
            else AppearanceChanged?.Invoke();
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
