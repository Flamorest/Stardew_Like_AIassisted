using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FarmLab
{
    // The outdoor scene and all its state stay loaded. Only static room scenes come and go.
    public sealed class InteriorTransition : MonoBehaviour
    {
        public PlayerMovement2D player;
        public PixelCameraFollow cameraFollow;
        public InventoryUI inventoryUI;
        public InteractionUI prompt;
        public Behaviour[] blockedInputs;
        public CanvasGroup curtain;
        public SleepInteractable originalSleep;
        public ShopStation originalShop;
        public AnimalHusbandry husbandry;
        public event System.Action RoomChanged;
        public InteriorRoom CurrentRoom { get; private set; }
        public bool IsTransitioning { get; private set; }
        Vector2 returnPosition;
        int returnFacing;
        Rect outdoorBounds;
        Color outdoorBackground;
        public string CurrentDoorId { get; private set; } = "";
        void Awake()
        { outdoorBounds=cameraFollow.mapBounds;outdoorBackground=cameraFollow.GetComponent<Camera>().backgroundColor; }
        public LocationSave CaptureLocation(string roomId) => new LocationSave {roomId=roomId,doorId=CurrentRoom==null?"":CurrentDoorId,
            returnPosition=returnPosition,returnFacing=returnFacing};
        public IEnumerator RestoreLocation(SaveRoom room,LocationSave data,Vector2 position,int facing)
        {
            IsTransitioning=true;
            if(CurrentRoom!=null)
            {
                var previous=CurrentRoom.gameObject.scene;CurrentRoom=null;
                yield return SceneManager.UnloadSceneAsync(previous);
            }
            returnPosition=data.returnPosition;returnFacing=data.returnFacing;CurrentDoorId=data.doorId;
            if(room!=null)
            {
                yield return SceneManager.LoadSceneAsync(room.scenePath,LoadSceneMode.Additive);
                foreach(var root in SceneManager.GetSceneByPath(room.scenePath).GetRootGameObjects())
                    if(root.TryGetComponent<InteriorRoom>(out var loaded))CurrentRoom=loaded;
                CurrentRoom.Bind(this);cameraFollow.mapBounds=CurrentRoom.cameraBounds;
                cameraFollow.GetComponent<Camera>().backgroundColor=new Color(.025f,.045f,.04f,1);
            }
            else { cameraFollow.mapBounds=outdoorBounds;cameraFollow.GetComponent<Camera>().backgroundColor=outdoorBackground; }
            Teleport(position,facing);yield return null;IsTransitioning=false;RoomChanged?.Invoke();
        }

        public void ReturnToFarm(Vector2 position){returnPosition=position;UseDoor(CurrentRoom.exit);}
        public void UseDoor(InteriorDoor door)
        {
            if (IsTransitioning) return;
            if (!door.isExit && !Application.CanStreamedLevelBeLoaded(door.scenePath))
            { prompt.Show("Door", "Interior scene is missing from the build scene list."); return; }
            if (door.isExit != (CurrentRoom != null)) return;
            StartCoroutine(Travel(door));
        }
        IEnumerator Travel(InteriorDoor door)
        {
            IsTransitioning = true;
            inventoryUI.SetOpen(false); prompt.panel.SetActive(false);
            bool[] enabledBefore = new bool[blockedInputs.Length];
            for (int i=0;i<blockedInputs.Length;i++) { enabledBefore[i]=blockedInputs[i].enabled; blockedInputs[i].enabled=false; }
            player.SetActionLocked(true);
            curtain.gameObject.SetActive(true);
            yield return Fade(0,1);
            if (!door.isExit)
            {
                CurrentDoorId=door.doorId;
                returnPosition = player.GetComponent<Rigidbody2D>().position;
                returnFacing = player.Facing; outdoorBounds = cameraFollow.mapBounds;
                outdoorBackground = cameraFollow.GetComponent<Camera>().backgroundColor;
                yield return SceneManager.LoadSceneAsync(door.scenePath,LoadSceneMode.Additive);
                var scene = SceneManager.GetSceneByPath(door.scenePath);
                foreach (var root in scene.GetRootGameObjects())
                    if (root.TryGetComponent<InteriorRoom>(out var room)) CurrentRoom=room;
                CurrentRoom.Bind(this);
                cameraFollow.mapBounds=CurrentRoom.cameraBounds;
                cameraFollow.GetComponent<Camera>().backgroundColor=new Color(.025f,.045f,.04f,1);
                Teleport(CurrentRoom.entry.position,0);
            }
            else
            {
                if(CurrentRoom.mine!=null)CurrentRoom.mine.Leave();
                var roomScene=CurrentRoom.gameObject.scene;
                CurrentRoom=null; cameraFollow.mapBounds=outdoorBounds;
                CurrentDoorId="";
                cameraFollow.GetComponent<Camera>().backgroundColor=outdoorBackground;
                Teleport(returnPosition,returnFacing);
                yield return SceneManager.UnloadSceneAsync(roomScene);
            }
            yield return null; // Let the original camera follow settle while covered.
            yield return Fade(1,0);
            curtain.gameObject.SetActive(false);
            for(int i=0;i<blockedInputs.Length;i++) blockedInputs[i].enabled=enabledBefore[i];
            player.SetActionLocked(false);
            IsTransitioning=false;
            RoomChanged?.Invoke();
        }
        void Teleport(Vector2 position,int facing)
        {
            var body=player.GetComponent<Rigidbody2D>();
            body.linearVelocity=Vector2.zero; body.position=position;
            player.transform.position=new Vector3(position.x,position.y,0);
            player.SetFacing(facing); Physics2D.SyncTransforms();
        }
        IEnumerator Fade(float from,float to)
        {
            for(float elapsed=0;elapsed<.12f;elapsed+=Time.unscaledDeltaTime)
            { curtain.alpha=Mathf.Lerp(from,to,elapsed/.12f); yield return null; }
            curtain.alpha=to;
        }
    }
}

