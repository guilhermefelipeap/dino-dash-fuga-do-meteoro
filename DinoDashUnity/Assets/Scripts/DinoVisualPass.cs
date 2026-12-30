using UnityEngine;
using UnityEngine.Rendering;

namespace DinoDash
{
    // Cosmetic layer. The controller resets the pivot each Update.
    public sealed class DinoVisualPass : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var game = Object.FindFirstObjectByType<DinoGameManager>();
            if (game && !game.GetComponent<DinoVisualPass>())
                game.gameObject.AddComponent<DinoVisualPass>();
        }

        const int Steps = 64;
        const int Width = 6;
        Mesh flow;
        Material molten;
        GameObject banks;
        readonly Vector3[] points = new Vector3[2 * Steps * Width];
        readonly Color32[] colors = new Color32[2 * Steps * Width];
        float phase, travel, impact;
        bool airborne;
        DinoGameManager game;

        void Start()
        {
            game = GetComponent<DinoGameManager>();
            // Use an existing URP material shader, keeping the pass optional on other pipelines.
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (!shader || !shader.isSupported) return;
            molten = new Material(shader);
            molten.SetColor("_BaseColor", Color.white);
            banks = new GameObject("DinoDash - molten banks", typeof(MeshFilter), typeof(MeshRenderer));
            banks.transform.SetParent(transform, false);
            var renderer = banks.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = molten;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            flow = new Mesh { name = "DinoDash Lava" };
            flow.MarkDynamic();
            banks.GetComponent<MeshFilter>().sharedMesh = flow;
            var indices = new int[12 * (Steps - 1) * (Width - 1)];
            int n = 0;
            for (int side = 0; side < 2; side++)
            for (int z = 0; z < Steps - 1; z++)
            for (int x = 0; x < Width - 1; x++)
            {
                int a = (side * Steps + z) * Width + x;
                indices[n++] = a; indices[n++] = a + Width; indices[n++] = a + 1;
                indices[n++] = a + 1; indices[n++] = a + Width; indices[n++] = a + Width + 1;
            }
            RefreshFlow();
            flow.triangles = indices;
            flow.bounds = new Bounds(new Vector3(0,-1,23), new Vector3(24,3,66));
            banks.SetActive(false);
        }

        void RefreshFlow()
        {
            for (int i = 0; i < points.Length; i++)
            {
                int side = i / (Steps * Width);
                int col = i % Width;
                float x = (side == 0 ? -10.4f : 4.15f) + col * 1.25f;
                float z = i / Width % Steps - 8;
                float u = z + travel;
                float wave = Mathf.Sin(u * .82f + x * 2.1f) + .5f * Mathf.Sin(u * 1.9f - x);
                points[i] = new Vector3(x, -1.35f + .095f * wave, z);
                float hot = Mathf.SmoothStep(0, 1, .42f + wave * .48f);
                colors[i] = Color.Lerp(new Color(.42f,.035f,.012f), new Color(1,.55f,.055f), hot);
            }
            flow.vertices = points;
            flow.colors32 = colors;
        }

        void LateUpdate()
        {
            var p = game.Player;
            bool active = p && game.State == GameState.Playing;
            if (banks && game.State == GameState.Title) banks.SetActive(false);
            if (!active)
            {
                if (game.State == GameState.Title) { airborne = false; impact = 0; }
                return;
            }
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            if (banks)
            {
                if (!banks.activeSelf) banks.SetActive(true);
                travel += dt * game.WorldSpeed * .65f;
                RefreshFlow();
            }
            if (!p.enabled || !p.gameObject.activeInHierarchy || !p.VisualPivot || p.IsFallingInLava) return;
            phase += dt * game.WorldSpeed * .94f;
            if (airborne && p.IsGrounded) impact = 1;
            airborne = !p.IsGrounded;
            impact = Mathf.MoveTowards(impact, 0, dt * 5);
            float swing = Mathf.Sin(phase);
            float pitch = 0, roll = 0, yaw = 0;
            if (!p.IsSliding)
            {
                switch (p.SelectedDinoIndex)
                {
                    case 0: pitch = 2 * impact + (p.IsSmashing ? 3 : 0); break;
                    case 1: yaw = 2.6f * swing; roll = -1.5f * swing; break;
                    case 2: pitch = 4 * impact + (p.IsSmashing ? 5 : 1); break;
                    case 3: yaw = 3 * Mathf.Sin(phase - .7f); pitch = 6 * impact; break;
                    case 4: roll = p.IsGliding ? 5 * Mathf.Sin(phase * .24f) : 2 * swing; break;
                }
            }
            p.VisualPivot.localRotation *= Quaternion.Euler(pitch, yaw, roll);
        }

        void OnDestroy()
        {
            if (banks) Destroy(banks);
            if (flow) Destroy(flow);
            if (molten) Destroy(molten);
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("Dino Dash/Capturar tela em Play Mode")]
        static void Capture()
        {
            if (!Application.isPlaying) { Debug.LogWarning("Entre em Play Mode primeiro."); return; }
            string dir = System.IO.Path.Combine(Application.persistentDataPath, "DinoReview");
            System.IO.Directory.CreateDirectory(dir);
            string path = System.IO.Path.Combine(dir, System.DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("Captura solicitada em " + path);
        }
#endif
    }
}
