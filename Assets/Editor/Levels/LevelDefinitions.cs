namespace EchoRun.EditorTools
{
    /// <summary>One level the setup tools build: catalog entry, scene file and the code that builds its layout.</summary>
    internal sealed class LevelDefinition
    {
        /// <summary>Builds the level scene in memory and returns its checkpoints in order.</summary>
        internal delegate EchoRun.Levels.Checkpoint[] Builder(out Milestone3Setup.TutorialScene level);

        public readonly string Id;
        public readonly string DisplayName;
        public readonly string SceneName;
        public readonly Builder Build;

        public LevelDefinition(string id, string displayName, string sceneName, Builder build)
        {
            Id = id;
            DisplayName = displayName;
            SceneName = sceneName;
            Build = build;
        }

        public string ScenePath => Milestone1Setup.ScenesFolder + "/" + SceneName + ".unity";
    }

    /// <summary>The built-in levels, in play order. The level select unlocks them one after another.</summary>
    internal static class LevelDefinitions
    {
        internal static readonly LevelDefinition[] All =
        {
            new LevelDefinition(Milestone4Setup.TutorialLevelId, "Tutorial", "L01_Tutorial", Milestone4Setup.BuildTutorial),
            new LevelDefinition(Level02Timing.Id, "Timing", Level02Timing.Id, Level02Timing.Build),
            new LevelDefinition(Level03SkySteps.Id, "Sky Steps", Level03SkySteps.Id, Level03SkySteps.Build),
        };
    }
}
