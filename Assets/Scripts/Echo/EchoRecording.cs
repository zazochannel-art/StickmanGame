using UnityEngine;

namespace EchoRun.Echo
{
    /// <summary>
    /// A fixed-capacity, time-ordered list of <see cref="EchoFrame"/> samples, plus interpolated lookup.
    /// The array is allocated once (sized for the longest allowed recording) and reused for every
    /// recording, so recording and playback allocate nothing during gameplay.
    /// </summary>
    public sealed class EchoRecording
    {
        private const EchoFrameFlags EventFlags = EchoFrameFlags.Jumped | EchoFrameFlags.AirJumped;
        private const EchoFrameFlags StateFlags = EchoFrameFlags.Grounded | EchoFrameFlags.Dashing;

        private readonly EchoFrame[] _frames;
        private int _count;

        public EchoRecording(int capacity)
        {
            _frames = new EchoFrame[Mathf.Max(2, capacity)];
        }

        public int Count => _count;
        public int Capacity => _frames.Length;
        public bool IsFull => _count >= _frames.Length;

        /// <summary>Time of the last sample (0 when empty).</summary>
        public float Duration => _count > 0 ? _frames[_count - 1].Time : 0f;

        /// <summary>Player run speed at record time, so the Echo's run cycle can be scaled the same way.</summary>
        public float ReferenceRunSpeed { get; set; } = 6f;

        public EchoFrame this[int index] => _frames[index];

        public void Clear() => _count = 0;

        /// <summary>
        /// Appends a sample. Times must not go backwards. A sample with the same time as the last one
        /// replaces it (event flags are kept so a jump is never lost). Returns false when full.
        /// </summary>
        public bool TryAdd(in EchoFrame frame)
        {
            if (_count > 0)
            {
                ref EchoFrame last = ref _frames[_count - 1];
                if (frame.Time < last.Time) return false;
                if (frame.Time == last.Time)
                {
                    EchoFrameFlags keptEvents = last.Flags & EventFlags;
                    last = frame;
                    last.Flags |= keptEvents;
                    return true;
                }
            }

            if (IsFull) return false;
            _frames[_count++] = frame;
            return true;
        }

        /// <summary>Copies another recording into this one without allocating. Extra samples are dropped if this one is smaller.</summary>
        public void CopyFrom(EchoRecording source)
        {
            int n = Mathf.Min(source._count, _frames.Length);
            System.Array.Copy(source._frames, _frames, n);
            _count = n;
            ReferenceRunSpeed = source.ReferenceRunSpeed;
        }

        /// <summary>
        /// Interpolated pose at <paramref name="time"/> (clamped to the recording).
        /// <paramref name="cursor"/> remembers the last segment so sequential playback is O(1);
        /// start it at 0 and keep passing the same variable.
        /// </summary>
        public void Evaluate(float time, ref int cursor, out Vector3 position, out Quaternion rotation,
                             out float horizontalSpeed, out EchoFrameFlags stateFlags)
        {
            if (_count == 0)
            {
                position = Vector3.zero;
                rotation = Quaternion.identity;
                horizontalSpeed = 0f;
                stateFlags = EchoFrameFlags.None;
                return;
            }

            if (_count == 1 || time <= _frames[0].Time)
            {
                cursor = 0;
                Read(_frames[0], out position, out rotation, out horizontalSpeed, out stateFlags);
                return;
            }

            if (time >= _frames[_count - 1].Time)
            {
                cursor = _count - 2;
                Read(_frames[_count - 1], out position, out rotation, out horizontalSpeed, out stateFlags);
                return;
            }

            if (cursor < 0 || cursor >= _count - 1 || _frames[cursor].Time > time) cursor = 0;
            while (cursor < _count - 2 && _frames[cursor + 1].Time <= time) cursor++;

            ref readonly EchoFrame a = ref _frames[cursor];
            ref readonly EchoFrame b = ref _frames[cursor + 1];
            float span = b.Time - a.Time;
            float t = span > 0f ? (time - a.Time) / span : 1f;

            position = Vector3.Lerp(a.Position, b.Position, t);
            rotation = Quaternion.Slerp(a.Rotation, b.Rotation, t);
            horizontalSpeed = Mathf.Lerp(a.HorizontalSpeed, b.HorizontalSpeed, t);
            // Discrete state (grounded, dashing) comes from the earlier sample.
            stateFlags = a.Flags & StateFlags;
        }

        /// <summary>
        /// Jump events recorded in samples with fromTime &lt; Time &lt;= toTime. Used by playback to
        /// fire the same jump / double-jump events the player fired.
        /// </summary>
        public EchoFrameFlags CollectEvents(float fromTime, float toTime)
        {
            EchoFrameFlags result = EchoFrameFlags.None;
            for (int i = 0; i < _count; i++)
            {
                float t = _frames[i].Time;
                if (t <= fromTime) continue;
                if (t > toTime) break;
                result |= _frames[i].Flags & EventFlags;
            }
            return result;
        }

        private static void Read(in EchoFrame f, out Vector3 position, out Quaternion rotation,
                                 out float horizontalSpeed, out EchoFrameFlags stateFlags)
        {
            position = f.Position;
            rotation = f.Rotation;
            horizontalSpeed = f.HorizontalSpeed;
            stateFlags = f.Flags & StateFlags;
        }
    }
}
