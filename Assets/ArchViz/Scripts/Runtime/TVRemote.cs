using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ArchViz
{
    /// <summary>Pick up the remote and pull the trigger (Activate) to switch the TV on/off.</summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class TVRemote : MonoBehaviour
    {
        public TVController tv;

        XRGrabInteractable m_Grab;

        void Awake() => m_Grab = GetComponent<XRGrabInteractable>();
        void OnEnable() => m_Grab.activated.AddListener(OnActivated);
        void OnDisable() => m_Grab.activated.RemoveListener(OnActivated);

        void OnActivated(ActivateEventArgs args) => Press();

        /// <summary>Same as pulling the trigger while holding the remote.</summary>
        public void Press()
        {
            if (tv != null) tv.Toggle();
        }
    }
}
