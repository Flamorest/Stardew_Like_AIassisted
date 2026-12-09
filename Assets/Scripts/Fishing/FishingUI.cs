using UnityEngine;
using UnityEngine.UI;
namespace FarmLab
{
    public enum ReelResult { Running, Caught, Broken, Escaped }
    public sealed class FishingUI : MonoBehaviour
    {
        public InventoryUI inventoryUI;
        public GameObject panel,statusPanel;
        public Image fishIcon,statusIcon,distanceFill,tensionFill;
        public Image moodBackground;
        public Color normalColor=new Color(.45f,.75f,.65f),warningColor=new Color(1,.75f,.25f),strugglingColor=new Color(1,.4f,.3f),tiredColor=new Color(.45f,.85f,.55f);
        [Range(.5f,3)] public float warningPulseHz=1.5f;
        public Text fishName,distanceText,tensionText,moodText,helpText,statusText;
        [Min(.01f)] public float reelSpeed=.11f,slackSpeed=.025f,tensionGain=.09f,tensionRelease=.30f;
        [Range(.5f,1)] public float breakThreshold=.95f;
        [Min(.05f)] public float breakSeconds=.3f,escapeSeconds=.6f;
        public float Distance { get; private set; }
        public float Tension { get; private set; }
        public FishMood Mood { get; private set; }
        public bool IsOpen=>panel.activeSelf;
        FishDefinition fish;
        float phase,overTension,tooFar,noticeUntil,busyUntil,nextText;
        const string Help="SPACE hold/release: reel/slack\nESC cancel";
        public void Begin(FishDefinition definition)
        {
            fish=definition;Distance=.75f;Tension=.18f;Mood=FishMood.Normal;phase=overTension=tooFar=0;nextText=0;
            statusPanel.SetActive(false);panel.SetActive(true);fishName.text=fish.item.displayName;fishIcon.sprite=fish.item.icon;Draw();
        }
        // Numeric update has no keyboard/render dependencies: the same dt model is used in tests and play.
        public ReelResult Step(float dt,bool held)
        {
            phase+=dt;
            while(phase>=fish.stateDurations[(int)Mood]){phase-=fish.stateDurations[(int)Mood];Mood=(FishMood)(((int)Mood+1)%4);}
            float fight=Mood==FishMood.Struggling?fish.sprintStrength:0;
            if(held)
            {
                Distance-=dt*(reelSpeed+(Mood==FishMood.Tired?.045f:0)-fish.resistance*.03f);
                Tension+=dt*(tensionGain+fish.resistance*.07f+fight*.22f-(Mood==FishMood.Tired?.07f:0));
            }
            else{Distance+=dt*(slackSpeed+fight*.06f);Tension-=dt*tensionRelease;}
            Distance=Mathf.Clamp01(Distance);Tension=Mathf.Clamp01(Tension);
            overTension=Tension>=breakThreshold?overTension+dt:0;tooFar=Distance>=.99f?tooFar+dt:0;
            if(overTension>=breakSeconds)return ReelResult.Broken;
            if(tooFar>=escapeSeconds)return ReelResult.Escaped;
            return Distance<=0?ReelResult.Caught:ReelResult.Running;
        }
        public void Draw()
        {
            Color mood= Mood==FishMood.Warning?warningColor:Mood==FishMood.Struggling?strugglingColor:Mood==FishMood.Tired?tiredColor:normalColor;
            float pulse=Mood==FishMood.Warning?.55f+.2f*Mathf.Sin(Time.unscaledTime*warningPulseHz*Mathf.PI*2):.3f;
            moodBackground.color=new Color(mood.r,mood.g,mood.b,pulse);moodText.color=mood;
            tensionFill.transform.parent.GetComponent<Image>().color=Tension>.8f||Mood==FishMood.Warning?new Color(.30f,.12f,.08f):new Color(.04f,.08f,.08f);
            distanceFill.fillAmount=Distance;tensionFill.fillAmount=Tension;tensionFill.color=Tension>.8f?new Color(.9f,.3f,.2f):new Color(.88f,.66f,.28f);
            if(Time.unscaledTime<nextText)return;nextText=Time.unscaledTime+.1f;
            distanceText.text="DISTANCE LEFT  "+Mathf.CeilToInt(Distance*100)+"%\n0% = caught";tensionText.text="TENSION  "+Mathf.RoundToInt(Tension*100)+"%\n95% held = line breaks";
            moodText.text=Mood==FishMood.Warning?"! WARNING - release":Mood==FishMood.Struggling?"STRUGGLING - slack":Mood==FishMood.Tired?"TIRED - reel now":"NORMAL - steady reel";
            helpText.text=Time.unscaledTime<busyUntil?"BUSY: F5 / F9 after fishing":Help;
        }
        public void Status(string text,Sprite icon=null)
        {panel.SetActive(false);statusPanel.SetActive(true);statusText.text=text;statusIcon.sprite=icon;statusIcon.enabled=icon!=null;noticeUntil=0;}
        public void Notice(string text){Status(text);noticeUntil=Time.unscaledTime+2.5f;}
        public void Busy()
        {
            busyUntil=Time.unscaledTime+1.5f;nextText=0;
            if(!panel.activeSelf&&statusPanel.activeSelf)statusText.text=statusText.text.Split('\n')[0]+"\nBUSY: F5 / F9 after fishing";
        }
        public void Hide(){panel.SetActive(false);statusPanel.SetActive(false);noticeUntil=0;}
        void LateUpdate()
        {
            if(noticeUntil>0&&(Time.unscaledTime>=noticeUntil||inventoryUI.IsOpen||inventoryUI.IsDialogueOpen||inventoryUI.IsQuestOpen))Hide();
        }
    }
}
