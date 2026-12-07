using System.Collections.Generic;
using TimberHaven.Economy;
using TimberHaven.Items;
using TimberHaven.World;
using UnityEngine;

namespace TimberHaven.Helpers
{
    /// <summary>
    /// A hired stickman. Loop: pick the nearest free tree or rock, walk there through the fence openings,
    /// gather until the bag is full (or nothing is left), walk to the market and sell. Coins go to the player.
    /// Moves without physics, but steers around trees, rocks and buildings in its way.
    /// </summary>
    public sealed class Helper : MonoBehaviour
    {
        private enum State { Idle, ToNode, Gathering, ToMarket, Selling }

        [SerializeField] private Transform stackAnchor;
        [SerializeField] private Transform visual;
        [SerializeField] private Transform toolPivot;
        [SerializeField, Min(0.01f)] private float itemHeight = 0.3f;
        [SerializeField, Min(0.01f)] private float sellInterval = 0.12f;
        [SerializeField, Min(0.1f)] private float bodyRadius = 0.35f;
        [SerializeField, Min(0.1f)] private float lookAhead = 0.9f;

        private readonly List<StackItem> _items = new List<StackItem>();
        private readonly List<Vector3> _path = new List<Vector3>();
        private HelperManager _manager;
        private State _state;
        private ResourceNode _node;
        private float _timer;
        private float _swing;
        private float _bobPhase;
        private float _steerSide = 1f;
        private float _stuckTime;

        public void Init(HelperManager manager) => _manager = manager;

        private int Capacity => Mathf.Max(1, Mathf.RoundToInt(GameManager.Instance ? GameManager.Instance.Stat(UpgradeIds.HelperBag) : 4f));
        private float Speed => GameManager.Instance ? GameManager.Instance.Balance.helperSpeed : 3.2f;

        private void OnDisable() => DropClaim();

        private void Update()
        {
            switch (_state)
            {
                case State.Idle: ChooseWork(); break;
                case State.ToNode: UpdateToNode(); break;
                case State.Gathering: UpdateGathering(); break;
                case State.ToMarket: UpdateToMarket(); break;
                case State.Selling: UpdateSelling(); break;
            }

            if (toolPivot)
            {
                _swing = Mathf.MoveTowards(_swing, 0f, Time.deltaTime * 4f);
                toolPivot.localRotation = Quaternion.Euler(Mathf.Sin(_swing * Mathf.PI) * 70f, 0f, 0f);
            }
        }

        // ------------------------------------------------------------ states

        private void ChooseWork()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;

            if (_items.Count >= Capacity) { GoToMarket(); return; }

            var node = FindFreeNode();
            if (node != null && node.TryClaim(this))
            {
                _node = node;
                Plan(node.transform.position);
                _state = State.ToNode;
                return;
            }
            if (_items.Count > 0) { GoToMarket(); return; }
            _timer = 0.5f; // nothing to do; look again soon
        }

        private void UpdateToNode()
        {
            if (_node == null || !_node.IsAvailable || !_node.isActiveAndEnabled)
            {
                DropClaim();
                _state = State.Idle;
                return;
            }
            if (PlanarDistance(transform.position, _node.transform.position) <= _node.InteractRadius * 0.85f)
            {
                _state = State.Gathering;
                _timer = 0.2f;
                return;
            }
            FollowPath(_node.transform);
        }

        private void UpdateGathering()
        {
            if (_node == null || !_node.IsAvailable || _items.Count >= Capacity)
            {
                DropClaim();
                _state = State.Idle;
                return;
            }
            Face(_node.transform.position);
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;

            if (_node.Harvest(1) > 0 && ItemPool.Instance)
            {
                var item = ItemPool.Instance.Get(_node.Type);
                item.transform.position = _node.DropPoint + Random.insideUnitSphere * 0.25f;
                item.FlyTo(stackAnchor, Slot(_items.Count), 0.35f, 0.8f);
                _items.Add(item);
                _swing = 1f;
            }
            float slowdown = GameManager.Instance ? GameManager.Instance.Balance.helperHitSlowdown : 1.4f;
            _timer = _node.HitInterval * slowdown;
        }

        private void GoToMarket()
        {
            DropClaim();
            if (_manager == null || _manager.Market == null) { _state = State.Idle; _timer = 1f; return; }
            Plan(_manager.Market.transform.position);
            _state = State.ToMarket;
        }

        private void UpdateToMarket()
        {
            var market = _manager ? _manager.Market : null;
            if (market == null) { _state = State.Idle; return; }
            if (PlanarDistance(transform.position, market.transform.position) <= market.Radius * 0.8f)
            {
                _state = State.Selling;
                _timer = 0f;
                return;
            }
            FollowPath(null);
        }

        private void UpdateSelling()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            if (_items.Count == 0)
            {
                _state = State.Idle;
                return;
            }
            var item = _items[_items.Count - 1];
            _items.RemoveAt(_items.Count - 1);
            _manager.Market.Sell(item);
            _timer = sellInterval;
        }

        // ------------------------------------------------------------ movement

        private void Plan(Vector3 target)
        {
            RoutePlanner.Plan(transform.position, target, _manager ? _manager.Doorways : null, _path);
            _stuckTime = 0f;
        }

        /// <summary>Walks toward the next path point; the final point may be a moving/solid target we stop short of.</summary>
        private void FollowPath(Transform finalTarget)
        {
            if (_path.Count == 0) return;
            Vector3 goal = _path[0];
            goal.y = transform.position.y;
            Vector3 to = goal - transform.position;
            float dist = to.magnitude;

            if (_path.Count > 1 && dist < 0.4f)
            {
                _path.RemoveAt(0);
                return;
            }

            Vector3 dir = dist > 0.001f ? to / dist : transform.forward;
            dir = Avoid(dir, finalTarget);
            float step = Speed * Time.deltaTime;
            transform.position += dir * Mathf.Min(step, Mathf.Max(dist, step * 0.5f));
            Face(transform.position + dir);
            Bob(1f);
        }

        /// <summary>If something solid is right ahead (not the target), slide along it.</summary>
        private Vector3 Avoid(Vector3 dir, Transform finalTarget)
        {
            var origin = transform.position + Vector3.up * 0.6f;
            if (Physics.SphereCast(origin, bodyRadius * 0.8f, dir, out var hit, lookAhead, ~0, QueryTriggerInteraction.Ignore)
                && (finalTarget == null || !hit.transform.IsChildOf(finalTarget))
                && hit.collider.GetComponent<CharacterController>() == null)
            {
                _stuckTime += Time.deltaTime;
                // Change side now and then, so a helper can't get stuck in a corner forever.
                if (_stuckTime > 1.5f)
                {
                    _steerSide = -_steerSide;
                    _stuckTime = 0f;
                }
                Vector3 side = Vector3.Cross(Vector3.up, hit.normal).normalized * _steerSide;
                if (Vector3.Dot(side, dir) < 0f) side = -side;
                return (side + hit.normal * 0.3f).normalized;
            }
            _stuckTime = Mathf.Max(0f, _stuckTime - Time.deltaTime);
            return dir;
        }

        private void Face(Vector3 point)
        {
            Vector3 d = point - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 720f * Time.deltaTime);
        }

        private void Bob(float amount)
        {
            if (!visual) return;
            _bobPhase += Time.deltaTime * 9f * amount;
            visual.localPosition = Vector3.up * Mathf.Abs(Mathf.Sin(_bobPhase)) * 0.07f;
        }

        // ------------------------------------------------------------ helpers

        private ResourceNode FindFreeNode()
        {
            ResourceNode best = null;
            float bestSqr = float.MaxValue;
            var all = ResourceNode.Active;
            for (int i = 0; i < all.Count; i++)
            {
                var n = all[i];
                if (!n.IsAvailable || (n.Claimant != null && !ReferenceEquals(n.Claimant, this))) continue;
                float sqr = (n.transform.position - transform.position).sqrMagnitude;
                if (sqr < bestSqr) { best = n; bestSqr = sqr; }
            }
            return best;
        }

        private void DropClaim()
        {
            if (_node != null) _node.ReleaseClaim(this);
            _node = null;
        }

        private Vector3 Slot(int index) => new Vector3(0f, index * itemHeight, 0f);

        private static float PlanarDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}
