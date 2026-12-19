using System.Collections;
using UnityEngine;
using UnityEngine.XR;

namespace ArchViz
{
    /// <summary>
    /// Uses the VR rig when a headset is running, otherwise switches to the keyboard + mouse player
    /// (and turns off the XR Device Simulator so it does not steal the keyboard).
    /// </summary>
    public class DesktopModeSwitcher : MonoBehaviour
    {
        public GameObject xrRig;
        public DesktopPlayer desktopPlayer;
        [Tooltip("Always use keyboard + mouse, even with a headset connected")]
        public bool forceDesktop;

        public static bool DesktopActive { get; private set; }

        IEnumerator Start()
        {
            if (desktopPlayer != null) desktopPlayer.gameObject.SetActive(false);
            yield return null;
            yield return null;

            bool vr = !forceDesktop && XRSettings.isDeviceActive;
            DesktopActive = !vr;
            if (vr) yield break;

            if (desktopPlayer != null)
            {
                if (xrRig != null)
                {
                    var p = xrRig.transform.position;
                    desktopPlayer.transform.SetPositionAndRotation(new Vector3(p.x, p.y + 0.05f, p.z),
                        Quaternion.Euler(0f, xrRig.transform.eulerAngles.y, 0f));
                    xrRig.SetActive(false);
                }
                desktopPlayer.gameObject.SetActive(true);
            }
            DisableSimulators();
            yield return new WaitForSeconds(0.5f);
            DisableSimulators();
        }

        static void DisableSimulators()
        {
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.parent == null && t.name.Contains("Simulator"))
                    t.gameObject.SetActive(false);
        }
    }
}
