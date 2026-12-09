using UnityEngine;
namespace FarmLab
{
    public enum FishingRegion { None, Sea, Freshwater }
    public enum FishMood { Normal, Warning, Struggling, Tired }
    [CreateAssetMenu(menuName="Farm Lab/Fish Definition")]
    public sealed class FishDefinition : ScriptableObject
    {
        public ItemDefinition item;
        public FishingRegion region;
        [Min(0)] public float weight=1;
        [Range(0,1)] public float resistance=.35f;
        [Min(0)] public float sprintStrength=.7f;
        public Vector4 stateDurations=new Vector4(4,1,2,2.5f);
    }
}
