using UnityEngine;

namespace Layers.Scraper
{
    /// <summary>
    /// Eases the scraper toward the cursor with a critically damped spring (SmoothDamp),
    /// so it feels weighted instead of lagging. It always follows; damage is handled elsewhere.
    /// </summary>
    public class ScraperMovement : MonoBehaviour
    {
        [Tooltip("Follow tuning.")]
        [SerializeField] private ScraperSettings settings;

        [Tooltip("Where to read the cursor position from.")]
        [SerializeField] private ScraperInput input;

        private Vector2 velocity;
        private bool placed;

        /// <summary>Scraper position at the start of this frame's move, for sweeping the path it took.</summary>
        public Vector2 PreviousPosition { get; private set; }

        public Vector2 Position => transform.position;
        public Vector2 Velocity => velocity;

        private void Update()
        {
            Vector2 target = input.PointerWorldPosition;

            // Start on the cursor instead of sliding in from the scene origin.
            if (!placed)
            {
                placed = true;
                SetPosition(target);
                PreviousPosition = target;
                return;
            }

            PreviousPosition = transform.position;
            Vector2 next = Vector2.SmoothDamp(PreviousPosition, target, ref velocity,
                settings.FollowSmoothTime, settings.MaxFollowSpeed, Time.deltaTime);
            SetPosition(next);
        }

        private void SetPosition(Vector2 position)
        {
            transform.position = new Vector3(position.x, position.y, transform.position.z);
        }
    }
}
