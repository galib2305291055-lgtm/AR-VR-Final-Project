using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ArchViz
{
    /// <summary>Thumb-turn lock on a door. Red = locked, green = unlocked. Must be touched from close by.</summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class DoorLock : MonoBehaviour, IUsable
    {
        public bool isLocked = true;
        public Transform thumbTurn;
        public Renderer indicator;
        public float maxUseDistance = 1.5f;

        XRSimpleInteractable m_Interactable;

        public string Prompt => isLocked ? "E / Click: Unlock door" : "E / Click: Lock door";

        void Awake() => m_Interactable = GetComponent<XRSimpleInteractable>();
        void OnEnable() => m_Interactable.selectEntered.AddListener(OnSelected);
        void OnDisable() => m_Interactable.selectEntered.RemoveListener(OnSelected);
        void Start() => Apply();

        void OnSelected(SelectEnterEventArgs args) => TryUse(args.interactorObject.transform.position);

        public string TryUse(Vector3 userPosition)
        {
            if (!Reach.Near(userPosition, this, maxUseDistance)) return "Go closer to the lock";
            isLocked = !isLocked;
            Apply();
            return isLocked ? "Door locked" : "Door unlocked";
        }

        void Apply()
        {
            if (thumbTurn != null)
                thumbTurn.localRotation = Quaternion.Euler(0f, 0f, isLocked ? 0f : 90f);
            if (indicator != null)
            {
                var c = isLocked ? new Color(0.9f, 0.1f, 0.1f) : new Color(0.1f, 0.85f, 0.2f);
                var m = indicator.material;
                m.SetColor("_BaseColor", c);
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * 1.5f);
            }
        }
    }
}
