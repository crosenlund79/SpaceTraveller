using HumanityScattered.Data;
using HumanityScattered.Fx;
using HumanityScattered.Space;
using UnityEngine;

namespace HumanityScattered.Ships
{
    public enum FoldState { Idle, Plotting, Aligning, Charging, Folded, Leaving }

    /// <summary>
    /// Travel between stars. People cannot solve a fold: the ship's companion plots it, turns the ship and closes the
    /// fold. This class only runs the sequence and the tunnel; the game exchanges the star system while it is closed.
    /// </summary>
    public sealed class FoldDrive : MonoBehaviour
    {
        public const float PlotSeconds = 6, ChargeSeconds = 4, ShortestTransit = 9;
        public FoldState State { get; private set; } public StarSystemDefinition Destination { get; private set; } public float Timer { get; private set; } public float Closed { get; private set; }
        /// <summary>0..1 through the current step, for displays.</summary>
        public float Progress => State == FoldState.Plotting ? Timer / PlotSeconds : State == FoldState.Charging ? Timer / ChargeSeconds : State == FoldState.Folded ? Mathf.Min(1, Timer / ShortestTransit) : 0;
        public bool Busy => State != FoldState.Idle; public bool InTunnel => State == FoldState.Folded || State == FoldState.Leaving;
        public event System.Action<FoldState> Changed;
        /// <summary>Set by the game once the other system stands.</summary>
        public bool arrivalReady; Transform shell; Material mat; Vector3 heading; Light glow;

        public void Init(GameAssets a)
        {
            mat = new Material(a.fold); shell = ShipEffects.Render("Fold", transform, SolarSystemView.SphereMesh(32), mat); shell.localScale = Vector3.one * 900; shell.gameObject.SetActive(false);
            glow = new GameObject("Fold light").AddComponent<Light>(); glow.transform.SetParent(transform, false); glow.type = LightType.Point; glow.range = 260; glow.color = new Color(0.45f, 0.75f, 1); glow.shadows = LightShadows.None; glow.enabled = false;
        }

        void Set(FoldState s) { State = s; Timer = 0; Changed?.Invoke(s); }
        public void Begin(StarSystemDefinition to, Vector3 towards) { if (Busy) return; Destination = to; heading = towards.normalized; Set(FoldState.Plotting); }
        public void Cancel() { if (State == FoldState.Plotting || State == FoldState.Aligning || State == FoldState.Charging) Set(FoldState.Idle); }

        public void Tick(PlayerShip ship, float dt)
        {
            Timer += dt;
            switch (State)
            {
                case FoldState.Plotting: if (Timer >= PlotSeconds) Set(FoldState.Aligning); break;
                case FoldState.Aligning: if (Turn(ship, dt) < 0.4f && ship.Speed < 4 || Timer > 25) Set(FoldState.Charging); break;
                case FoldState.Charging: Turn(ship, dt); if (Timer >= ChargeSeconds) { arrivalReady = false; ship.state.velocity = 0; Set(FoldState.Folded); } break;
                case FoldState.Folded: if (arrivalReady && Timer >= ShortestTransit) Set(FoldState.Leaving); break;
                case FoldState.Leaving: if (Closed <= 0) Set(FoldState.Idle); break;
            }
            Closed = Mathf.MoveTowards(Closed, State == FoldState.Folded ? 1 : 0, dt / (State == FoldState.Folded ? 1.3f : 1.8f)); bool on = Closed > 0; if (shell.gameObject.activeSelf != on) { shell.gameObject.SetActive(on); glow.enabled = on; } if (!on) return;
            shell.SetPositionAndRotation(ship.transform.position, Quaternion.LookRotation(ship.transform.forward, ship.transform.up)); mat.SetFloat("_Open", Closed); mat.SetFloat("_Rush", 1.6f); glow.transform.position = ship.transform.TransformPoint(new Vector3(0, 14, 60)); glow.intensity = Closed * (5200 + 1300 * Mathf.Sin(Time.time * 3.1f) * Mathf.Sin(Time.time * 7.3f));
        }

        /// <summary>The companion has the helm: brakes and turns the bow towards the destination star. Returns the angle left.</summary>
        float Turn(PlayerShip ship, float dt)
        {
            var want = Quaternion.LookRotation(heading, ship.transform.up); float left = Quaternion.Angle(ship.transform.rotation, want), rate = Mathf.Min(ship.tuning.pitchRate * 0.6f, 4 + left * 1.4f) * Mathf.Clamp01(Timer * 0.8f + (State == FoldState.Charging ? 1 : 0));
            ship.transform.rotation = Quaternion.RotateTowards(ship.transform.rotation, want, rate * dt); ship.state.rotation = ship.transform.rotation; ship.state.velocity = (Unity.Mathematics.float3)Vector3.MoveTowards(ship.state.velocity, Vector3.zero, ship.tuning.braking * dt); ship.transform.position += (Vector3)ship.state.velocity * dt; return left;
        }
        void OnDestroy() { if (mat) Destroy(mat); }
    }
}
