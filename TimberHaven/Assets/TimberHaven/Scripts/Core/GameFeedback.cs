using System.Collections.Generic;
using TimberHaven.Audio;
using TimberHaven.Fx;
using TimberHaven.Player;
using TimberHaven.UI;
using TimberHaven.World;
using UnityEngine;

namespace TimberHaven
{
    /// <summary>
    /// Turns game events into sound, particles and flying coins. Gameplay code only raises events;
    /// this is the one place that decides how they look and sound.
    /// </summary>
    public sealed class GameFeedback : MonoBehaviour
    {
        [SerializeField] private CarryStack player;
        [SerializeField] private CoinFlyFx coinFly;
        [Tooltip("Helpers further than this from the player are silent (their particles still show).")]
        [SerializeField, Min(1f)] private float hearingDistance = 10f;

        private static readonly Color WoodChips = new Color(0.85f, 0.6f, 0.3f);
        private static readonly Color StoneDust = new Color(0.75f, 0.76f, 0.8f);
        private static readonly Color Gold = new Color(1f, 0.85f, 0.25f);

        private readonly Dictionary<string, Vector3> _unlockPads = new Dictionary<string, Vector3>();
        private readonly List<SellZone> _markets = new List<SellZone>();
        private int _lastCount;
        private float _lastPayTick;

        private void Start()
        {
            ResourceNode.Harvested += OnHarvested;

            if (player)
            {
                _lastCount = player.Count;
                player.Changed += OnStackChanged;
            }
            foreach (var m in FindObjectsByType<SellZone>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                _markets.Add(m);
                var market = m;
                m.Sold += (type, price) => OnSold(market);
            }
            foreach (var pad in FindObjectsByType<UnlockPad>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                _unlockPads[pad.UnlockId] = pad.transform.position;

            var gm = GameManager.Instance;
            if (gm == null) return;
            gm.Upgrades.LevelChanged += OnLevelUp;
            gm.Upgrades.ProgressChanged += OnPaid;
            gm.Unlocks.Unlocked += OnUnlocked;
            gm.Unlocks.ProgressChanged += OnPaid;
        }

        private void OnDestroy()
        {
            ResourceNode.Harvested -= OnHarvested;
            if (player) player.Changed -= OnStackChanged;
            var gm = GameManager.Instance;
            if (gm == null) return;
            gm.Upgrades.LevelChanged -= OnLevelUp;
            gm.Upgrades.ProgressChanged -= OnPaid;
            gm.Unlocks.Unlocked -= OnUnlocked;
            gm.Unlocks.ProgressChanged -= OnPaid;
        }

        private void OnHarvested(ResourceNode node, int count)
        {
            bool stone = node.Type == ResourceType.Stone;
            if (FxManager.Instance)
                FxManager.Instance.Burst(node.DropPoint, stone ? StoneDust : WoodChips, 6 + count * 2, 3.5f, stone ? 0.14f : 0.12f);

            float volume = 1f;
            if (player)
            {
                float d = Vector3.Distance(player.transform.position, node.transform.position);
                volume = Mathf.Clamp01(1f - (d - 2f) / hearingDistance);
            }
            if (AudioManager.Instance) AudioManager.Instance.Play(stone ? SfxId.Clack : SfxId.Chop, volume);
        }

        private void OnStackChanged()
        {
            int count = player.Count;
            if (count > _lastCount && AudioManager.Instance) AudioManager.Instance.Play(SfxId.Pick, 0.5f, 0.15f);
            _lastCount = count;
        }

        private void OnSold(SellZone market)
        {
            if (AudioManager.Instance) AudioManager.Instance.Play(SfxId.Coin, 0.6f, 0.1f);
            if (coinFly) coinFly.FlyFromWorld(market.PilePosition);
        }

        private void OnPaid(string id)
        {
            if (Time.unscaledTime - _lastPayTick < 0.07f) return;
            _lastPayTick = Time.unscaledTime;
            if (AudioManager.Instance) AudioManager.Instance.Play(SfxId.Pay, 0.35f, 0.05f);
        }

        private void OnLevelUp(string id, int level)
        {
            if (AudioManager.Instance) AudioManager.Instance.Play(SfxId.Upgrade, 0.9f, 0f);
            if (FxManager.Instance && player) FxManager.Instance.Ring(player.transform.position, Gold, 1f, 24);
        }

        private void OnUnlocked(string id)
        {
            if (AudioManager.Instance) AudioManager.Instance.Play(SfxId.Unlock, 1f, 0f);
            if (FxManager.Instance && _unlockPads.TryGetValue(id, out var pos))
            {
                FxManager.Instance.Ring(pos, Gold, 1.5f, 40);
                FxManager.Instance.Burst(pos + Vector3.up, Color.white, 30, 6f, 0.25f, 0.9f);
            }
        }
    }
}
