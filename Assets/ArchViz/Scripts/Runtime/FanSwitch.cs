using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ArchViz
{
    /// <summary>Wall switch for a ceiling fan. The fan only spins after this switch is turned on.</summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class FanSwitch : MonoBehaviour, IUsable
    {
        public CeilingFan[] fans;
        public Transform toggleVisual;
        public float maxUseDistance = 1.6f;

        XRSimpleInteractable m_Interactable;

        bool AnyOn
        {
            get
            {
                if (fans != null)
                    foreach (var f in fans)
                        if (f != null && f.isOn) return true;
                return false;
            }
        }

        public string Prompt => AnyOn ? "E / Click: Fan OFF" : "E / Click: Fan ON";

        void Awake() => m_Interactable = GetComponent<XRSimpleInteractable>();
        void OnEnable() => m_Interactable.selectEntered.AddListener(OnSelected);
        void OnDisable() => m_Interactable.selectEntered.RemoveListener(OnSelected);

        void OnSelected(SelectEnterEventArgs args) => TryUse(args.interactorObject.transform.position);

        public string TryUse(Vector3 userPosition)
        {
            if (!Reach.Near(userPosition, this, maxUseDistance)) return "Go closer to the switch";
            bool on = !AnyOn;
            foreach (var f in fans)
                if (f != null) f.isOn = on;
            if (toggleVisual != null)
                toggleVisual.localRotation = Quaternion.Euler(on ? -20f : 20f, 0f, 0f);
            return on ? "Fan ON" : "Fan OFF";
        }
    }
}
