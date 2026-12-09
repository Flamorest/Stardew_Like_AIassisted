using System;
using UnityEngine;

namespace FarmLab
{
    [CreateAssetMenu(menuName = "Farm Lab/NPC Profile")]
    public sealed class NpcProfile : ScriptableObject
    {
        [Serializable] public struct Topic
        { public string title; [TextArea] public string response, friendlyResponse; }
        public string id, displayName;
        public Sprite portrait;
        [TextArea] public string greeting, nightGreeting, friendlyGreeting;
        public Topic[] topics;
        public ItemDefinition[] likedGifts, dislikedGifts;
        public string Greeting(int hour, int friendship) => hour >= 20 || hour < 6 ? nightGreeting : friendship >= 40 ? friendlyGreeting : greeting;
        public string Reply(int topic, int friendship) => friendship >= 40 ? topics[topic].friendlyResponse : topics[topic].response;
        public int GiftEffect(ItemDefinition item) => Array.IndexOf(likedGifts,item) >= 0 ? 10 : Array.IndexOf(dislikedGifts,item) >= 0 ? -5 : 3;
        public string ConfigurationError()
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(displayName) || string.IsNullOrWhiteSpace(greeting) ||
                string.IsNullOrWhiteSpace(nightGreeting) || string.IsNullOrWhiteSpace(friendlyGreeting) || topics == null || topics.Length != 2)
                return "NPC profile needs ID/name/three greetings/two topics";
            foreach (var topic in topics)
                if (string.IsNullOrWhiteSpace(topic.title) || string.IsNullOrWhiteSpace(topic.response) || string.IsNullOrWhiteSpace(topic.friendlyResponse)) return "NPC topic text is missing";
            if (likedGifts == null || dislikedGifts == null) return "Assign NPC gift preference arrays";
            foreach (var item in likedGifts)
                if (item == null || Array.IndexOf(dislikedGifts,item) >= 0) return "Null or conflicting liked/disliked gift";
            foreach (var item in dislikedGifts) if (item == null) return "Null disliked gift";
            return null;
        }
    }
}
