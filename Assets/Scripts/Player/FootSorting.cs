using UnityEngine;

namespace FarmLab
{
    [ExecuteAlways, RequireComponent(typeof(SpriteRenderer))]
    public sealed class FootSorting : MonoBehaviour
    {
        SpriteRenderer visual;
        void OnEnable() => visual = GetComponent<SpriteRenderer>();
        void LateUpdate() => visual.sortingOrder = Order(transform.position.y);
        public static int Order(float footY) => 2000 - Mathf.RoundToInt(footY * 16);
    }
}
