using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DinoDash
{
    /// <summary>
    /// Studio-grade Game Feel & Visual Polish controller (inspired by Claude-Code-Game-Studios):
    /// - Altitude-responsive grounded contact shadow under the dinosaur for razor-sharp 3D jump depth
    /// - Dynamic URP Post-Processing (Chromatic Aberration + Bloom boost on Dash/Frenzy, Vignette pulse on Tension)
    /// - High-speed ribbon trail during Dash, Frenzy, and Double Jump
    /// Zero per-frame GC allocations.
    /// </summary>
    public class DinoStudioJuice : MonoBehaviour
    {
        public DinoGameManager GameManager;
        public DinoPlayerController Player;
        public Volume GlobalVolume;
        public Transform ContactShadow;
        public Renderer ContactShadowRenderer;
        public TrailRenderer SpeedTrail;

        private ChromaticAberration _chromatic;
        private Vignette _vignette;
        private Bloom _bloom;
        private MaterialPropertyBlock _shadowMpb;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private void Awake()
        {
            _shadowMpb = new MaterialPropertyBlock();
            if (GlobalVolume != null && GlobalVolume.profile != null)
            {
                if (!GlobalVolume.profile.TryGet(out _chromatic))
                    _chromatic = GlobalVolume.profile.Add<ChromaticAberration>(true);
                GlobalVolume.profile.TryGet(out _vignette);
                GlobalVolume.profile.TryGet(out _bloom);
            }
        }

        private void LateUpdate()
        {
            if (GameManager == null || Player == null) return;
            float dt = Time.deltaTime;

            UpdateContactShadow();
            UpdateSpeedTrail();
            UpdatePostProcessJuice(dt);
        }

        private void UpdateContactShadow()
        {
            if (ContactShadow == null) return;
            Vector3 p = Player.transform.position;
            float height = Mathf.Max(0f, p.y);
            float floorY = (GameManager.World != null && GameManager.State == GameState.Playing)
                ? Mathf.Max(0f, GameManager.World.GetSupportSurfaceHeight(p.x, p.z, height))
                : 0f;
            float altitude = Mathf.Max(0f, height - floorY);

            ContactShadow.position = new Vector3(p.x, floorY + 0.03f, p.z);
            float scale = Mathf.Lerp(1.65f, 0.72f, Mathf.Clamp01(altitude / 5.5f));
            ContactShadow.localScale = new Vector3(scale, 0.01f, scale * 1.35f);

            if (ContactShadowRenderer != null)
            {
                float alpha = Mathf.Lerp(0.58f, 0.16f, Mathf.Clamp01(altitude / 5.5f));
                _shadowMpb.SetColor(BaseColorId, new Color(0.04f, 0.05f, 0.07f, alpha));
                ContactShadowRenderer.SetPropertyBlock(_shadowMpb);
            }
        }

        private void UpdateSpeedTrail()
        {
            if (SpeedTrail == null) return;
            bool active = GameManager.State == GameState.Playing &&
                          (Player.IsSmashing || Player.FrenzyTimer > 0f || !Player.IsGrounded);
            SpeedTrail.emitting = active;
        }

        private void UpdatePostProcessJuice(float dt)
        {
            bool playing = GameManager.State == GameState.Playing;
            bool highEnergy = playing && (Player.IsSmashing || Player.FrenzyTimer > 0f);
            float tension = playing ? GameManager.ShockwaveTension : 0f;

            if (_chromatic != null)
            {
                _chromatic.active = true;
                float targetChroma = highEnergy ? 0.38f : Mathf.Lerp(0f, 0.12f, tension);
                _chromatic.intensity.Override(Mathf.Lerp(_chromatic.intensity.value, targetChroma, dt * 8f));
            }

            if (_bloom != null)
            {
                float targetBloom = highEnergy ? 0.72f : 0.36f;
                _bloom.intensity.Override(Mathf.Lerp(_bloom.intensity.value, targetBloom, dt * 6f));
            }

            if (_vignette != null)
            {
                float pulse = (tension > 0.35f) ? Mathf.Sin(Time.time * 7f) * 0.04f : 0f;
                float targetVig = playing ? Mathf.Clamp(0.24f + tension * 0.22f + pulse, 0.22f, 0.50f) : 0.22f;
                _vignette.intensity.Override(Mathf.Lerp(_vignette.intensity.value, targetVig, dt * 6f));
            }
        }
    }
}
