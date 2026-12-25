using System;
using UnityEngine;

namespace Layers.Walls
{
    /// <summary>
    /// One wall material (cheap paper, vinyl, plaster...). Materials differ only in HP, value and look.
    /// Deeper materials should have more HP and more value.
    /// </summary>
    [CreateAssetMenu(fileName = "WallMaterial", menuName = "Layers/Walls/Wall Material")]
    public class WallMaterialDefinition : ScriptableObject
    {
        [Tooltip("Name of the material, for designers now and the player later.")]
        [SerializeField] private string displayName = "New Material";

        [Tooltip("HP of one chunk of this material.")]
        [SerializeField, Min(0.01f)] private float chunkHp = 10f;

        [Tooltip("Money paid for each chunk of this material that is removed, " +
                 "including leftovers cleared automatically when the layer is finished.")]
        [SerializeField, Min(0f)] private float chunkValue = 1f;

        [Header("Placeholder look")]
        [Tooltip("Chunk color at full HP.")]
        [SerializeField] private Color freshColor = Color.white;

        [Tooltip("Chunk color just before it breaks away.")]
        [SerializeField] private Color damagedColor = Color.gray;

        /// <summary>Raised when any material is edited in the Inspector, so a playing wall can refresh.</summary>
        public static event Action AnyChanged;

        public string DisplayName => displayName;
        public float ChunkHp => chunkHp;
        public float ChunkValue => chunkValue;
        public Color FreshColor => freshColor;
        public Color DamagedColor => damagedColor;

        private void OnValidate() => AnyChanged?.Invoke();
    }
}
