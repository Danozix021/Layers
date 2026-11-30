using UnityEngine;

namespace Layers.Scraper
{
    /// <summary>
    /// Placeholder look of the scraper: a circle sized to its width, brighter while scraping.
    /// </summary>
    public class ScraperView : MonoBehaviour
    {
        [Tooltip("Width and colors.")]
        [SerializeField] private ScraperSettings settings;

        [Tooltip("Used to show whether the scrape button is held.")]
        [SerializeField] private ScraperInput input;

        [Tooltip("Sprite that shows the scraper. Keep it on a child so scaling it doesn't affect the root.")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        private void LateUpdate()
        {
            float width = settings.Width;
            spriteRenderer.transform.localScale = new Vector3(width, width, 1f);
            spriteRenderer.color = input.IsHeld ? settings.HeldColor : settings.IdleColor;
        }
    }
}
