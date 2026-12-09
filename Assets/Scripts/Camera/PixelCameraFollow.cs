using UnityEngine;

namespace FarmLab
{
    [RequireComponent(typeof(Camera))]
    public sealed class PixelCameraFollow : MonoBehaviour
    {
        public Transform target;
        public Rect mapBounds = new Rect(0, 0, 96, 80);
        Camera view;

        void Awake() => view = GetComponent<Camera>();

        void LateUpdate()
        {
            if (target == null) return;
            float halfHeight = view.orthographicSize;
            float halfWidth = halfHeight * view.aspect;
            // Clamp by the visible viewport, then snap to the same 16 PPU grid as the art.
            float x = mapBounds.width <= halfWidth * 2 ? mapBounds.center.x :
                Mathf.Clamp(target.position.x, mapBounds.xMin + halfWidth, mapBounds.xMax - halfWidth);
            float y = mapBounds.height <= halfHeight * 2 ? mapBounds.center.y :
                Mathf.Clamp(target.position.y + 1.5f, mapBounds.yMin + halfHeight, mapBounds.yMax - halfHeight);
            transform.position = new Vector3(Mathf.Round(x * 16) / 16, Mathf.Round(y * 16) / 16, -10);
        }
    }
}
