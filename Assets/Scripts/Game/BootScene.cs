using System.Collections;
using UnityEngine;

namespace GeceHatti
{
    /// <summary>Entry scene: verifies the setup, then opens the garage.</summary>
    public sealed class BootScene : MonoBehaviour
    {
        private IEnumerator Start()
        {
            // The pipeline is created with the first rendered frame, so the check has to wait for it.
            GameRoot.Ensure(); yield return null; yield return null; var items = SelfCheck.Run(); bool ok = true; foreach (var i in items) ok &= i.ok; string text = SelfCheck.Report(items);
            if (ok) Debug.Log(text); else Debug.LogWarning(text);
            GameRoot.Instance.Ui.Boot(items); yield return new WaitForSecondsRealtime(ok ? 1.2f : 3f);
            GameRoot.Instance.Load(GameRoot.Garage);
        }
    }
}
