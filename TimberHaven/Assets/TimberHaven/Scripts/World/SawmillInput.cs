using UnityEngine;

namespace TimberHaven.World
{
    /// <summary>Input pad: takes logs (only logs) from the player's pile and gives them to the sawmill.</summary>
    public sealed class SawmillInput : PlayerZone
    {
        [SerializeField] private Sawmill sawmill;
        [SerializeField, Min(0.01f)] private float interval = 0.08f;
        private float _next;

        private void Update()
        {
            if (!sawmill || !PlayerInside() || Time.time < _next) return;
            if (!sawmill.CanAcceptInput || !player.Contains(ResourceType.Wood)) return;
            if (player.TryTakeTopOf(ResourceType.Wood, out var log) && !sawmill.TryDeposit(log))
                player.TryAddExisting(log);
            _next = Time.time + interval;
        }
    }
}
