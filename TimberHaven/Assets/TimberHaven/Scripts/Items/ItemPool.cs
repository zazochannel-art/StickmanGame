using System.Collections.Generic;
using UnityEngine;

namespace TimberHaven.Items
{
    /// <summary>Reuses item objects so gathering and selling never allocate during play.</summary>
    public sealed class ItemPool : MonoBehaviour
    {
        public static ItemPool Instance { get; private set; }

        [SerializeField] private StackItem woodTemplate;
        [SerializeField] private StackItem stoneTemplate;
        [SerializeField] private StackItem plankTemplate;

        private readonly Dictionary<ResourceType, Stack<StackItem>> _free = new Dictionary<ResourceType, Stack<StackItem>>();

        private void Awake()
        {
            Instance = this;
            if (woodTemplate) woodTemplate.gameObject.SetActive(false);
            if (stoneTemplate) stoneTemplate.gameObject.SetActive(false);
            if (plankTemplate) plankTemplate.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public StackItem Get(ResourceType type)
        {
            if (!_free.TryGetValue(type, out var stack))
            {
                stack = new Stack<StackItem>();
                _free[type] = stack;
            }

            StackItem item = stack.Count > 0 ? stack.Pop() : Instantiate(TemplateFor(type), transform);
            item.gameObject.SetActive(true);
            item.Init(type);
            return item;
        }

        public void Release(StackItem item)
        {
            if (item == null) return;
            item.Stop();
            item.gameObject.SetActive(false);
            item.transform.SetParent(transform, false);
            if (!_free.TryGetValue(item.Type, out var stack))
            {
                stack = new Stack<StackItem>();
                _free[item.Type] = stack;
            }
            stack.Push(item);
        }

        private StackItem TemplateFor(ResourceType type)
        {
            switch (type)
            {
                case ResourceType.Stone: return stoneTemplate;
                case ResourceType.Plank: return plankTemplate;
                default: return woodTemplate;
            }
        }
    }
}
