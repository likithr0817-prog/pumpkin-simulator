using UnityEngine;

namespace PumpkinSim
{
    // Orbits the pumpkin while the right mouse button is held. No walking, no zoom.
    public class LookCamera : MonoBehaviour
    {
        public bool autoRotate;
        const float Distance = 4f;
        float yaw = 0f, pitch = 14f, turned;
        static readonly Vector3 Target = new Vector3(0, 0.42f, 0);

        void Start()
        {
            var cam = GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = autoRotate ? 48f : 55f;
            cam.farClipPlane = 250f;
            Apply();
        }

        // IMGUI events work with either of Unity's input backends.
        void OnGUI()
        {
            if (autoRotate) return;
            Event e = Event.current;
            if (e.type == EventType.MouseDrag && e.button == 1)
            {
                float dx = e.delta.x * Settings.Sensitivity;
                yaw += dx;
                turned += Mathf.Abs(dx);
                pitch = Mathf.Clamp(pitch + e.delta.y * Settings.Sensitivity, 4f, 50f);
                if (turned >= 360f) Achievements.Unlock(2);
            }
        }

        void LateUpdate()
        {
            if (autoRotate) yaw += Time.deltaTime * 2.5f;
            Apply();
        }

        void Apply()
        {
            Quaternion q = Quaternion.Euler(pitch, yaw, 0);
            transform.SetPositionAndRotation(Target - q * Vector3.forward * Distance, q);
        }
    }
}
