using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ArchViz
{
    /// <summary>
    /// Door that only opens when the player is standing next to it and touches it,
    /// and only after its lock has been unlocked.
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class DoorHinge : MonoBehaviour, IUsable
    {
        public Transform hinge;
        public float openAngle = 95f;
        public float speed = 3f;
        public bool isOpen;
        public DoorLock doorLock;
        public float maxUseDistance = 1.5f;
        public AudioSource sound;

        XRSimpleInteractable m_Interactable;
        Quaternion m_ClosedRotation;
        float m_Angle;

        public string Prompt =>
            doorLock != null && doorLock.isLocked && !isOpen ? "Door is locked - unlock the lock first"
            : isOpen ? "E / Click: Close door" : "E / Click: Open door";

        void Awake()
        {
            m_Interactable = GetComponent<XRSimpleInteractable>();
            if (hinge == null) hinge = transform;
            m_ClosedRotation = hinge.localRotation;
            m_Angle = isOpen ? openAngle : 0f;
        }

        void OnEnable() => m_Interactable.selectEntered.AddListener(OnSelected);
        void OnDisable() => m_Interactable.selectEntered.RemoveListener(OnSelected);

        void OnSelected(SelectEnterEventArgs args) => TryUse(args.interactorObject.transform.position);

        public string TryUse(Vector3 userPosition)
        {
            if (!Reach.Near(userPosition, this, maxUseDistance)) return "Go closer to the door";
            if (doorLock != null && doorLock.isLocked && !isOpen) return "The door is locked";
            isOpen = !isOpen;
            if (sound != null) sound.Play();
            return isOpen ? "Door opened" : "Door closed";
        }

        void Update()
        {
            float target = isOpen ? openAngle : 0f;
            m_Angle = Mathf.Lerp(m_Angle, target, Time.deltaTime * speed);
            hinge.localRotation = m_ClosedRotation * Quaternion.Euler(0f, m_Angle, 0f);
        }
    }
}
