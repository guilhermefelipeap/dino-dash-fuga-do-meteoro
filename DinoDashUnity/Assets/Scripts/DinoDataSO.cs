using UnityEngine;

namespace DinoDash
{
    [CreateAssetMenu(fileName = "DinoProfile", menuName = "DinoDash/Dino Profile")]
    public class DinoProfileSO : ScriptableObject
    {
        public DinoId Id;
        public string DisplayName;
        public string RoleLabel;
        public string PassiveDescription;
        public Color ThemeColor;
        public int UnlockAmberCost;
        public int UnlockDnaCost;
        public float SpeedMultiplier = 1f;
        public float JumpMultiplier = 1f;
        public float FuryGainMultiplier = 1f;
        public float DashDuration = 1.4f;
        public int SmashBonus = 80;
        public bool StartsWithShield;
        public bool RegenShieldOnBiome;
        public bool HasSeismicSlam;
        public bool CanGlide;
    }

    [CreateAssetMenu(fileName = "BiomeConfig", menuName = "DinoDash/Biome Config")]
    public class BiomeConfigSO : ScriptableObject
    {
        public string BiomeName;
        public Color SkyTint;
        public Color HorizonColor;
        public Color FogColor;
        public float FogDensity = 0.011f;
        public Color SunColor;
        public float SunIntensity = 1.35f;
        public Texture2D TrackTexture;
    }

    [CreateAssetMenu(fileName = "MissionConfig", menuName = "DinoDash/Daily Mission")]
    public class MissionSO : ScriptableObject
    {
        public int MissionIndex;
        public string Title;
        public int TargetAmount;
        public int RewardAmber;
    }
}
