using System;
using System.Collections.Generic;
using UnityEngine;

namespace Layers.Walls
{
    /// <summary>
    /// All tuning for one wall: grid, layer stack and placeholder feedback.
    /// </summary>
    [CreateAssetMenu(fileName = "WallSettings", menuName = "Layers/Walls/Wall Settings")]
    public class WallSettings : ScriptableObject
    {
        [Header("Grid")]
        [Tooltip("Number of chunks across the wall.")]
        [SerializeField, Min(1)] private int columns = 16;

        [Tooltip("Number of chunks down the wall.")]
        [SerializeField, Min(1)] private int rows = 9;

        [Tooltip("Width and height of one chunk in world units.")]
        [SerializeField, Min(0.05f)] private float chunkSize = 1f;

        [Tooltip("Visual gap between chunks in world units. Does not affect hit detection.")]
        [SerializeField, Min(0f)] private float chunkGap = 0.04f;

        [Header("Layers")]
        [Tooltip("Layer stack, top layer first. Empty slots are skipped.")]
        [SerializeField] private WallMaterialDefinition[] layers = Array.Empty<WallMaterialDefinition>();

        [Header("Progress")]
        [Tooltip("Fraction of a layer's chunks that must be removed to finish it. When reached, the layer's " +
                 "leftover chunks clear automatically and the layer below can be scraped. " +
                 "Until then, the layer below takes no damage.")]
        [SerializeField, Range(0.1f, 1f)] private float layerFinishThreshold = 0.95f;

        [Header("Look (visual only)")]
        [Tooltip("Color shown where every layer has been scraped away.")]
        [SerializeField] private Color bareWallColor = new Color(0.35f, 0.33f, 0.30f);

        [Tooltip("Chunk scale just before it breaks away (1 = no shrinking).")]
        [SerializeField, Range(0.1f, 1f)] private float minDamagedScale = 0.85f;

        [Tooltip("Empty space around the wall, as a fraction of the screen on each side.")]
        [SerializeField, Range(0f, 0.3f)] private float screenMargin = 0.03f;

        /// <summary>Raised when this asset is edited in the Inspector.</summary>
        public event Action Changed;

        public int Columns => columns;
        public int Rows => rows;
        public float ChunkSize => chunkSize;
        public float ChunkGap => chunkGap;
        public IReadOnlyList<WallMaterialDefinition> Layers => layers;
        public float LayerFinishThreshold => layerFinishThreshold;
        public Color BareWallColor => bareWallColor;
        public float MinDamagedScale => minDamagedScale;
        public float ScreenMargin => screenMargin;

        private void OnValidate() => Changed?.Invoke();
    }
}
