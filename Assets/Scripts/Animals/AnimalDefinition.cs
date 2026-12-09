using System;
using UnityEngine;
namespace FarmLab
{
    [CreateAssetMenu(menuName="Farm Lab/Animal")]
    public sealed class AnimalDefinition:ScriptableObject
    {
        public string speciesId,displayName,buildingId;
        public int growDays=3,productionDays=1,buyPrice=100;
        public float speed=1.1f;
        public ItemDefinition product;
        public Sprite[] young,adult,sheared,whiteAdult;
        public Vector2 youngBody=new Vector2(.4f,.25f),adultBody=new Vector2(1.25f,.7f);
        public bool IsAdult(int age)=>age>=growDays;
        public Sprite[] Frames(AnimalSave data)=>!IsAdult(data.ageDays)?young:data.shorn?sheared:data.variantId==1?whiteAdult:adult;
    }
    [Serializable] public sealed class AnimalBuilding
    {
        public string id,sceneId;
        public int capacity=4;
        public RectInt outdoors,indoors;
        public Vector2 outsideFeeder,insideFeeder;
        [NonSerialized] public int hay;
        public RectInt Area(string room)=>string.IsNullOrEmpty(room)?outdoors:indoors;
        public Vector2 Feeder(string room)=>string.IsNullOrEmpty(room)?outsideFeeder:insideFeeder;
    }
}
