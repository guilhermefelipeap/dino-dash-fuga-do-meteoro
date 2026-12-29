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
        Trike = 2,
        Ankylo = 3,
        Ptera = 4
    }

    public enum SkinId
    {
        Classic = 0,
        Magma = 1,
        Fossil = 2
    }

    public enum ClimateEvent
    {
        None = 0,
        StormWind = 1,
        AshRain = 2,
        SeismicTremor = 3
    }

    public enum BossKind
    {
        None = 0,
        ApexAlpha = 1,
        Quetzalcoatlus = 2,
        ColossoEruption = 3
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
        public bool HasSeismicSlam;
        public bool CanGlide;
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

        // Core Accents & Species Colors
        public static readonly Color AmberGold = Hex("#FFB800");
        public static readonly Color AmberBright = Hex("#FFE380");
        public static readonly Color AccentOrange = Hex("#FF7A1A");
        public static readonly Color FrenzyFlame = Hex("#FF4733");
        public static readonly Color ShieldCyan = Hex("#38BDF8");
        public static readonly Color MagnetViolet = Hex("#C084FC");
        public static readonly Color EmeraldRex = Hex("#2EC97A");
        public static readonly Color CyanVelo = Hex("#2FB8E6");
        public static readonly Color OrangeTrike = Hex("#F28729");
        public static readonly Color BronzeAnkylo = Hex("#9B4DCA"); // Updated to Amethyst Ankylo per lineup art
        public static readonly Color AmethystAnkylo = Hex("#9B4DCA");
        public static readonly Color CrimsonPtera = Hex("#F5B82E"); // Updated to Golden Ptero per lineup art
        public static readonly Color GoldPtero = Hex("#F5B82E");

        // Rarity & Shop Wood Tokens (Shop / Achievements / Collection Android 9:16 Reference)
        public static readonly Color RarityLegendary = Hex("#FFD23F");
        public static readonly Color RarityRare = Hex("#B8C4D4");
        public static readonly Color RarityCommon = Hex("#C77442");
        public static readonly Color UiWoodDark = Hex("#4B2E19", 0.96f);

        // Nano Banana 3 Art & UI Style Guide Surfaces (Volcanic Stone, Carved Bronze/Amber, Tactile Wood, Emerald)
        public static readonly Color UiDeepNight = Hex("#1A1318");
        public static readonly Color UiOutlineDark = Hex("#26130A");
        public static readonly Color UiStoneDark = Hex("#2B2528", 0.96f);
        public static readonly Color UiStoneLight = Hex("#3B3538", 0.95f);
        public static readonly Color UiBronzeBorder = Hex("#C98A32");
        public static readonly Color UiAmberBorder = Hex("#F5C451");
        public static readonly Color UiCtaAmber = Hex("#FF9B1A");
        public static readonly Color UiCtaAmberGlow = Hex("#FFE46B");
        public static readonly Color UiEmerald = Hex("#48B832");
        public static readonly Color UiEmeraldBorder = Hex("#286B1B");
        public static readonly Color UiWood = Hex("#9C6635", 0.96f);
        public static readonly Color UiWoodBorder = Hex("#613B1B");
        public static readonly Color UiBannerRed = Hex("#A8321E", 0.96f);

        // Semantic UI Aliases (backed by Nano Banana 3 palette)
        public static readonly Color UiPanel = Hex("#2B2528", 0.95f);
        public static readonly Color UiPill = Hex("#2B2528", 0.92f);
        public static readonly Color UiCard = Hex("#3B3538", 0.94f);
        public static readonly Color UiCardSelected = Hex("#543A22", 0.98f);
        public static readonly Color UiBorder = Hex("#C98A32", 0.92f);
        public static readonly Color UiTextLight = Hex("#FFF8EB");
        public static readonly Color UiTextMuted = Hex("#D9C7B2");
        public static readonly Color UiTextDark = Hex("#26130A");

        // Particle Dust & FX
        public static readonly Color DustWarm = Hex("#E5C79B", 0.85f);
        public static readonly Color SmokeDark = Hex("#24131B", 0.90f);
        public static readonly Color ShockwaveCore = Hex("#FF5E1A", 0.92f);

        public static readonly string[] SkinNames = { "CLÁSSICO", "MAGMA", "FÓSSIL" };

        public static readonly DinoSpec[] Dinos = new[]
        {
            new DinoSpec
            {
                Id = DinoId.Rexy,
                Name = "Rex",
                Role = "FÚRIA DE FOGO",
                Perk = "Dash longo + 2x smash",
                PrimaryColor = EmeraldRex,
                SpeedMult = 1.0f,
                JumpMult = 1.0f,
                FuryGainMult = 1.0f,
                DashDuration = 1.55f,
                SmashBonus = 100,
                StartsWithShield = false,
                RegenShieldOnBiome = false,
                HasSeismicSlam = false,
                CanGlide = false
            },
            new DinoSpec
            {
                Id = DinoId.Velo,
                Name = "Veloci",
                Role = "VENTO ÁGIL",
                Perk = "Pulo alto + Fúria rápida",
                PrimaryColor = CyanVelo,
                SpeedMult = 1.08f,
                JumpMult = 1.09f,
                FuryGainMult = 1.35f,
                DashDuration = 1.20f,
                SmashBonus = 60,
                StartsWithShield = false,
                RegenShieldOnBiome = false,
                HasSeismicSlam = false,
                CanGlide = false
            },
            new DinoSpec
            {
                Id = DinoId.Trike,
                Name = "Trike",
                Role = "ESCUDO SOLAR",
                Perk = "Escudo a cada bioma",
                PrimaryColor = OrangeTrike,
                SpeedMult = 0.96f,
                JumpMult = 0.96f,
                FuryGainMult = 1.0f,
                DashDuration = 1.25f,
                SmashBonus = 75,
                StartsWithShield = true,
                RegenShieldOnBiome = true,
                HasSeismicSlam = false,
                CanGlide = false
            },
            new DinoSpec
            {
                Id = DinoId.Ankylo,
                Name = "Ankylo",
                Role = "CLAVA SÍSMICA",
                Perk = "Onda sísmica no Slam",
                PrimaryColor = AmethystAnkylo,
                SpeedMult = 0.95f,
                JumpMult = 0.98f,
                FuryGainMult = 1.10f,
                DashDuration = 1.30f,
                SmashBonus = 120,
                StartsWithShield = false,
                RegenShieldOnBiome = false,
                HasSeismicSlam = true,
                CanGlide = false
            },
            new DinoSpec
            {
                Id = DinoId.Ptera,
                Name = "Ptero",
                Role = "ASAS DOURADAS",
                Perk = "Segure Pular p/ planar",
                PrimaryColor = GoldPtero,
                SpeedMult = 1.04f,
                JumpMult = 1.06f,
                FuryGainMult = 1.15f,
                DashDuration = 1.25f,
                SmashBonus = 70,
                StartsWithShield = false,
                RegenShieldOnBiome = false,
                HasSeismicSlam = false,
                CanGlide = true
            }
        };

        public static readonly BiomeTheme[] Biomes = new[]
        {
            new BiomeTheme
            {
                Name = "SELVA VULCÂNICA",
                SkyTint = Hex("#9E4B24"),
                GroundHorizonColor = Hex("#421B12"),
                FogColor = Hex("#E58A3C"),
                FogDensity = 0.0085f,
                SunColor = Hex("#FFD080"),
                SunIntensity = 1.48f,
                AmbientSky = Hex("#8C4E32"),
                AmbientEquator = Hex("#D97E38"),
                AmbientGround = Hex("#331712"),
                TrackTint = Hex("#D4B08C"),
                MountainTint = Hex("#2B1B1E"),
                MeteorGlow = Hex("#FFBA3B")
            },
            new BiomeTheme
            {
                Name = "CÂNION VERMELHO",
                SkyTint = Hex("#7A2B24"),
                GroundHorizonColor = Hex("#3B1612"),
                FogColor = Hex("#D96E3C"),
                FogDensity = 0.0095f,
                SunColor = Hex("#FFB87A"),
                SunIntensity = 1.52f,
                AmbientSky = Hex("#8A3D38"),
                AmbientEquator = Hex("#D47546"),
                AmbientGround = Hex("#301410"),
                TrackTint = Hex("#E0AC8B"),
                MountainTint = Hex("#361B1C"),
                MeteorGlow = Hex("#FF8A30")
            },
            new BiomeTheme
            {
                Name = "CALDEIRA VULCÂNICA",
                SkyTint = Hex("#4A141A"),
                GroundHorizonColor = Hex("#240A0E"),
                FogColor = Hex("#A83320"),
                FogDensity = 0.0105f,
                SunColor = Hex("#FF8552"),
                SunIntensity = 1.58f,
                AmbientSky = Hex("#631E26"),
                AmbientEquator = Hex("#B03822"),
                AmbientGround = Hex("#210B0F"),
                TrackTint = Hex("#B89894"),
                MountainTint = Hex("#221216"),
                MeteorGlow = Hex("#FF4726")
            },
            new BiomeTheme
            {
                Name = "RUÍNA DA CRATERA",
                SkyTint = Hex("#3A162E"),
                GroundHorizonColor = Hex("#1F0B16"),
                FogColor = Hex("#BA462C"),
                FogDensity = 0.0100f,
                SunColor = Hex("#FFD699"),
                SunIntensity = 1.62f,
                AmbientSky = Hex("#5E2A48"),
                AmbientEquator = Hex("#C45232"),
                AmbientGround = Hex("#1D0D18"),
                TrackTint = Hex("#C9B0A2"),
                MountainTint = Hex("#261524"),
                MeteorGlow = Hex("#FFE46B")
            }
        };
    }
}
