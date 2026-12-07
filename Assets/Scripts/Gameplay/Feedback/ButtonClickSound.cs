using UnityEngine;
using UnityEngine.UI;

namespace EchoRun.Gameplay.Feedback
{
    /// <summary>Plays the UI click sound when this button is pressed. Copies made from a template keep it.</summary>
    [RequireComponent(typeof(Button))]
    [DisallowMultipleComponent]
    public sealed class ButtonClickSound : MonoBehaviour
    {
        private void Awake() => GetComponent<Button>().onClick.AddListener(OnClick);

        private static void OnClick() => AudioService.Play(SfxId.UiClick);
    }
}
