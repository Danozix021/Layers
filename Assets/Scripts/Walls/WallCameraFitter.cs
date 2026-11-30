using UnityEngine;

namespace Layers.Walls
{
    /// <summary>
    /// Keeps an orthographic camera centered on the wall and zoomed so the wall fills the screen,
    /// minus the margin in WallSettings. Follows window resizes and live tuning.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class WallCameraFitter : MonoBehaviour
    {
        [Tooltip("Wall to frame.")]
        [SerializeField] private Wall wall;

        private Camera cam;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;
        }

        private void LateUpdate()
        {
            if (wall == null || wall.State == null) return;

            Vector2 size = wall.Size;
            float fill = 1f - 2f * wall.Settings.ScreenMargin;
            float halfHeightForHeight = size.y * 0.5f / fill;
            float halfHeightForWidth = size.x * 0.5f / fill / cam.aspect;
            cam.orthographicSize = Mathf.Max(halfHeightForHeight, halfHeightForWidth);

            Vector2 center = wall.Center;
            transform.position = new Vector3(center.x, center.y, transform.position.z);
        }
    }
}
