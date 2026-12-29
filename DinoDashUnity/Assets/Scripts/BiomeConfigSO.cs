using UnityEngine;

namespace DinoDash
{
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
}
