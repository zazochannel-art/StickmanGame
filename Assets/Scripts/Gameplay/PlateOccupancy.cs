namespace EchoRun.Gameplay
{
    /// <summary>
    /// Fixed-capacity set of the objects standing on a pressure plate (compared by reference).
    /// An object entering twice is counted once. No allocations after construction.
    /// Pure C# so the counting rules are unit-testable outside Unity.
    /// </summary>
    public sealed class PlateOccupancy<T> where T : class
    {
        private readonly T[] _items;
        private int _count;

        public PlateOccupancy(int capacity)
        {
            _items = new T[capacity < 1 ? 1 : capacity];
        }

        public int Count => _count;
        public int Capacity => _items.Length;
        public bool IsOccupied => _count > 0;
        public T ItemAt(int index) => _items[index];

        /// <summary>Adds an occupant. Returns false if it is already present or the set is full.</summary>
        public bool Add(T item)
        {
            if (item == null || Contains(item) || _count >= _items.Length) return false;
            _items[_count++] = item;
            return true;
        }

        /// <summary>Removes an occupant. Returns true if it was present.</summary>
        public bool Remove(T item)
        {
            for (int i = 0; i < _count; i++)
            {
                if (!ReferenceEquals(_items[i], item)) continue;
                RemoveAt(i);
                return true;
            }
            return false;
        }

        /// <summary>Removes the occupant at <paramref name="index"/>. Order is not kept; iterate backwards when removing.</summary>
        public void RemoveAt(int index)
        {
            if (index < 0 || index >= _count) return;
            _count--;
            _items[index] = _items[_count];
            _items[_count] = null;
        }

        public bool Contains(T item)
        {
            for (int i = 0; i < _count; i++)
                if (ReferenceEquals(_items[i], item)) return true;
            return false;
        }

        public void Clear()
        {
            for (int i = 0; i < _count; i++) _items[i] = null;
            _count = 0;
        }
    }
}
