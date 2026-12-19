using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ArchViz
{
    /// <summary>
    /// TV remote. Pick it up, then press its button:
    /// VR - pull the trigger while holding it; keyboard mode - right mouse button or R while holding it.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class TVRemote : MonoBehaviour
    {
        public TVController tv;
        public Transform powerButton;

        XRGrabInteractable m_Grab;
        float m_PressTime;

        void Awake() => m_Grab = GetComponent<XRGrabInteractable>();
        void OnEnable() => m_Grab.activated.AddListener(OnActivated);
        void OnDisable() => m_Grab.activated.RemoveListener(OnActivated);

        void OnActivated(ActivateEventArgs args) => Press();

        /// <summary>Press the power button (only call while the remote is held).</summary>
        public void Press()
        {
            if (tv != null) tv.Toggle();
            m_PressTime = 0.15f;
        }

        void Update()
        {
            if (powerButton == null) return;
            m_PressTime -= Time.deltaTime;
            var s = powerButton.localScale;
            powerButton.localScale = new Vector3(s.x, m_PressTime > 0f ? Mathf.Abs(s.x) * 0.4f : Mathf.Abs(s.x), s.z);
        }
    }
}
