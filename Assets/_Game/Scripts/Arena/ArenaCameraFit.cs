using UnityEngine;

namespace Brawlkin.Game
{
    // Keeps the whole arena floor on screen on any phone shape.
    // The arena art is 9:16 and 10 units tall. On a taller phone (e.g. 9:19.5) the camera
    // zooms out just enough to keep the floor width, and the camera background color
    // fills the thin strips above and below the art.
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public class ArenaCameraFit : MonoBehaviour
    {
        [Tooltip("World units that must always fit vertically (arena art height).")]
        public float minVisibleHeight = 10f;

        [Tooltip("World units that must always fit horizontally (floor width plus a little edge).")]
        public float minVisibleWidth = 5.2f;

        Camera cam;

        void OnEnable() => cam = GetComponent<Camera>();

        void LateUpdate()
        {
            if (cam == null || !cam.orthographic) return;
            float aspect = Mathf.Max(0.01f, cam.aspect);
            cam.orthographicSize = Mathf.Max(minVisibleHeight * 0.5f, minVisibleWidth * 0.5f / aspect);
        }
    }
}
