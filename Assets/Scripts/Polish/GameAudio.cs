using UnityEngine;

namespace FarmLab
{
    // Feedback only. Owners publish after success; silent restoration publishes none of these events.
    public sealed class GameAudio : MonoBehaviour
    {
        public SaveSystem game;
        public CraftingStation workbench;
        public FishingController fishing;
        public AudioSource effects, ambience;
        public AudioClip click, chop, mine, soil, water, pickup, success, rain;
        [Range(0,1)] public float effectsVolume = .45f, rainVolume = .14f;
        float nextSound;
        bool modalWasOpen;
        public int PlayedCount { get; private set; }
        void OnEnable()
        {
            game.inventory.PickedUp += Pickup;
            game.farm.ToolSucceeded += Tool;
            foreach (var resource in game.resources) resource.HitSucceeded += Tool;
            workbench.Crafted += Success;
            game.interiors.originalShop.Traded += Success;
            game.quests.Completed += Success;
            foreach (var npc in game.npcs) npc.npc.GiftGiven += Success;
            if (fishing != null) fishing.Cue += FishingSound;
        }
        void OnDisable()
        {
            game.inventory.PickedUp -= Pickup;
            game.farm.ToolSucceeded -= Tool;
            foreach (var resource in game.resources) resource.HitSucceeded -= Tool;
            workbench.Crafted -= Success;
            game.interiors.originalShop.Traded -= Success;
            game.quests.Completed -= Success;
            foreach (var npc in game.npcs) npc.npc.GiftGiven -= Success;
            if (fishing != null) fishing.Cue -= FishingSound;
            ambience.Stop();
        }
        void Play(AudioClip clip)
        {
            if (game.IsRestoring || Time.unscaledTime < nextSound) return;
            nextSound = Time.unscaledTime + .04f;
            effects.PlayOneShot(clip, effectsVolume); PlayedCount++;
        }
        void Pickup() => Play(pickup);
        void FishingSound(FishingCue cue) => Play(cue == FishingCue.Cast ? water : cue == FishingCue.Bite ? pickup : cue == FishingCue.Caught ? success : mine);
        void Success() => Play(success);
        void Tool(ToolKind kind) => Play(kind == ToolKind.Axe ? chop : kind == ToolKind.Pickaxe ? mine : kind == ToolKind.Hoe ? soil : water);
        void LateUpdate()
        {
            bool modal = game.inventoryUI.IsWorldInputBlocked;
            if (modal != modalWasOpen) { Play(click); modalWasOpen = modal; }
            // Sample state, including silent F9 restore; no business state is changed here.
            bool raining = !game.IsRestoring && !game.interiors.IsTransitioning && game.interiors.CurrentRoom == null && game.weather.CurrentWeather == WeatherKind.Rain;
            ambience.volume = rainVolume;
            if (raining && !ambience.isPlaying) { ambience.clip = rain; ambience.Play(); }
            else if (!raining && ambience.isPlaying) ambience.Stop();
        }
    }
}
