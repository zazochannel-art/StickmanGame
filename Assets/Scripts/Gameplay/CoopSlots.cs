using System;

namespace EchoRun.Gameplay
{
    /// <summary>
    /// Assigns each connected player a slot (0..capacity-1): the lowest free one. The slot picks
    /// the spawn point and the player colour, so it is decided by the host only, never by join order
    /// on each device. Pure logic, unit-tested.
    /// </summary>
    public sealed class CoopSlots
    {
        private const ulong Free = ulong.MaxValue;
        private readonly ulong[] _owners;

        public CoopSlots(int capacity)
        {
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            _owners = new ulong[capacity];
            for (int i = 0; i < capacity; i++) _owners[i] = Free;
        }

        public int Capacity => _owners.Length;

        /// <summary>Returns the player's slot, assigning the lowest free one if needed; -1 if all are taken.</summary>
        public int Assign(ulong clientId)
        {
            int existing = SlotOf(clientId);
            if (existing >= 0) return existing;
            for (int i = 0; i < _owners.Length; i++)
            {
                if (_owners[i] != Free) continue;
                _owners[i] = clientId;
                return i;
            }
            return -1;
        }

        /// <summary>Frees the player's slot. Returns the freed slot or -1.</summary>
        public int Release(ulong clientId)
        {
            int slot = SlotOf(clientId);
            if (slot >= 0) _owners[slot] = Free;
            return slot;
        }

        public int SlotOf(ulong clientId)
        {
            if (clientId == Free) return -1;
            for (int i = 0; i < _owners.Length; i++)
            {
                if (_owners[i] == clientId) return i;
            }
            return -1;
        }
    }

    /// <summary>Packs up to 32 on/off states (e.g. pressure plates) into one int for cheap replication.</summary>
    public static class BitMask32
    {
        public const int MaxBits = 32;

        public static int Set(int mask, int index, bool on)
        {
            if (index < 0 || index >= MaxBits) throw new ArgumentOutOfRangeException(nameof(index));
            int bit = 1 << index;
            return on ? mask | bit : mask & ~bit;
        }

        public static bool Get(int mask, int index)
        {
            if (index < 0 || index >= MaxBits) return false;
            return (mask & (1 << index)) != 0;
        }
    }
}
