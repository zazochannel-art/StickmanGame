using UnityEngine;
using UnityEngine.UI;

namespace TimberHaven.UI
{
    /// <summary>Wipes the save. Only shown in the Editor and development builds.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class DevResetButton : MonoBehaviour
    {
        private void Awake()
        {
            if (!Debug.isDebugBuild)
            {
                gameObject.SetActive(false);
                return;
            }
            GetComponent<Button>().onClick.AddListener(() =>
            {
                if (GameManager.Instance) GameManager.Instance.ResetProgress();
            });
        }
    }
}
