using UnityEngine;

namespace ArchViz
{
    /// <summary>The TV. It is switched on/off only with the remote (pick up the remote and press its button).</summary>
    public class TVController : MonoBehaviour
    {
        public Renderer screen;
        public Material offMaterial;
        public Material onMaterial;
        public Light screenGlow;
        public AudioSource clickSound;
        public bool isOn;

        void Awake()
        {
            if (screen == null) screen = GetComponent<Renderer>();
        }

        void Start() => Apply();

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
