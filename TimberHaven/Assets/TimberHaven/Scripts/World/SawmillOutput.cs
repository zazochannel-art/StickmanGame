using UnityEngine;

namespace TimberHaven.World
{
    /// <summary>Output pad: moves finished planks onto the player's pile while there is room.</summary>
    public sealed class SawmillOutput : PlayerZone
    {
        [SerializeField] private Sawmill sawmill;
        [SerializeField, Min(0.01f)] private float interval = 0.08f;
        private float _next;

        private void Update()
        {
            if (!sawmill || !PlayerInside() || Time.time < _next) return;
            if (player.IsFull || !sawmill.HasOutput) return;
            if (sawmill.TryWithdraw(out var plank)) player.TryAddExisting(plank);
            _next = Time.time + interval;
        }
    }
}
