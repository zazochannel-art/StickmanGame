using System;
using TimberHaven.Economy;

namespace TimberHaven.Guide
{
    public enum GuideAction { Gather, Sell, Pay, Done }

    public enum GuideGoalKind { Upgrade, Unlock }

    /// <summary>One step of the beginner guide: buy the first level of an upgrade, or buy an area.</summary>
    public readonly struct GuideGoal
    {
        public readonly string Id;
        public readonly GuideGoalKind Kind;
        public readonly string Text;

        public GuideGoal(string id, GuideGoalKind kind, string text)
        {
            Id = id;
            Kind = kind;
            Text = text;
        }
    }

    /// <summary>
    /// Decides what a new player should do next (pure logic, unit tested): the goals come in a fixed order,
    /// and for the current goal the player either gathers, sells, or pays on the goal's pad.
    /// </summary>
    public static class GuidePlanner
    {
        public static readonly GuideGoal[] Goals =
        {
            new GuideGoal(UpgradeIds.Capacity, GuideGoalKind.Upgrade, "Buy a bigger backpack"),
            new GuideGoal(UnlockIds.Quarry, GuideGoalKind.Unlock, "Open the Stone Quarry"),
            new GuideGoal(UnlockIds.Sawmill, GuideGoalKind.Unlock, "Build the sawmill"),
            new GuideGoal(UpgradeIds.Helpers, GuideGoalKind.Upgrade, "Hire a helper"),
            new GuideGoal(UnlockIds.PineGrove, GuideGoalKind.Unlock, "Open the Pine Grove"),
            new GuideGoal(UnlockIds.AutumnForest, GuideGoalKind.Unlock, "Open the Autumn Forest"),
            new GuideGoal(UnlockIds.StoneCliffs, GuideGoalKind.Unlock, "Open the Stone Cliffs"),
        };

        /// <summary>Index of the first goal not reached yet, or <see cref="Goals"/>.Length when all are done.</summary>
        public static int CurrentGoal(Func<string, int> upgradeLevel, Func<string, bool> isUnlocked)
        {
            for (int i = 0; i < Goals.Length; i++)
            {
                GuideGoal g = Goals[i];
                bool done = g.Kind == GuideGoalKind.Upgrade ? upgradeLevel(g.Id) >= 1 : isUnlocked(g.Id);
                if (!done) return i;
            }
            return Goals.Length;
        }

        /// <summary>
        /// What to do for a goal that still needs <paramref name="remaining"/> coins:
        /// pay once the coins are there; sell when the backpack is full or its load covers the rest; otherwise gather.
        /// </summary>
        public static GuideAction Decide(int coins, int remaining, int carried, int capacity, int carriedValue)
        {
            if (remaining <= 0) return GuideAction.Done;
            if (coins >= remaining) return GuideAction.Pay;
            if (carried > 0 && (carried >= capacity || coins + carriedValue >= remaining)) return GuideAction.Sell;
            return GuideAction.Gather;
        }
    }
}
