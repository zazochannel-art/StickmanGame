using System;
using UnityEngine;

namespace TimberHaven.Economy
{
    /// <summary>Stable ids of things bought once. Stored in save files, so never rename them.</summary>
    public static class UnlockIds
    {
        public const string Quarry = "quarry";
        public const string Sawmill = "sawmill";
        public const string PineGrove = "pine_grove";
        public const string AutumnForest = "autumn_forest";
        public const string StoneCliffs = "stone_cliffs";
    }

    /// <summary>An area or building bought once with coins.</summary>
    [Serializable]
    public sealed class UnlockDefinition
    {
        public string id;
        public string displayName;
        [Min(1)] public int cost = 100;
    }
}
