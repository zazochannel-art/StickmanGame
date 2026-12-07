using TimberHaven.Economy;
using TimberHaven.Items;
using TimberHaven.Save;
using TMPro;
using UnityEngine;

namespace TimberHaven.World
{
    /// <summary>
    /// Turns logs into planks. Logs are dropped at the input pad, planks are picked up at the
    /// output pad (see <see cref="SawmillInput"/> and <see cref="SawmillOutput"/>). Keeps working while
    /// the player is away, and its piles are saved.
    /// </summary>
    public sealed class Sawmill : MonoBehaviour, ISaveParticipant
    {
        [SerializeField] private string saveId = "sawmill";
        [SerializeField] private ItemPile inputPile;
        [SerializeField] private ItemPile outputPile;
        [Tooltip("Where finished planks come out before flying to the output pile.")]
        [SerializeField] private Transform machinePoint;
        [Tooltip("Spins while working.")]
        [SerializeField] private Transform blade;
        [SerializeField] private float bladeSpeed = 720f;
        [SerializeField] private TMP_Text label;

        private ProcessorState _state;
        private int _lastInput = -1, _lastOutput = -1;

        public bool CanAcceptInput => _state != null && _state.CanAcceptInput;
        public bool HasOutput => _state != null && _state.Output > 0;

        private void Start()
        {
            var gm = GameManager.Instance;
            var b = gm ? gm.Balance : null;
            var saved = gm && gm.Loaded != null ? gm.Loaded.FindProcessor(saveId) : null;
            _state = new ProcessorState(
                b ? b.sawmillMaxInput : 30,
                b ? b.sawmillMaxOutput : 30,
                b ? b.sawmillSecondsPerPlank : 1.2f,
                saved?.input ?? 0,
                saved?.output ?? 0);

            if (ItemPool.Instance)
            {
                for (int i = 0; i < _state.Input; i++) inputPile.AddInstant(ItemPool.Instance.Get(ResourceType.Wood));
                for (int i = 0; i < _state.Output; i++) outputPile.AddInstant(ItemPool.Instance.Get(ResourceType.Plank));
            }
            if (gm) gm.Register(this);
        }

        private void OnDestroy()
        {
            if (GameManager.Instance) GameManager.Instance.Unregister(this);
        }

        /// <summary>Accepts a log taken from the player. False when the input pile is full.</summary>
        public bool TryDeposit(StackItem log)
        {
            if (_state == null || log == null || !_state.TryAddInput()) return false;
            inputPile.AddFlying(log);
            GameManager.Instance?.MarkDirty();
            return true;
        }

        /// <summary>Hands out a finished plank, or false when none is ready.</summary>
        public bool TryWithdraw(out StackItem plank)
        {
            plank = null;
            if (_state == null || !_state.TryTakeOutput()) return false;
            plank = outputPile.TakeTop();
            if (plank == null && ItemPool.Instance)
            {
                plank = ItemPool.Instance.Get(ResourceType.Plank);
                plank.transform.position = outputPile.transform.position;
            }
            GameManager.Instance?.MarkDirty();
            return plank != null;
        }

        public void WriteTo(SaveData data)
        {
            if (_state == null) return;
            var e = data.FindProcessor(saveId);
            if (e == null)
            {
                e = new ProcessorEntry { id = saveId };
                data.processors.Add(e);
            }
            e.input = _state.Input;
            e.output = _state.Output;
        }

        private void Update()
        {
            if (_state == null) return;
            int made = _state.Tick(Time.deltaTime);
            for (int i = 0; i < made; i++)
            {
                var log = inputPile.TakeBottom();
                if (log && ItemPool.Instance) ItemPool.Instance.Release(log);
                if (!ItemPool.Instance) continue;
                var plank = ItemPool.Instance.Get(ResourceType.Plank);
                plank.transform.position = machinePoint ? machinePoint.position : transform.position;
                plank.transform.rotation = Quaternion.identity;
                outputPile.AddFlying(plank, 0.35f, 0.6f);
            }
            if (made > 0) GameManager.Instance?.MarkDirty();

            if (blade && _state.IsWorking) blade.Rotate(0f, 0f, bladeSpeed * Time.deltaTime, Space.Self);

            if (label && (_state.Input != _lastInput || _state.Output != _lastOutput))
            {
                _lastInput = _state.Input;
                _lastOutput = _state.Output;
                label.text = $"Sawmill\n<size=70%>logs {_state.Input}/{_state.MaxInput}  planks {_state.Output}/{_state.MaxOutput}</size>";
            }
        }
    }
}
