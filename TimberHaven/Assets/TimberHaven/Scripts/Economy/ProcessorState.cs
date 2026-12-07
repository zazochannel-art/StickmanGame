using System;

namespace TimberHaven.Economy
{
    /// <summary>
    /// A machine that turns one input item into one output item every few seconds,
    /// while it has input and room for output. Pure logic; the Sawmill shows it.
    /// </summary>
    public sealed class ProcessorState
    {
        public int Input { get; private set; }
        public int Output { get; private set; }
        public int MaxInput { get; }
        public int MaxOutput { get; }
        public float SecondsPerItem { get; }
        /// <summary>0 to 1 progress of the item being made.</summary>
        public float Progress => SecondsPerItem <= 0f ? 0f : _timer / SecondsPerItem;
        public bool IsWorking => Input > 0 && Output < MaxOutput;
        public bool CanAcceptInput => Input < MaxInput;

        private float _timer;

        public ProcessorState(int maxInput, int maxOutput, float secondsPerItem, int input = 0, int output = 0)
        {
            if (maxInput < 1) throw new ArgumentOutOfRangeException(nameof(maxInput));
            if (maxOutput < 1) throw new ArgumentOutOfRangeException(nameof(maxOutput));
            MaxInput = maxInput;
            MaxOutput = maxOutput;
            SecondsPerItem = Math.Max(0.01f, secondsPerItem);
            Input = Math.Max(0, Math.Min(input, maxInput));
            Output = Math.Max(0, Math.Min(output, maxOutput));
        }

        public bool TryAddInput()
        {
            if (!CanAcceptInput) return false;
            Input++;
            return true;
        }

        public bool TryTakeOutput()
        {
            if (Output == 0) return false;
            Output--;
            return true;
        }

        /// <summary>Advances time. Returns how many items were finished.</summary>
        public int Tick(float deltaTime)
        {
            if (!IsWorking)
            {
                _timer = 0f;
                return 0;
            }
            _timer += Math.Max(0f, deltaTime);
            int made = 0;
            while (_timer >= SecondsPerItem && IsWorking)
            {
                _timer -= SecondsPerItem;
                Input--;
                Output++;
                made++;
            }
            if (!IsWorking) _timer = 0f;
            return made;
        }
    }
}
