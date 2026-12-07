using System;

namespace TimberHaven.Economy
{
    /// <summary>How many coins a pad takes per tick, so a full price drains in about <c>chunks</c> ticks.</summary>
    public static class ChunkPayment
    {
        public static int Amount(int totalCost, int remaining, int coins, int chunks)
        {
            if (totalCost <= 0 || remaining <= 0 || coins <= 0) return 0;
            int chunk = Math.Max(1, (int)Math.Ceiling(totalCost / (double)Math.Max(1, chunks)));
            return Math.Min(chunk, Math.Min(remaining, coins));
        }
    }
}
