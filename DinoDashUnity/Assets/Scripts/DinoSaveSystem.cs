using UnityEngine;

namespace DinoDash
{
    public static class DinoSaveSystem
    {
        private const string KeyBestScore = "DinoDash_BestScore";
        private const string KeyBestDistance = "DinoDash_BestDistance";
        private const string KeyTotalAmber = "DinoDash_TotalAmber";
        private const string KeySelectedDino = "DinoDash_SelectedDino";
        private const string KeySelectedSkin = "DinoDash_SelectedSkin";
        private const string KeyMusicVol = "DinoDash_MusicVol";
        private const string KeySfxVol = "DinoDash_SfxVol";
        private const string KeyTouchButtons = "DinoDash_TouchButtons";

        public static int BestScore
        {
            get => PlayerPrefs.GetInt(KeyBestScore, 0);
            set { PlayerPrefs.SetInt(KeyBestScore, value); PlayerPrefs.Save(); }
        }

        public static int BestDistance
        {
            get => PlayerPrefs.GetInt(KeyBestDistance, 0);
            set { PlayerPrefs.SetInt(KeyBestDistance, value); PlayerPrefs.Save(); }
        }

        public static int TotalAmber
        {
            get => PlayerPrefs.GetInt(KeyTotalAmber, 0);
            set { PlayerPrefs.SetInt(KeyTotalAmber, value); PlayerPrefs.Save(); }
        }

        public static int SelectedDino
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(KeySelectedDino, 0), 0, DinoPalette.Dinos.Length - 1);
            set { PlayerPrefs.SetInt(KeySelectedDino, Mathf.Clamp(value, 0, DinoPalette.Dinos.Length - 1)); PlayerPrefs.Save(); }
        }

        public static int SelectedSkin
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(KeySelectedSkin, 0), 0, DinoPalette.SkinNames.Length - 1);
            set { PlayerPrefs.SetInt(KeySelectedSkin, Mathf.Clamp(value, 0, DinoPalette.SkinNames.Length - 1)); PlayerPrefs.Save(); }
        }

        public static float MusicVol
        {
            get => PlayerPrefs.GetFloat(KeyMusicVol, 0.72f);
            set { PlayerPrefs.SetFloat(KeyMusicVol, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        public static float SfxVol
        {
            get => PlayerPrefs.GetFloat(KeySfxVol, 0.85f);
            set { PlayerPrefs.SetFloat(KeySfxVol, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        public static bool ShowTouchButtons
        {
            get => PlayerPrefs.GetInt(KeyTouchButtons, 1) == 1;
            set { PlayerPrefs.SetInt(KeyTouchButtons, value ? 1 : 0); PlayerPrefs.Save(); }
        }
    }
}
