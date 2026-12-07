using System.Collections.Generic;
using TimberHaven.Player;
using TimberHaven.World;
using TMPro;
using UnityEngine;

namespace TimberHaven.Guide
{
    /// <summary>
    /// Shows a new player the way: an objective line in the HUD, a bouncing arrow over where to go, and a
    /// small arrow on the ground next to the player pointing there. Disappears once every goal in
    /// <see cref="GuidePlanner.Goals"/> is reached. Re-plans a few times a second, no allocations per frame.
    /// </summary>
    public sealed class BeginnerGuide : MonoBehaviour
    {
        [SerializeField] private CarryStack player;
        [SerializeField] private SellZone market;
        [Tooltip("Bounces over the target.")]
        [SerializeField] private Transform marker;
        [Tooltip("Lies on the ground beside the player, pointing at the target.")]
        [SerializeField] private Transform pointer;
        [SerializeField] private TMP_Text objective;
        [SerializeField, Min(0.05f)] private float replanInterval = 0.25f;
        [SerializeField] private float markerHeight = 3.2f;
        [Tooltip("Marker and pointer hide when the player is this close to the target.")]
        [SerializeField] private float arriveDistance = 2.2f;

        private readonly Dictionary<string, Transform> _pads = new Dictionary<string, Transform>();
        private float _nextPlan;
        private bool _hasTarget;
        private Vector3 _target;
        private float _arrive;

        private void Start()
        {
            foreach (var pad in FindObjectsByType<UpgradePad>(FindObjectsInactive.Include, FindObjectsSortMode.None)) _pads[pad.UpgradeId] = pad.transform;
            foreach (var pad in FindObjectsByType<UnlockPad>(FindObjectsInactive.Include, FindObjectsSortMode.None)) _pads[pad.UnlockId] = pad.transform;
            Plan();
        }

        private void Update()
        {
            if (Time.unscaledTime >= _nextPlan) Plan();
            Place();
        }

        private void Plan()
        {
            _nextPlan = Time.unscaledTime + replanInterval;
            _hasTarget = false;
            var gm = GameManager.Instance;
            if (gm == null || player == null) return;

            int index = GuidePlanner.CurrentGoal(gm.Upgrades.GetLevel, gm.Unlocks.IsUnlocked);
            if (index >= GuidePlanner.Goals.Length)
            {
                // All done: the guide is no longer needed.
                if (objective) objective.gameObject.SetActive(false);
                if (marker) marker.gameObject.SetActive(false);
                if (pointer) pointer.gameObject.SetActive(false);
                enabled = false;
                return;
            }

            GuideGoal goal = GuidePlanner.Goals[index];
            int remaining = goal.Kind == GuideGoalKind.Upgrade
                ? RemainingUpgrade(gm, goal.Id)
                : RemainingUnlock(gm, goal.Id);
            int coins = gm.Wallet.Coins;
            int carriedValue = player.ValueOf(gm.Balance.PriceOf);
            GuideAction action = GuidePlanner.Decide(coins, remaining, player.Count, player.Capacity, carriedValue);

            string text;
            switch (action)
            {
                case GuideAction.Pay:
                    _hasTarget = _pads.TryGetValue(goal.Id, out Transform pad) && pad != null;
                    if (_hasTarget) _target = pad.position;
                    _arrive = arriveDistance * 0.6f;
                    text = $"{goal.Text}: stand on the pad";
                    break;
                case GuideAction.Sell:
                    _hasTarget = market != null;
                    if (_hasTarget) _target = market.transform.position;
                    _arrive = market != null ? market.Radius : arriveDistance;
                    text = "Sell your load at the market";
                    break;
                default:
                    _hasTarget = FindNearestNode(out _target, out _arrive);
                    text = $"{goal.Text}: {remaining - coins} more coins";
                    break;
            }
            if (objective) objective.text = text;
        }

        private static int RemainingUpgrade(GameManager gm, string id)
        {
            var def = gm.Balance.Find(id);
            return def == null ? 0 : gm.Upgrades.Remaining(def);
        }

        private static int RemainingUnlock(GameManager gm, string id)
        {
            var def = gm.Balance.FindUnlock(id);
            return def == null ? 0 : gm.Unlocks.Remaining(def);
        }

        private bool FindNearestNode(out Vector3 position, out float arrive)
        {
            position = default;
            arrive = arriveDistance;
            float best = float.MaxValue;
            Vector3 from = player.transform.position;
            var nodes = ResourceNode.Active;
            for (int i = 0; i < nodes.Count; i++)
            {
                ResourceNode n = nodes[i];
                if (n == null || !n.IsAvailable) continue;
                float d = (n.transform.position - from).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                position = n.transform.position;
                arrive = n.InteractRadius + 0.5f;
            }
            return best < float.MaxValue;
        }

        private void Place()
        {
            Vector3 from = player != null ? player.transform.position : Vector3.zero;
            Vector3 flat = _target - from;
            flat.y = 0f;
            float distance = flat.magnitude;
            bool show = _hasTarget && distance > _arrive;

            if (marker)
            {
                // The marker stays over pads and the market even when you are there (it shows where to stand),
                // but not over trees and rocks you are already gathering.
                if (marker.gameObject.activeSelf != _hasTarget) marker.gameObject.SetActive(_hasTarget);
                if (_hasTarget)
                {
                    float bob = Mathf.Sin(Time.unscaledTime * 4f) * 0.25f;
                    marker.position = _target + Vector3.up * (markerHeight + bob);
                    marker.Rotate(0f, 90f * Time.unscaledDeltaTime, 0f, Space.World);
                }
            }
            if (pointer)
            {
                bool showPointer = show && distance > 4f;
                if (pointer.gameObject.activeSelf != showPointer) pointer.gameObject.SetActive(showPointer);
                if (showPointer)
                {
                    Vector3 dir = flat / distance;
                    pointer.position = from + dir * 1.5f + Vector3.up * 0.08f;
                    pointer.rotation = Quaternion.LookRotation(dir, Vector3.up);
                }
            }
        }
    }
}
