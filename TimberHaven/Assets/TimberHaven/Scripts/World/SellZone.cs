using TimberHaven.Items;
using UnityEngine;

namespace TimberHaven.World
{
    /// <summary>The market stall: takes items off the player's back one by one and pays coins for each.</summary>
    public sealed class SellZone : PlayerZone
    {
        [SerializeField] private Transform pile;
        [SerializeField, Min(0.01f)] private float interval = 0.07f;
        [SerializeField, Min(0.01f)] private float flightTime = 0.28f;

        private float _next;
        private int _inFlight;

        /// <summary>Raised with (item type, coins) when an item reaches the stall.</summary>
        public event System.Action<ResourceType, int> Sold;

        private void Update()
        {
            if (!PlayerInside() || Time.time < _next || player.Count == 0) return;
            if (!player.TryTakeTop(out var item)) return;
            Sell(item);
            _next = Time.time + interval;
        }

        public float Radius => radius;
        public Vector3 PilePosition => pile ? pile.position : transform.position;

        /// <summary>Flies an item to the stall and pays for it on arrival. Used by the player and by helpers.</summary>
        public void Sell(StackItem item)
        {
            if (item == null) return;
            var gm = GameManager.Instance;
            int price = gm ? gm.Balance.PriceOf(item.Type) : 0;
            Transform target = pile ? pile : transform;
            Vector3 slot = Vector3.up * (0.15f * (_inFlight % 6));
            _inFlight++;

            item.FlyTo(target, slot, flightTime, 1.4f, () =>
            {
                _inFlight--;
                if (GameManager.Instance) GameManager.Instance.Wallet.Add(price);
                Sold?.Invoke(item.Type, price);
                if (ItemPool.Instance) ItemPool.Instance.Release(item);
            });
        }
    }
}
