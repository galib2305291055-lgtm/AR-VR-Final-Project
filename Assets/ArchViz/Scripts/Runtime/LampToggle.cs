using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ArchViz
{
    /// <summary>Select a lamp shade to switch that lamp on/off.</summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class LampToggle : MonoBehaviour
    {
        public Light[] lights;
        public Renderer[] glowRenderers;
        public bool isOn = true;

        XRSimpleInteractable m_Interactable;
        Color[] m_Glow;

        void Awake()
        {
            m_Interactable = GetComponent<XRSimpleInteractable>();
            m_Glow = new Color[glowRenderers != null ? glowRenderers.Length : 0];
            for (int i = 0; i < m_Glow.Length; i++)
            {
                var m = glowRenderers[i] != null ? glowRenderers[i].sharedMaterial : null;
                if (m != null && m.HasProperty("_EmissionColor")) m_Glow[i] = m.GetColor("_EmissionColor");
            }
        }

        void OnEnable() => m_Interactable.selectEntered.AddListener(OnSelected);
        void OnDisable() => m_Interactable.selectEntered.RemoveListener(OnSelected);
        void Start() => Apply();

        void OnSelected(SelectEnterEventArgs args)
        {
            isOn = !isOn;
            Apply();
        }

        void Apply()
        {
            if (lights != null)
                foreach (var l in lights)
                    if (l != null) l.enabled = isOn;
            for (int i = 0; i < m_Glow.Length; i++)
            {
                var r = glowRenderers[i];
                if (r == null) continue;
                var m = r.material;
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", isOn ? m_Glow[i] : Color.black);
            }
        }
    }
}
