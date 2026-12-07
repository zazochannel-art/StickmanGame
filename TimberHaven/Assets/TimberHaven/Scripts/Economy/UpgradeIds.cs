namespace TimberHaven.Economy
{
    /// <summary>Stable ids of the upgrades. They are stored in save files, so never rename them.</summary>
    public static class UpgradeIds
    {
        /// <summary>How many items the backpack holds.</summary>
        public const string Capacity = "capacity";
        /// <summary>Walking speed in metres per second.</summary>
        public const string Speed = "speed";
        /// <summary>Items gathered per hit.</summary>
        public const string Tool = "tool";
        /// <summary>How many helpers are hired.</summary>
        public const string Helpers = "helpers";
        /// <summary>How many items each helper carries.</summary>
        public const string HelperBag = "helper_bag";
    }
}
