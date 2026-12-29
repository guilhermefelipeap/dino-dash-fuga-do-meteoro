using System;
using UnityEngine;

namespace DinoDash
{
    /// <summary>
    /// Full D1-D7 metagame persistence per CONCEPT.md Section 11:
    /// Amber, Fossils, DNA, 5-Dino Unlocks, Nv 1-5 Attribute Upgrades, Egg Incubator, Daily Missions & Daily Seed.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class DinoSaveSystem
    {
        public static readonly int[] DinoAmberCosts = { 0, 250, 750, 1800, 3200 };
        public static readonly int[] DinoDnaCosts = { 0, 0, 0, 15, 25 };
        public static readonly int[] UpgradeCosts = { 80, 180, 350, 650 }; // Nv 1->2, 2->3, 3->4, 4->5

        public static int BestScore
        {
            get => PlayerPrefs.GetInt("DD_BestScore", 0);
            set { PlayerPrefs.SetInt("DD_BestScore", value); PlayerPrefs.Save(); }
        }

        public static int BestDistance
        {
            get => PlayerPrefs.GetInt("DD_BestDist", 0);
            set { PlayerPrefs.SetInt("DD_BestDist", value); PlayerPrefs.Save(); }
        }

        public static int TotalAmber
        {
            get => PlayerPrefs.GetInt("DD_TotalAmber", 150); // Starter welcome bonus
            set { PlayerPrefs.SetInt("DD_TotalAmber", Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }

        public static int TotalFossils
        {
            get => PlayerPrefs.GetInt("DD_Fossils", 0);
            set { PlayerPrefs.SetInt("DD_Fossils", Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }

        public static int TotalDna
        {
            get => PlayerPrefs.GetInt("DD_DNA", 0);
            set { PlayerPrefs.SetInt("DD_DNA", Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }

        public static int EggsInIncubator
        {
            get => PlayerPrefs.GetInt("DD_Eggs", 1); // Start with 1 free egg ready to hatch!
            set { PlayerPrefs.SetInt("DD_Eggs", Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }

        public static int SelectedDino
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("DD_SelDino", 0), 0, DinoPalette.Dinos.Length - 1);
            set { PlayerPrefs.SetInt("DD_SelDino", Mathf.Clamp(value, 0, DinoPalette.Dinos.Length - 1)); PlayerPrefs.Save(); }
        }

        public static int SelectedSkin
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("DD_SelSkin", 0), 0, DinoPalette.SkinNames.Length - 1);
            set { PlayerPrefs.SetInt("DD_SelSkin", Mathf.Clamp(value, 0, DinoPalette.SkinNames.Length - 1)); PlayerPrefs.Save(); }
        }

        public static float MusicVol
        {
            get => PlayerPrefs.GetFloat("DD_MusicVol", 0.72f);
            set { PlayerPrefs.SetFloat("DD_MusicVol", Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        public static float SfxVol
        {
            get => PlayerPrefs.GetFloat("DD_SfxVol", 0.85f);
            set { PlayerPrefs.SetFloat("DD_SfxVol", Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        public static bool ShowTouchButtons
        {
            get => PlayerPrefs.GetInt("DD_TouchBtns", 1) == 1;
            set { PlayerPrefs.SetInt("DD_TouchBtns", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        // Dino unlocks (Rexy always unlocked = bit 0)
        public static bool IsDinoUnlocked(int idx)
        {
            if (idx <= 0) return true;
            int mask = PlayerPrefs.GetInt("DD_UnlockMask", 1);
            return (mask & (1 << idx)) != 0;
        }

        public static bool TryUnlockDino(int idx)
        {
            if (IsDinoUnlocked(idx)) return true;
            int amberCost = DinoAmberCosts[Mathf.Clamp(idx, 0, DinoAmberCosts.Length - 1)];
            int dnaCost = DinoDnaCosts[Mathf.Clamp(idx, 0, DinoDnaCosts.Length - 1)];

            if (dnaCost > 0 && TotalDna >= dnaCost)
            {
                TotalDna -= dnaCost;
                SetDinoUnlocked(idx);
                return true;
            }
            if (TotalAmber >= amberCost)
            {
                TotalAmber -= amberCost;
                SetDinoUnlocked(idx);
                return true;
            }
            return false;
        }

        public static void SetDinoUnlocked(int idx)
        {
            int mask = PlayerPrefs.GetInt("DD_UnlockMask", 1) | (1 << idx);
            PlayerPrefs.SetInt("DD_UnlockMask", mask);
            PlayerPrefs.Save();
        }

        // Upgrades Nv 1..5 per dino, per stat (0=Furia, 1=Agilidade, 2=Coleta)
        public static int GetUpgradeLevel(int dinoIdx, int statIdx)
        {
            return Mathf.Clamp(PlayerPrefs.GetInt($"DD_Upg_{dinoIdx}_{statIdx}", 1), 1, 5);
        }

        public static int GetNextUpgradeCost(int dinoIdx, int statIdx)
        {
            int lv = GetUpgradeLevel(dinoIdx, statIdx);
            return lv >= 5 ? 0 : UpgradeCosts[lv - 1];
        }

        public static bool TryUpgradeStat(int dinoIdx, int statIdx)
        {
            int lv = GetUpgradeLevel(dinoIdx, statIdx);
            if (lv >= 5) return false;
            int cost = UpgradeCosts[lv - 1];
            if (TotalAmber < cost) return false;
            TotalAmber -= cost;
            PlayerPrefs.SetInt($"DD_Upg_{dinoIdx}_{statIdx}", lv + 1);
            PlayerPrefs.Save();
            return true;
        }

        // Daily Seed Challenge (YYYYMMDD deterministic seed)
        public static int TodaySeed
        {
            get
            {
                DateTime d = DateTime.Now;
                return d.Year * 10000 + d.Month * 100 + d.Day;
            }
        }

        public static int DailyBestScore
        {
            get => PlayerPrefs.GetInt($"DD_Daily_{TodaySeed}", 0);
            set { PlayerPrefs.SetInt($"DD_Daily_{TodaySeed}", value); PlayerPrefs.Save(); }
        }

        // Daily Missions (3 missions per day: 0=Distance 500m, 1=Collect 40 Amber, 2=Smash 5 Obstacles)
        public static int GetMissionProgress(int idx) => PlayerPrefs.GetInt($"DD_MProg_{TodaySeed}_{idx}", 0);
        public static bool IsMissionClaimed(int idx) => PlayerPrefs.GetInt($"DD_MClaim_{TodaySeed}_{idx}", 0) == 1;

        public static void AddMissionProgress(int idx, int delta)
        {
            if (delta <= 0) return;
            int cur = GetMissionProgress(idx) + delta;
            PlayerPrefs.SetInt($"DD_MProg_{TodaySeed}_{idx}", cur);
            PlayerPrefs.Save();
        }

        public static bool TryClaimMission(int idx, int target, int rewardAmber)
        {
            if (IsMissionClaimed(idx) || GetMissionProgress(idx) < target) return false;
            PlayerPrefs.SetInt($"DD_MClaim_{TodaySeed}_{idx}", 1);
            TotalAmber += rewardAmber;
            TotalFossils += 1;
            PlayerPrefs.Save();
            return true;
        }

        public static string HatchOneEgg()
        {
            if (EggsInIncubator <= 0) return "Colete Ovos Raros nas corridas!";
            EggsInIncubator--;
            int dnaGain = UnityEngine.Random.Range(3, 6);
            int amberGain = UnityEngine.Random.Range(60, 115);
            TotalDna += dnaGain;
            TotalAmber += amberGain;
            return $"OVO CHOCADO! +{dnaGain} DNA  •  +{amberGain} ÂMBAR";
        }

        // =====================================================================
        // LIFETIME STATS, ACHIEVEMENTS (CONQUISTAS), COLLECTION (COLEÇÃO) & DAILY OFFER
        // =====================================================================
        public static int LifetimeDistance
        {
            get => PlayerPrefs.GetInt("DD_LifeDist", 0);
            private set { PlayerPrefs.SetInt("DD_LifeDist", value); }
        }

        public static int LifetimeAmber
        {
            get => PlayerPrefs.GetInt("DD_LifeAmber", 0);
            private set { PlayerPrefs.SetInt("DD_LifeAmber", value); }
        }

        public static int MaxComboEver
        {
            get => PlayerPrefs.GetInt("DD_MaxCombo", 0);
            private set { PlayerPrefs.SetInt("DD_MaxCombo", value); }
        }

        public static int BestSurvivalSeconds
        {
            get => PlayerPrefs.GetInt("DD_BestSurvSec", 0);
            private set { PlayerPrefs.SetInt("DD_BestSurvSec", value); }
        }

        public static int LifetimeSmashed
        {
            get => PlayerPrefs.GetInt("DD_LifeSmash", 0);
            private set { PlayerPrefs.SetInt("DD_LifeSmash", value); }
        }

        public static int LifetimePowerups
        {
            get => PlayerPrefs.GetInt("DD_LifePowerups", 0);
            private set { PlayerPrefs.SetInt("DD_LifePowerups", value); }
        }

        public static int TotalRunsPlayed
        {
            get => PlayerPrefs.GetInt("DD_RunsPlayed", 0);
            private set { PlayerPrefs.SetInt("DD_RunsPlayed", value); }
        }

        public static void RecordRunStats(int dist, int amber, int maxCombo, int runSeconds, int smashed, int powerups)
        {
            LifetimeDistance += Mathf.Max(0, dist);
            LifetimeAmber += Mathf.Max(0, amber);
            if (maxCombo > MaxComboEver) MaxComboEver = maxCombo;
            if (runSeconds > BestSurvivalSeconds) BestSurvivalSeconds = runSeconds;
            LifetimeSmashed += Mathf.Max(0, smashed);
            LifetimePowerups += Mathf.Max(0, powerups);
            TotalRunsPlayed += 1;
            PlayerPrefs.Save();
        }

        // 4 Achievements matching the Android 9:16 Reference
        public static readonly string[] AchievementTitles =
        {
            "Corra 5.000 m",
            "Colete 500 âmbares",
            "Combo x10",
            "Fuja da lava por 2 min"
        };

        public static readonly string[] AchievementDescs =
        {
            "Continue correndo para alcançar!",
            "Junte âmbares na Selva Vulcânica",
            "Mantenha o combo ativo",
            "Sobreviva sem cair por 120s"
        };

        public static readonly int[] AchievementTargets = { 5000, 500, 10, 120 };
        public static readonly int[] AchievementRewards = { 100, 50, 20, 30 };

        public static int GetAchievementProgress(int idx)
        {
            return idx switch
            {
                0 => LifetimeDistance,
                1 => LifetimeAmber,
                2 => MaxComboEver,
                3 => BestSurvivalSeconds,
                _ => 0
            };
        }

        public static bool IsAchievementClaimed(int idx) => PlayerPrefs.GetInt($"DD_AchClaim_{idx}", 0) == 1;

        public static bool TryClaimAchievement(int idx)
        {
            if (idx < 0 || idx >= AchievementTargets.Length) return false;
            if (IsAchievementClaimed(idx) || GetAchievementProgress(idx) < AchievementTargets[idx]) return false;
            PlayerPrefs.SetInt($"DD_AchClaim_{idx}", 1);
            TotalAmber += AchievementRewards[idx];
            if (idx == 2) TotalDna += 5;
            if (idx == 3) EggsInIncubator += 1;
            PlayerPrefs.Save();
            return true;
        }

        public static int ClaimAllAchievements()
        {
            int claimed = 0;
            for (int i = 0; i < AchievementTargets.Length; i++)
            {
                if (TryClaimAchievement(i)) claimed++;
            }
            return claimed;
        }

        public static int GetCompletedAchievementCount()
        {
            int count = 0;
            for (int i = 0; i < AchievementTargets.Length; i++)
            {
                if (IsAchievementClaimed(i) || GetAchievementProgress(i) >= AchievementTargets[i]) count++;
            }
            return count;
        }

        public static float GetOverallAchievementRatio()
        {
            float sum = 0f;
            for (int i = 0; i < AchievementTargets.Length; i++)
            {
                sum += Mathf.Clamp01((float)GetAchievementProgress(i) / AchievementTargets[i]);
            }
            return sum / AchievementTargets.Length;
        }

        // Collection (6 items matching the Android 9:16 Reference: 0=Moeda Dino, 1=Gema Âmbar, 2=Ovo Fóssil, 3=Fragmento Meteoro, 4=Poder Folha, 5=Ímã Mágico)
        public static readonly string[] CollectionNames =
        {
            "MOEDA DINO",
            "GEMA ÂMBAR",
            "OVO FÓSSIL",
            "FRAGMENTO DE METEORO",
            "PODER FOLHA",
            "ÍMÃ MÁGICO"
        };

        // 0 = Comum, 1 = Raro, 2 = Lendário
        public static readonly int[] CollectionRarities = { 2, 1, 1, 0, 0, 2 };
        // Category: 0 = Moedas, 1 = Itens
        public static readonly int[] CollectionCategories = { 0, 0, 1, 1, 1, 1 };
        public static readonly int[] CollectionTargets = { 200, 80, 40, 150, 100, 20 };

        public static int GetCollectionCount(int idx)
        {
            return idx switch
            {
                0 => Mathf.Min(CollectionTargets[0], LifetimeDistance / 25),
                1 => Mathf.Min(CollectionTargets[1], LifetimeAmber / 5),
                2 => Mathf.Min(CollectionTargets[2], TotalFossils + EggsInIncubator),
                3 => Mathf.Min(CollectionTargets[3], LifetimeSmashed),
                4 => Mathf.Min(CollectionTargets[4], TotalRunsPlayed * 5),
                5 => Mathf.Min(CollectionTargets[5], LifetimePowerups),
                _ => 0
            };
        }

        // Daily Offer (Oferta do Dia — 1x per day)
        public static bool IsDailyOfferClaimed => PlayerPrefs.GetInt($"DD_DailyOffer_{TodaySeed}", 0) == 1;

        public static bool TryClaimDailyOffer()
        {
            if (IsDailyOfferClaimed) return false;
            PlayerPrefs.SetInt($"DD_DailyOffer_{TodaySeed}", 1);
            TotalAmber += 75;
            EggsInIncubator += 1;
            PlayerPrefs.Save();
            return true;
        }
    }
}
