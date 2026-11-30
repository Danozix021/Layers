using UnityEngine;

namespace Layers.Scraper
{
    /// <summary>
    /// All tuning for the scraper: how it follows the cursor, its stats and its placeholder look.
    /// Read every frame, so edits apply immediately in Play mode.
    /// </summary>
    [CreateAssetMenu(fileName = "ScraperSettings", menuName = "Layers/Scraper/Scraper Settings")]
    public class ScraperSettings : ScriptableObject
    {
        [Header("Follow")]
        [Tooltip("Roughly how long the scraper takes to catch up with the cursor, in seconds. " +
                 "Higher feels heavier; lower feels snappier.")]
        [SerializeField, Range(0.005f, 0.5f)] private float followSmoothTime = 0.08f;

        [Tooltip("Top speed of the scraper in world units per second. Set high to never cap it.")]
        [SerializeField, Min(0.1f)] private float maxFollowSpeed = 200f;

        [Header("Stats")]
        [Tooltip("Diameter of the area the scraper covers, in world units.")]
        [SerializeField, Min(0.01f)] private float width = 0.8f;

        [Header("Look (visual only)")]
        [Tooltip("Scraper color while the button is up.")]
        [SerializeField] private Color idleColor = new Color(1f, 1f, 1f, 0.35f);

        [Tooltip("Scraper color while scraping.")]
        [SerializeField] private Color heldColor = new Color(1f, 0.85f, 0.3f, 0.9f);

        public float FollowSmoothTime => followSmoothTime;
        public float MaxFollowSpeed => maxFollowSpeed;
        public float Width => width;
        public Color IdleColor => idleColor;
        public Color HeldColor => heldColor;
    }
}
