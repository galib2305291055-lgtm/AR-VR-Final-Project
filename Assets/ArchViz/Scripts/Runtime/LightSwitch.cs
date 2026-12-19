using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ArchViz
{
    /// <summary>Wall switch: touch it (VR) or press E / click (keyboard) from close by to turn the room lights on/off.</summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class LightSwitch : MonoBehaviour, IUsable
    {
        public Light[] lights;
        public Renderer[] emissiveRenderers;
        public Transform toggleVisual;
        public AudioSource clickSound;
        public bool isOn = true;
        public float maxUseDistance = 1.6f;

        XRSimpleInteractable m_Interactable;
        Color[] m_EmissionColors;

        public string Prompt => isOn ? "E / Click: Lights OFF" : "E / Click: Lights ON";

        void Awake()
        {
            m_Interactable = GetComponent<XRSimpleInteractable>();
            m_EmissionColors = new Color[emissiveRenderers != null ? emissiveRenderers.Length : 0];
            for (int i = 0; i < m_EmissionColors.Length; i++)
            {
                var r = emissiveRenderers[i];
                if (r != null && r.sharedMaterial != null && r.sharedMaterial.HasProperty("_EmissionColor"))
                    m_EmissionColors[i] = r.sharedMaterial.GetColor("_EmissionColor");
            }
        }

        void OnEnable() => m_Interactable.selectEntered.AddListener(OnSelected);
        void OnDisable() => m_Interactable.selectEntered.RemoveListener(OnSelected);
        void Start() => Apply();

        void OnSelected(SelectEnterEventArgs args) => TryUse(args.interactorObject.transform.position);

        public string TryUse(Vector3 userPosition)
        {
            if (!Reach.Near(userPosition, this, maxUseDistance)) return "Go closer to the switch";
            Toggle();
            return isOn ? "Lights ON" : "Lights OFF";
        }

        public void Toggle()
        {
            isOn = !isOn;
            Apply();
            if (clickSound != null) clickSound.Play();
        }

        void Apply()
        {
            if (lights != null)
                foreach (var l in lights)
                    if (l != null) l.enabled = isOn;

            if (emissiveRenderers != null)
            {
                for (int i = 0; i < emissiveRenderers.Length; i++)
                {
                    var r = emissiveRenderers[i];
                    if (r == null) continue;
                    var m = r.material;
                    if (m.HasProperty("_EmissionColor"))
                        m.SetColor("_EmissionColor", isOn ? m_EmissionColors[i] : Color.black);
                }
            }

            if (toggleVisual != null)
                toggleVisual.localRotation = Quaternion.Euler(isOn ? -20f : 20f, 0f, 0f);
        }
    }
}
