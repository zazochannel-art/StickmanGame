using System.Collections.Generic;
using TimberHaven.Economy;
using TimberHaven.World;
using UnityEngine;

namespace TimberHaven.Helpers
{
    /// <summary>
    /// Keeps the number of helpers equal to the "Helper" upgrade level. New helpers walk out of the hut.
    /// </summary>
    public sealed class HelperManager : MonoBehaviour
    {
        [SerializeField] private Helper template;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private SellZone market;
        [SerializeField] private Doorway[] doorways = new Doorway[0];

        private readonly List<Helper> _helpers = new List<Helper>();
        private readonly List<DoorwayData> _doorData = new List<DoorwayData>();

        public SellZone Market => market;
        public IList<DoorwayData> Doorways => _doorData;
        public int Count => _helpers.Count;

        private void Awake()
        {
            if (template) template.gameObject.SetActive(false);
            foreach (var d in doorways) if (d) _doorData.Add(d.Data);
        }

        private void Start()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            gm.StatsChanged += Sync;
            Sync();
        }

        private void OnDestroy()
        {
            if (GameManager.Instance) GameManager.Instance.StatsChanged -= Sync;
        }

        private void Sync()
        {
            if (!template) return;
            int wanted = Mathf.RoundToInt(GameManager.Instance.Stat(UpgradeIds.Helpers));
            while (_helpers.Count < wanted)
            {
                var pos = spawnPoint ? spawnPoint.position : transform.position;
                pos += new Vector3((_helpers.Count % 2 == 0 ? 1f : -1f) * 0.4f * _helpers.Count, 0f, 0f);
                var h = Instantiate(template, pos, Quaternion.identity, transform);
                h.name = "Helper " + (_helpers.Count + 1);
                h.gameObject.SetActive(true);
                h.Init(this);
                _helpers.Add(h);
            }
        }
    }
}
