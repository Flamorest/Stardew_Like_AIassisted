using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FarmLab
{
    public sealed class InteractionUI : MonoBehaviour
    {
        public GameObject panel;
        public Text message;
        public Text hint;
        public GameObject hintPanel;
        public float duration = 4f;
        float until;
        public void SetHint(string value)
        {
            if (hint != null && hint.text != value) hint.text = value;
            if (hintPanel != null && hintPanel.activeSelf != (value.Length > 0)) hintPanel.SetActive(value.Length > 0);
        }
        public void Show(string speaker, string line)
        {
            message.text = speaker + ":  " + line;
            until = Time.time + duration;
            panel.SetActive(true);
        }
        void Update()
        {
            if (panel.activeSelf && (Time.time >= until || (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)))
                panel.SetActive(false);
        }
    }
}
