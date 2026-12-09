using UnityEngine;

namespace FarmLab
{
    public enum ToolKind { None, Axe, Pickaxe, Hoe, WateringCan, FishingRod }

    [CreateAssetMenu(menuName = "Farm Lab/Item Definition", fileName = "NewItem")]
    public sealed class ItemDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        public Sprite icon;
        [Min(1)] public int maxStack = 99;
        public ToolKind toolKind;
        void OnValidate() => maxStack = Mathf.Max(1, maxStack);
    }
}
