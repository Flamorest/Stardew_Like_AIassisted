using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

namespace FarmLab.Editor
{
    public static class Step10Validation
    {
        static StringBuilder report;
        [MenuItem("Tools/Farm Lab/Validate Step 10")]
        public static void Run()
        {
            Step10Setup.Setup();report=new StringBuilder("# Step10 Editor / API 验证\n\nUnity "+Application.unityVersion+" / "+DateTime.UtcNow.ToString("u")+" UTC\n\n直接 API 与 Editor 夹具；真实键鼠/跨日订阅另见 Play 报告。\n\n");
            var npcs=Step10Setup.Objects.Select(n=>GameObject.Find(n).GetComponent<NpcInteractable>()).ToArray();var ui=npcs[0].dialogueUI;
            Check("Four original NPCs retain one interaction/collider each and unique profile IDs",npcs.Length==4 && npcs.Select(n=>n.profile.id).SequenceEqual(Step10Setup.Ids) &&
                npcs.All(n=>n.GetComponents<NpcInteractable>().Length==1 && n.GetComponents<Collider2D>().Length==1 && n.GetComponents<MonoBehaviour>().Count(b=>b is IInteractable)==1 && n.profile.ConfigurationError()==null));
            Check("Original NPC transforms and original sprites retained",npcs.Select(n=>n.transform.position).SequenceEqual(new[]{new Vector3(57,24),new Vector3(69,22),new Vector3(63,20),new Vector3(79,17)}) &&
                npcs.Select(n=>n.GetComponent<SpriteRenderer>().sprite.name).SequenceEqual(Step10Setup.Names));
            Check("One shared closed dialogue uses original Canvas/EventSystem, no open bag",UnityEngine.Object.FindObjectsByType<NpcDialogueUI>(FindObjectsSortMode.None).Length==1 &&
                UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Length==2 && UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length==1 &&
                !ui.IsOpen && !ui.inventoryUI.IsOpen && ui.inventoryUI.dialogueUI==ui && ui.inventoryUI.inventory.GetComponent<PlayerDropInput>().inventoryUI==ui.inventoryUI);
            Check("Profiles only hold static data; each starts0, runtime state on original NPC",npcs.All(n=>n.initialFriendship==0 && n.inventory==ui.inventoryUI.inventory && n.clock==npcs[0].clock && n.dialogueUI==ui) &&
                typeof(NpcProfile).GetField("friendship")==null && typeof(NpcProfile).GetField("giftedToday")==null);
            string[][] expectedLikes={new[]{"stone","ore"},new[]{"parsnip","strawberry"},new[]{"blueberry","pumpkin"},new[]{"rope","plank"}};
            for(int i=0;i<4;i++)
            {
                var p=npcs[i].profile;
                Check("Distinct portrait/two topics/preferences: "+p.id,p.portrait!=null && p.portrait.rect.size==new Vector2(64,64) && p.portrait.pixelsPerUnit==64 &&
                    p.topics[0].response!=p.topics[1].response && p.likedGifts.Select(g=>g.id).SequenceEqual(expectedLikes[i]) && p.dislikedGifts[0].id==new[]{"fiber","stone","ore","fiber"}[i]);
                Check("Explicit night > friendship >=40 > normal; midnight stays night: "+p.id,p.Greeting(6,0)==p.greeting && p.Greeting(19,39)==p.greeting && p.Greeting(6,40)==p.friendlyGreeting &&
                    new[]{20,23,0,1}.All(h=>p.Greeting(h,100)==p.nightGreeting) && p.Reply(0,39)==p.topics[0].response && p.Reply(0,40)==p.topics[0].friendlyResponse);
            }
            Check("Existing world/economy retained",UnityEngine.Object.FindObjectsByType<StorageChest>(FindObjectsSortMode.None).Length==2 && UnityEngine.Object.FindObjectsByType<CraftingStation>(FindObjectsSortMode.None).Length==1 &&
                UnityEngine.Object.FindObjectsByType<ShopStation>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindFirstObjectByType<PlayerWallet>().initialCoins==300 &&
                UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).Length==58 && UnityEngine.Object.FindFirstObjectByType<FarmField>().width==12);
            DataChecks(npcs[1]);
            int count=UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length;
            var profile=npcs[0].profile;string greeting=profile.greeting;var liked=profile.likedGifts;int initial=npcs[0].initialFriendship;
            var rect=(RectTransform)ui.panel.transform;var pos=rect.anchoredPosition;float distance=ui.closeDistance;
            string guid=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(profile));string bag=EditorJsonUtility.ToJson(ui.inventoryUI.panel.transform);
            try
            {
                profile.greeting="Custom edited greeting";profile.likedGifts=new[]{Step10Setup.Item("pumpkin")};npcs[0].initialFriendship=17;rect.anchoredPosition+=Vector2.up*4;ui.closeDistance=4;
                EditorUtility.SetDirty(profile);Step10Setup.Setup();Step10Setup.Setup();
                Check("Setup twice preserves edited profile text/preferences/initial relationship/UI/distance/GUID",profile.greeting=="Custom edited greeting" && profile.likedGifts[0]==Step10Setup.Item("pumpkin") &&
                    npcs[0].initialFriendship==17 && rect.anchoredPosition==pos+Vector2.up*4 && ui.closeDistance==4 && AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(profile))==guid);
                Check("Setup creates no duplicates and leaves original backpack layout intact",count==UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length && EditorJsonUtility.ToJson(ui.inventoryUI.panel.transform)==bag);
            }
            finally
            {
                profile.greeting=greeting;profile.likedGifts=liked;npcs[0].initialFriendship=initial;rect.anchoredPosition=pos;ui.closeDistance=distance;
                EditorUtility.SetDirty(profile);EditorUtility.SetDirty(npcs[0]);EditorUtility.SetDirty(ui);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            }
            Debug.Log("STEP10_DATA_CHECK_COMPLETE");
        }
        static void Check(string label,bool passed)
        {
            report.AppendLine("- "+(passed?"PASS":"FAIL")+": "+label);File.WriteAllText("Assets/Docs/Step10/VALIDATION.md",report.ToString());if(!passed)throw new InvalidOperationException(label);
        }
        static string Snapshot(InventorySlots slots)=>string.Join(";",Enumerable.Range(0,24).Select(i=>(slots.GetSlot(i).Item==null?"empty":slots.GetSlot(i).Item.id)+":"+slots.GetSlot(i).Count));
        static void Fixture(NpcInteractable npc,int friendship=0)
        {var state=new SerializedObject(npc);state.FindProperty("friendship").intValue=friendship;state.FindProperty("giftedToday").boolValue=false;state.ApplyModifiedPropertiesWithoutUndo();}
        static void DataChecks(NpcInteractable source)
        {
            var owned=new GameObject("Step10_OwnedDataCheck");owned.SetActive(false);var bag=owned.AddComponent<PlayerInventory>();var npc=owned.AddComponent<NpcInteractable>();
            npc.inventory=bag;npc.profile=source.profile;npc.clock=source.clock;npc.dialogueUI=source.dialogueUI;
            string profile=EditorJsonUtility.ToJson(source.profile);int balance=UnityEngine.Object.FindFirstObjectByType<PlayerWallet>().Coins;
            try
            {
                var parsnip=Step10Setup.Item("parsnip");var wood=Step10Setup.Item("wood");var stone=Step10Setup.Item("stone");int be=0,ne=0;bag.OnChanged+=()=>be++;npc.FriendshipChanged+=()=>ne++;
                Check("Empty selected hotbar rejects without any events",!npc.TryGiveGift(out var feedback) && feedback.Contains("Select") && be==0 && ne==0 && npc.Friendship==0 && !npc.GiftedToday);
                bag.AddItem(Step10Setup.Item("axe"),1);int before=be;
                Check("Tool gift is rejected without deletion/relationship change",!npc.TryGiveGift(out feedback) && feedback.Contains("Tools") && be==before && ne==0 && !bag.GetSlot(0).IsEmpty);
                bag.Clear();bag.AddItem(parsnip,4);bag.Transfer(0,7,true);bag.SelectHotbar(7);before=be;
                Check("Liked gift removes1 from exact selected slot, +10 and one event each",npc.TryGiveGift(out feedback) && npc.Friendship==10 && npc.GiftedToday && bag.GetSlot(7).Count==1 && bag.GetSlot(0).Count==2 && be==before+1 && ne==1 && feedback.Contains("+10"));
                string state=Snapshot(bag.Slots);before=be;
                Check("Repeated gift attempt same NPC/day does not consume or notify",!npc.TryGiveGift(out feedback) && Snapshot(bag.Slots)==state && npc.Friendship==10 && be==before && ne==1);
                Fixture(npc);bag.Clear();bag.SelectHotbar(0);bag.AddItem(wood,1);
                Check("Neutral gift is exactly+3 and removes last1",npc.TryGiveGift(out feedback) && npc.Friendship==3 && bag.GetSlot(0).IsEmpty && feedback.Contains("+3"));
                Fixture(npc,3);bag.AddItem(stone,1);
                Check("Disliked gift -5 clamps3 to0",npc.TryGiveGift(out feedback) && npc.Friendship==0 && bag.GetSlot(0).IsEmpty && feedback.Contains("-5"));
                Fixture(npc,95);bag.AddItem(parsnip,1);
                Check("Liked gift +10 clamps95 to100",npc.TryGiveGift(out feedback) && npc.Friendship==100 && npc.GiftedToday);
                Fixture(npc,100);bag.AddItem(parsnip,1);
                Check("At100 relationship stays100; valid gift still consumes1/uses day",npc.TryGiveGift(out feedback) && npc.Friendship==100 && npc.GiftedToday && bag.GetSlot(0).IsEmpty);
                Fixture(npc);bag.AddItem(parsnip,2);bag.Transfer(0,8);state=Snapshot(bag.Slots);before=be;
                Check("Items outside selected hotbar are not silently scanned for gift",!npc.TryGiveGift(out feedback) && Snapshot(bag.Slots)==state && be==before && !npc.GiftedToday);
                var chest=new InventorySlots();chest.AddItem(parsnip,99);string chestState=Snapshot(chest);bag.Clear();
                Check("Chest-only stock never supplies a gift",!npc.TryGiveGift(out feedback) && Snapshot(chest)==chestState && npc.Friendship==0);
                bag.AddItem(parsnip,20);int successes=0;before=be;int relations=ne;
                for(int i=0;i<12;i++)if(npc.TryGiveGift(out _))successes++;
                Check("12 synchronous attempts accept exactly1 gift",successes==1 && bag.GetSlot(0).Count==19 && npc.Friendship==10 && be==before+1 && ne==relations+1);
                Check("Gift APIs never alter static profile or wallet",EditorJsonUtility.ToJson(source.profile)==profile && UnityEngine.Object.FindFirstObjectByType<PlayerWallet>().Coins==balance);
                var variant=UnityEngine.Object.Instantiate(source.profile);variant.dislikedGifts=new[]{variant.likedGifts[0]};Check("Conflicting liked/disliked preference is a clear configuration error",variant.ConfigurationError()!=null);UnityEngine.Object.DestroyImmediate(variant);
            }
            finally{UnityEngine.Object.DestroyImmediate(owned);}
        }
    }
}
