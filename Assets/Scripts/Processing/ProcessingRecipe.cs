using UnityEngine;
namespace FarmLab
{
    [CreateAssetMenu(menuName="Farm Lab/Processing Recipe")]
    public sealed class ProcessingRecipe:ScriptableObject
    {
        public string recipeId,machineType;
        public ItemDefinition input,output;
        [Min(1)] public int inputCount=1,outputCount=1,durationGameMinutes=120;
        public static long AbsoluteMinute(int year,Season season,int day,int minute,int daysPerSeason)
            =>(((long)year-1)*4*daysPerSeason+(int)season*daysPerSeason+day-1)*1440+minute;
    }
}
