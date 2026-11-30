using UnityEngine;
using UnityEngine.InputSystem;

namespace Layers.Scraper
{
    /// <summary>
    /// Reads the scrape button and pointer position from the Input Actions asset.
    /// Runs before other scraper scripts so they see this frame's input.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class ScraperInput : MonoBehaviour
    {
        [Tooltip("Button action held to scrape (left mouse).")]
        [SerializeField] private InputActionReference scrapeAction;

        [Tooltip("Pointer position action, in screen pixels.")]
        [SerializeField] private InputActionReference pointAction;

        [Tooltip("Camera used to turn the pointer position into a world position. Uses the main camera if empty.")]
        [SerializeField] private Camera worldCamera;

        /// <summary>True while the scrape button is held.</summary>
        public bool IsHeld { get; private set; }

        /// <summary>Cursor position in world space this frame.</summary>
        public Vector2 PointerWorldPosition { get; private set; }

        private void Awake()
        {
            if (worldCamera == null) worldCamera = Camera.main;
        }

        private void OnEnable()
        {
            scrapeAction.action.Enable();
            pointAction.action.Enable();
            ReadInput();
        }

        private void OnDisable()
        {
            scrapeAction.action.Disable();
            pointAction.action.Disable();
            IsHeld = false;
        }

        private void Update() => ReadInput();

        private void ReadInput()
        {
            IsHeld = scrapeAction.action.IsPressed();
            Vector2 screen = pointAction.action.ReadValue<Vector2>();
            PointerWorldPosition = worldCamera.ScreenToWorldPoint(screen);
        }
    }
}
