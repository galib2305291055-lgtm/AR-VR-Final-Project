using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ArchViz
{
    /// <summary>Wall switch for a ceiling fan.</summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class FanSwitch : MonoBehaviour
    {
        public CeilingFan[] fans;
        public Transform toggleVisual;

        XRSimpleInteractable m_Interactable;

        void Awake() => m_Interactable = GetComponent<XRSimpleInteractable>();
        void OnEnable() => m_Interactable.selectEntered.AddListener(OnSelected);
        void OnDisable() => m_Interactable.selectEntered.RemoveListener(OnSelected);

        void OnSelected(SelectEnterEventArgs args)
        {
            bool on = false;
            foreach (var f in fans)
            {
                if (f == null) continue;
                f.Toggle();
                on = f.isOn;
            }
            if (toggleVisual != null)
                toggleVisual.localRotation = Quaternion.Euler(on ? -20f : 20f, 0f, 0f);
        }
    }
}
