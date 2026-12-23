using HumanityScattered.Ships;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HumanityScattered.Player
{
    public enum ViewMode { Walking, Cockpit, Chase, Inspect }

    /// <summary>One camera, four viewpoints. All of them hang off the ship, so origin shifts are invisible.</summary>
    public sealed class CameraRig : MonoBehaviour
    {
        public Camera cam; public ViewMode mode; public float baseFov = 68, shakeScale = 1, chaseDistance = 25;
        PlayerShip ship; InteriorWalker walker; Quaternion chaseRot = Quaternion.identity; Vector3 sway, swayVel; float shake, fov, seatBlend = 1; Vector3 seatFromPos; Quaternion seatFromRot;
        public Vector2 freeLook; Vector2 freeLookSmooth; public float inspectYaw = 150, inspectPitch = 25, inspectDistance = 6, inspectLift = 0.35f; public Transform inspectTarget; float chaseBoost;
        public bool Transitioning => seatBlend < 1;
        /// <summary>Capture tools may place the camera freely (Unity space).</summary>
        public System.Func<(Vector3 pos, Quaternion rot, float fov)> placed;

        public void Init(PlayerShip s, InteriorWalker w)
        {
            ship = s; walker = w; cam = gameObject.AddComponent<Camera>(); cam.nearClipPlane = 0.045f; cam.eventMask = 0; /* no OnMouse events: avoids a pointless raycast per frame */ cam.farClipPlane = 100000; cam.allowHDR = true; cam.allowMSAA = true; cam.fieldOfView = fov = baseFov; cam.clearFlags = CameraClearFlags.Skybox; cam.tag = "MainCamera";
            var d = gameObject.AddComponent<UniversalAdditionalCameraData>(); d.renderPostProcessing = true; d.requiresDepthTexture = false; d.requiresColorTexture = false; d.antialiasing = AntialiasingMode.None; d.dithering = true;
            if (!GetComponent<AudioListener>()) gameObject.AddComponent<AudioListener>(); chaseRot = s.transform.rotation;
        }

        /// <summary>Continues with another ship.</summary>
        public void Board(PlayerShip s, InteriorWalker w) { ship = s; walker = w; chaseDistance = s.def.chaseDistance; chaseRot = s.transform.rotation; seatBlend = 1; inspectTarget = null; }

        public void Shake(float a) => shake = Mathf.Min(1.4f, shake + a);

        /// <summary>Smoothly moves the head between standing and sitting.</summary>
        public void Sit(bool sitting) { seatFromPos = ship.transform.InverseTransformPoint(transform.position); seatFromRot = Quaternion.Inverse(ship.transform.rotation) * transform.rotation; seatBlend = 0; mode = sitting ? ViewMode.Cockpit : ViewMode.Walking; freeLook = freeLookSmooth = Vector2.zero; }
        public void SnapChase() => chaseRot = ship.transform.rotation;

        public void Tick(float dt)
        {
            Transform s = ship.transform; float speed = ship.Speed;
            shake = Mathf.MoveTowards(shake, 0, dt * 1.6f);
            float rumble = (ship.boosting ? 0.22f : 0) + (ship.cruise == CruiseState.Active ? 0.10f : ship.cruise == CruiseState.Spooling ? 0.20f * ship.cruiseTimer / ship.tuning.cruiseSpool : 0);
            float amp = (shake * shake + rumble) * shakeScale, tm = Time.time * 23;
            Vector3 n = new Vector3(Mathf.PerlinNoise(tm, 1) - .5f, Mathf.PerlinNoise(2, tm) - .5f, Mathf.PerlinNoise(tm, 5) - .5f) * amp;
            freeLookSmooth = Vector2.Lerp(freeLookSmooth, freeLook, 1 - Mathf.Exp(-14 * dt));
            Vector3 pos; Quaternion rot; float wantFov = baseFov;
            float rush = Mathf.Clamp01(math_InverseLerp(ship.tuning.maxSpeed * 0.6f, ship.tuning.boostSpeed, ship.cruise == CruiseState.Active ? 1e6f : speed));
            switch (mode)
            {
                case ViewMode.Walking:
                    pos = s.TransformPoint(walker.EyePosition + n * 0.04f); rot = s.rotation * walker.Look * Quaternion.Euler(n * 0.6f); break;
                case ViewMode.Cockpit:
                {
                    // The pilot's head lags behind the ship: weight you can feel without reading a dial.
                    Vector3 g = Quaternion.Inverse(s.rotation) * ship.acceleration; if (ship.cruise == CruiseState.Active) g = Vector3.zero;
                    Vector3 w = ship.state.angularVelocity;
                    Vector3 want = Vector3.ClampMagnitude(new Vector3(-g.x * 0.0009f - w.y * 0.022f, -g.y * 0.0009f + w.x * 0.018f, -g.z * 0.0011f), 0.085f);
                    sway = Vector3.SmoothDamp(sway, want, ref swayVel, 0.16f, 10, Mathf.Max(dt, 1e-4f));
                    pos = s.TransformPoint(ship.def.pilotEye + sway + n * 0.03f);
                    rot = s.rotation * Quaternion.Euler(freeLookSmooth.y, freeLookSmooth.x, 0) * Quaternion.Euler(n.x * 0.8f, n.y * 0.8f, -w.y * 2.2f + n.z);
                    wantFov += rush * 8; break;
                }
                case ViewMode.Chase:
                {
                    chaseRot = Quaternion.Slerp(chaseRot, s.rotation, 1 - Mathf.Exp(-4.2f * dt));
                    float along = Vector3.Dot(ship.acceleration, s.forward); if (ship.cruise == CruiseState.Active) along = 10;
                    chaseBoost = Mathf.Lerp(chaseBoost, Mathf.Clamp(along * 0.045f, -2.0f, 3.5f), 1 - Mathf.Exp(-3 * dt));
                    Quaternion q = chaseRot * Quaternion.Euler(freeLookSmooth.y, freeLookSmooth.x, 0);
                    pos = s.position + q * new Vector3(0, chaseDistance * 0.25f, -(chaseDistance + chaseBoost)) + s.rotation * n * 0.4f;
                    rot = q * Quaternion.Euler(6, 0, 0); wantFov = baseFov - 6 + rush * 12; break;
                }
                default:
                {
                    Vector3 c = inspectTarget ? inspectTarget.position : s.position;
                    rot = s.rotation * Quaternion.Euler(inspectPitch, inspectYaw, 0); pos = c + s.up * inspectLift - rot * Vector3.forward * inspectDistance; wantFov = 45; break;
                }
            }
            if (seatBlend < 1)
            {
                seatBlend = Mathf.Min(1, seatBlend + dt / 0.85f); float k = Mathf.SmoothStep(0, 1, seatBlend);
                pos = Vector3.Lerp(s.TransformPoint(seatFromPos), pos, k); rot = Quaternion.Slerp(s.rotation * seatFromRot, rot, k);
            }
            if (placed != null) { var c = placed(); transform.SetPositionAndRotation(c.pos, c.rot); cam.fieldOfView = fov = c.fov; return; }
            transform.SetPositionAndRotation(pos, rot);
            fov = Mathf.Lerp(fov, wantFov, 1 - Mathf.Exp(-(mode == ViewMode.Inspect ? 30 : 4) * dt)); cam.fieldOfView = fov;
        }

        static float math_InverseLerp(float a, float b, float v) => (v - a) / (b - a);
        public void OnShift(Vector3 d) => transform.position += d;
    }
}
