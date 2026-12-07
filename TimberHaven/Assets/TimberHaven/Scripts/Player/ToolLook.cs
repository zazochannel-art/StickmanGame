using TimberHaven.Economy;
using TimberHaven.World;
using UnityEngine;

namespace TimberHaven.Player
{
    /// <summary>
    /// Shows the right tool in the stickman's hand: an axe for trees, a pickaxe for rocks,
    /// and the upgraded (metal) version once the Axe upgrade reaches <see cref="upgradedFromLevel"/>.
    /// Any of the four objects may be missing; the choice then falls back to what exists.
    /// </summary>
    public sealed class ToolLook : MonoBehaviour
    {
        [SerializeField] private PlayerHarvester harvester;
        [SerializeField] private GameObject axe;
        [SerializeField] private GameObject axeUpgraded;
        [SerializeField] private GameObject pickaxe;
        [SerializeField] private GameObject pickaxeUpgraded;
        [SerializeField, Min(0)] private int upgradedFromLevel = 2;

        private bool _forStone;
        private int _shown = -1;

        private void Update()
        {
            // Keep the last tool used while walking around.
            if (harvester && harvester.Target != null) _forStone = harvester.Target.Type == ResourceType.Stone;
            int level = GameManager.Instance ? GameManager.Instance.Upgrades.GetLevel(UpgradeIds.Tool) : 0;
            int pick = ToolChoice.Pick(_forStone, level, upgradedFromLevel);
            if (pick == _shown) return;
            _shown = pick;

            var options = new[] { axe, axeUpgraded, pickaxe, pickaxeUpgraded };
            // Fall back: upgraded -> basic of the same kind -> basic axe.
            GameObject chosen = options[pick] ? options[pick] : options[pick & 2] ? options[pick & 2] : axe;
            foreach (var o in options)
                if (o) o.SetActive(o == chosen);
        }
    }

    /// <summary>Which tool to show (kept apart from the component so it can be tested without Unity).</summary>
    public static class ToolChoice
    {
        /// <summary>0 axe, 1 upgraded axe, 2 pickaxe, 3 upgraded pickaxe.</summary>
        public static int Pick(bool forStone, int toolLevel, int upgradedFromLevel) =>
            (forStone ? 2 : 0) + (toolLevel >= upgradedFromLevel ? 1 : 0);
    }
}
