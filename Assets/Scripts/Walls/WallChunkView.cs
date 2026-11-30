using UnityEngine;

namespace Layers.Walls
{
    /// <summary>
    /// Placeholder look of one chunk on one layer: fades toward its damaged color and shrinks as it loses HP.
    /// </summary>
    public class WallChunkView : MonoBehaviour
    {
        [Tooltip("Sprite that shows this chunk.")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        private Color freshColor;
        private Color damagedColor;
        private float fullSize;
        private float minScale;

        public void Configure(Vector2 localPosition, float size, Color fresh, Color damaged,
            float minDamagedScale, int sortingOrder)
        {
            transform.localPosition = localPosition;
            fullSize = size;
            freshColor = fresh;
            damagedColor = damaged;
            minScale = minDamagedScale;
            spriteRenderer.sortingOrder = sortingOrder;
        }

        /// <summary>Shows remaining HP, from 1 (full) to 0 (about to break).</summary>
        public void SetHealth(float fraction)
        {
            fraction = Mathf.Clamp01(fraction);
            spriteRenderer.color = Color.Lerp(damagedColor, freshColor, fraction);
            float scale = fullSize * Mathf.Lerp(minScale, 1f, fraction);
            transform.localScale = new Vector3(scale, scale, 1f);
        }

        private void Reset() => spriteRenderer = GetComponent<SpriteRenderer>();
    }
}
