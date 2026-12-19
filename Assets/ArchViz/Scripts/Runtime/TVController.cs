using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ArchViz
{
    /// <summary>Point at the TV screen and select it (or use the remote) to switch the TV on/off.</summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class TVController : MonoBehaviour
    {
        public Renderer screen;
        public Material offMaterial;
        public Material onMaterial;
        public Light screenGlow;
        public AudioSource clickSound;
        public bool isOn;

        XRSimpleInteractable m_Interactable;

        void Awake()
        {
            m_Interactable = GetComponent<XRSimpleInteractable>();
            if (screen == null) screen = GetComponent<Renderer>();
        }

        void OnEnable() => m_Interactable.selectEntered.AddListener(OnSelected);
        void OnDisable() => m_Interactable.selectEntered.RemoveListener(OnSelected);
        void Start() => Apply();

        void OnSelected(SelectEnterEventArgs args) => Toggle();

        public void Toggle()
        {
            isOn = !isOn;
            Apply();
            if (clickSound != null) clickSound.Play();
        }

        void Apply()
        {
            if (screen != null)
                screen.sharedMaterial = isOn ? onMaterial : offMaterial;
            if (screenGlow != null)
                screenGlow.enabled = isOn;
        }
    }
}
