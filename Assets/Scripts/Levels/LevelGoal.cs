using EchoRun.Player;
using UnityEngine;

namespace EchoRun.Levels
{
    /// <summary>
    /// Finish trigger. Completes the level when the real player (not the Echo) enters it and swaps
    /// the beacon material as visual confirmation.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    [DisallowMultipleComponent]
    public sealed class LevelGoal : MonoBehaviour
    {
        [SerializeField] private LevelController level;
        [Tooltip("Optional renderer that switches to Reached Material when the goal is reached.")]
        [SerializeField] private Renderer beacon;
        [SerializeField] private Material reachedMaterial;

        private void Awake()
        {
            Collider c = GetComponent<Collider>();
            if (!c.isTrigger) c.isTrigger = true;
            if (level == null)
            {
                level = FindFirstObjectByType<LevelController>();
                if (level == null) Debug.LogError($"{nameof(LevelGoal)} '{name}': no {nameof(LevelController)} in the scene.", this);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (level == null || level.IsCompleted) return;
            if (other.GetComponentInParent<PlayerMotor>() == null) return;

            if (beacon != null && reachedMaterial != null) beacon.sharedMaterial = reachedMaterial;
            level.CompleteLevel();
        }
    }
}
