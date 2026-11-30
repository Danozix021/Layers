using Layers.Core;
using UnityEngine;

namespace Layers.Scraper
{
    /// <summary>
    /// While the scrape button is held, damages the surface along the path the scraper
    /// actually moved this frame (not the cursor's path), so the follow delay matters.
    /// Runs after ScraperMovement.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class ScraperDamage : MonoBehaviour
    {
        [Tooltip("Damage and width.")]
        [SerializeField] private ScraperSettings settings;

        [Tooltip("Whether the scrape button is held.")]
        [SerializeField] private ScraperInput input;

        [Tooltip("Where the scraper was and is this frame.")]
        [SerializeField] private ScraperMovement movement;

        [Tooltip("What gets scraped. Must implement IScrapeSurface (for example the Wall).")]
        [SerializeField] private MonoBehaviour surface;

        private IScrapeSurface target;

        private void Awake()
        {
            target = surface as IScrapeSurface;
            if (target == null)
            {
                Debug.LogError("ScraperDamage needs a Surface that implements IScrapeSurface.", this);
            }
        }

        private void Update()
        {
            if (target == null || !input.IsHeld) return;
            target.Scrape(movement.PreviousPosition, movement.Position, settings.Width * 0.5f, settings.Damage);
        }

        private void OnValidate()
        {
            if (surface != null && !(surface is IScrapeSurface))
            {
                Debug.LogWarning($"{surface.GetType().Name} does not implement IScrapeSurface.", this);
                surface = null;
            }
        }
    }
}
