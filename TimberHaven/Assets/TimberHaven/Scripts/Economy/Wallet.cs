using System;

namespace TimberHaven.Economy
{
    /// <summary>Holds the player's coins. Pure C#, so it can be unit tested.</summary>
    public sealed class Wallet
    {
        public int Coins { get; private set; }

        /// <summary>Raised with the new balance after every change.</summary>
        public event Action<int> Changed;

        public Wallet(int startingCoins = 0)
        {
            if (startingCoins < 0) throw new ArgumentOutOfRangeException(nameof(startingCoins));
            Coins = startingCoins;
        }

        public void Add(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            if (amount == 0) return;
            Coins = (int)Math.Min(int.MaxValue, (long)Coins + amount);
            Changed?.Invoke(Coins);
        }

        public bool TrySpend(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            if (amount > Coins) return false;
            if (amount == 0) return true;
            Coins -= amount;
            Changed?.Invoke(Coins);
            return true;
        }
    }
}
