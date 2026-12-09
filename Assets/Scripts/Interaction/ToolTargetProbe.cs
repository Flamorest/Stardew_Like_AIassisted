using UnityEngine;

namespace FarmLab
{
    public interface IToolTarget
    {
        bool Accepts(ToolKind tool);
        void OnToolHit(ToolKind tool);
    }

    public sealed class ToolTargetProbe : MonoBehaviour, IToolTarget
    {
        public ToolKind acceptedTool = ToolKind.Axe;
        public Color hitColor = new Color(1,.7f,.3f);
        public int HitCount { get; private set; }
        SpriteRenderer visual;
        Color original;
        float until;
        void Awake() { visual = GetComponent<SpriteRenderer>(); original = visual.color; }
        public bool Accepts(ToolKind tool) => tool == acceptedTool;
        public void OnToolHit(ToolKind tool)
        {
            if (!Accepts(tool)) return;
            HitCount++; until = Time.time + .22f; visual.color = hitColor;
        }
        void Update()
        {
            if (until > 0 && Time.time >= until) { visual.color = original; until = 0; }
        }
        void OnDisable() { if (visual != null) visual.color = original; }
    }
}
