using System.Linq;
using UnityEngine;

namespace FarmLab
{
    [CreateAssetMenu(menuName = "Farm Lab/Crop Definition", fileName = "NewCrop")]
    public sealed class CropDefinition : ScriptableObject
    {
        public ItemDefinition seedItem, harvestItem;
        public Sprite[] stages;
        public Sprite regrowSprite;
        [Min(1)] public int matureDays = 4, harvestCount = 1;
        [Min(0)] public int regrowDays;
        public Season[] allowedSeasons = { Season.Spring };

        public bool Allows(Season season) => System.Array.IndexOf(allowedSeasons, season) >= 0;
        public string ConfigurationError()
        {
            if (seedItem == null || harvestItem == null || seedItem == harvestItem ||
                seedItem.toolKind != ToolKind.None || seedItem.icon == null || harvestItem.icon == null)
                return name + ": assign distinct seed/harvest items with icons and a non-tool seed.";
            if (stages == null || stages.Length < 2 || stages.Any(s => s == null) ||
                matureDays < 1 || harvestCount < 1 || regrowDays < 0 || regrowDays > 0 && regrowSprite == null)
                return name + ": assign growth sprites, positive growth/yield and a fruitless regrow sprite.";
            if (allowedSeasons == null || allowedSeasons.Length == 0 || allowedSeasons.Any(s => (int)s < 0 || (int)s > 3))
                return name + ": assign at least one valid season.";
            return null;
        }
    }
}
