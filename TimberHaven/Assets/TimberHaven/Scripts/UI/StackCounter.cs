using TimberHaven.Player;
using TMPro;
using UnityEngine;

namespace TimberHaven.UI
{
    /// <summary>Shows "items / capacity" and turns red with "FULL" when the backpack is full.</summary>
    public sealed class StackCounter : MonoBehaviour
    {
        [SerializeField] private CarryStack stack;
        [SerializeField] private TMP_Text text;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color fullColor = new Color(1f, 0.35f, 0.3f);

        private int _lastCount = -1;
        private int _lastCapacity = -1;

        private void Update()
        {
            if (!stack || !text) return;
            int count = stack.Count, cap = stack.Capacity;
            if (count == _lastCount && cap == _lastCapacity) return;
            _lastCount = count;
            _lastCapacity = cap;
            bool full = count >= cap;
            text.text = full ? $"FULL  {count}/{cap}" : $"{count}/{cap}";
            text.color = full ? fullColor : normalColor;
        }
    }
}
