using UnityEngine;

namespace DinoDash
{
    [CreateAssetMenu(fileName = "MissionConfig", menuName = "DinoDash/Daily Mission")]
    public class MissionSO : ScriptableObject
    {
        public int MissionIndex;
        public string Title;
        public int TargetAmount;
        public int RewardAmber;
    }
}
