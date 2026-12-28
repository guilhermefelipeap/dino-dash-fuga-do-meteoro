using UnityEngine;

namespace DinoDash
{
    public enum GameState
    {
        Title,
        Playing,
        Paused,
        Ended
    }

    public enum DinoId
    {
        Rexy = 0,
        Velo = 1,
        Trike = 2
    }

    public struct DinoSpec
    {
        public DinoId Id;
        public string Name;
        public string Role;
        public string Perk;
        public Color PrimaryColor;
        public float SpeedMult;
        public float JumpMult;
        public float FuryGainMult;
        public float DashDuration;
        public int SmashBonus;
        public bool StartsWithShield;
        public bool RegenShieldOnBiome;
    }

    public struct BiomeTheme
    {
        public string Name;
        public Color SkyTint;
        public Color GroundHorizonColor;
        public Color FogColor;
        public float FogDensity;
        public Color SunColor;
        public float SunIntensity;
        public Color AmbientSky;
        public Color AmbientEquator;
        public Color AmbientGround;
        public Color TrackTint;
        public Color MountainTint;
        public Color MeteorGlow;
    }

    /// <summary>
    /// Single-source Art Bible palette for Dino Dash: Fuga do Meteoro (2.5D).
    /// Every material, light, fog, particle, and UI element reads from this class.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class DinoPalette
    {
        public static Color Hex(string hex, float alpha = 1f)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c))
            {
                c.a = alpha;
                return c;
            }
            return new Color(1f, 0.5f, 0f, alpha);
        }

        // Core Accents & UI Roles
        public static readonly Color AmberGold = Hex("#FFB800");
        public static readonly Color AmberBright = Hex("#FFE380");
        public static readonly Color AccentOrange = Hex("#FF7A1A");
        public static readonly Color FrenzyFlame = Hex("#FF4733");
        public static readonly Color ShieldCyan = Hex("#38BDF8");
        public static readonly Color MagnetViolet = Hex("#C084FC");
        public static readonly Color EmeraldRex = Hex("#2EC97A");
        public static readonly Color CyanVelo = Hex("#2FB8E6");
        public static readonly Color OrangeTrike = Hex("#F28729");

        // UI Surfaces (Never default white/gray!)
        public static readonly Color UiDeepNight = Hex("#120B1C");
        public static readonly Color UiPanel = Hex("#1B1229", 0.92f);
        public static readonly Color UiPill = Hex("#140D20", 0.80f);
        public static readonly Color UiCard = Hex("#261A38", 0.90f);
        public static readonly Color UiCardSelected = Hex("#3D2818", 0.96f);
        public static readonly Color UiBorder = Hex("#FFF3D6", 0.18f);
        public static readonly Color UiTextLight = Hex("#FFF8EB");
        public static readonly Color UiTextMuted = Hex("#C9BDD8");
        public static readonly Color UiTextDark = Hex("#1C0E04");

        // Particle Dust & FX
        public static readonly Color DustWarm = Hex("#E5C79B", 0.85f);
        public static readonly Color SmokeDark = Hex("#24131B", 0.90f);
        public static readonly Color ShockwaveCore = Hex("#FF5E1A", 0.92f);

        public static readonly DinoSpec[] Dinos = new[]
        {
            new DinoSpec
            {
                Id = DinoId.Rexy,
                Name = "Rexy",
                Role = "EQUILIBRADO",
                Perk = "Dash longo + 2x smash",
                PrimaryColor = EmeraldRex,
                SpeedMult = 1.0f,
                JumpMult = 1.0f,
                FuryGainMult = 1.0f,
                DashDuration = 1.55f,
                SmashBonus = 100,
                StartsWithShield = false,
                RegenShieldOnBiome = false
            },
            new DinoSpec
            {
                Id = DinoId.Velo,
                Name = "Velo",
                Role = "ÁGIL",
                Perk = "Pulo alto + Fúria rápida",
                PrimaryColor = CyanVelo,
                SpeedMult = 1.08f,
                JumpMult = 1.09f,
                FuryGainMult = 1.35f,
                DashDuration = 1.20f,
                SmashBonus = 60,
                StartsWithShield = false,
                RegenShieldOnBiome = false
            },
            new DinoSpec
            {
                Id = DinoId.Trike,
                Name = "Trike",
                Role = "TANQUE",
                Perk = "Escudo a cada bioma",
                PrimaryColor = OrangeTrike,
                SpeedMult = 0.96f,
                JumpMult = 0.96f,
                FuryGainMult = 1.0f,
                DashDuration = 1.25f,
                SmashBonus = 75,
                StartsWithShield = true,
                RegenShieldOnBiome = true
            }
        };

        public static readonly BiomeTheme[] Biomes = new[]
        {
            new BiomeTheme
            {
                Name = "SELVA JURÁSSICA",
                SkyTint = Hex("#245263"),
                GroundHorizonColor = Hex("#3B281E"),
                FogColor = Hex("#C98952"),
                FogDensity = 0.010f,
                SunColor = Hex("#FFE9C2"),
                SunIntensity = 1.35f,
                AmbientSky = Hex("#457E8F"),
                AmbientEquator = Hex("#C28B5B"),
                AmbientGround = Hex("#2E2119"),
                TrackTint = Hex("#B8CFA8"),
                MountainTint = Hex("#204744"),
                MeteorGlow = Hex("#FFC857")
            },
            new BiomeTheme
            {
                Name = "CÂNION VERMELHO",
                SkyTint = Hex("#522142"),
                GroundHorizonColor = Hex("#4B1F19"),
                FogColor = Hex("#D96E3C"),
                FogDensity = 0.012f,
                SunColor = Hex("#FFB87A"),
                SunIntensity = 1.45f,
                AmbientSky = Hex("#8A3D4C"),
                AmbientEquator = Hex("#D47546"),
                AmbientGround = Hex("#3A1914"),
                TrackTint = Hex("#E5B293"),
                MountainTint = Hex("#6E2D28"),
                MeteorGlow = Hex("#FF8A30")
            },
            new BiomeTheme
            {
                Name = "CALDEIRA VULCÂNICA",
                SkyTint = Hex("#2A0E1E"),
                GroundHorizonColor = Hex("#260C10"),
                FogColor = Hex("#8C2224"),
                FogDensity = 0.014f,
                SunColor = Hex("#FF8552"),
                SunIntensity = 1.50f,
                AmbientSky = Hex("#5C1E2C"),
                AmbientEquator = Hex("#9E3024"),
                AmbientGround = Hex("#240D12"),
                TrackTint = Hex("#B89A9A"),
                MountainTint = Hex("#3B141D"),
                MeteorGlow = Hex("#FF4726")
            },
            new BiomeTheme
            {
                Name = "RUÍNA DA CRATERA",
                SkyTint = Hex("#190B2B"),
                GroundHorizonColor = Hex("#210D1B"),
                FogColor = Hex("#962D2A"),
                FogDensity = 0.013f,
                SunColor = Hex("#FFD699"),
                SunIntensity = 1.60f,
                AmbientSky = Hex("#4A2663"),
                AmbientEquator = Hex("#B84635"),
                AmbientGround = Hex("#1C0E1E"),
                TrackTint = Hex("#C9B2A6"),
                MountainTint = Hex("#2E1A36"),
                MeteorGlow = Hex("#FFF0A6")
            }
        };
    }
}
