using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ArchViz
{
    /// <summary>
    /// Put on the door leaf (child of a hinge transform). Select the door to open / close it.
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class DoorHinge : MonoBehaviour
    {
        public Transform hinge;
        public float openAngle = 95f;
        public float speed = 3f;
        public bool isOpen;

        XRSimpleInteractable m_Interactable;
        Quaternion m_ClosedRotation;
        float m_Angle;

        void Awake()
        {
            m_Interactable = GetComponent<XRSimpleInteractable>();
            if (hinge == null) hinge = transform.parent;
            m_ClosedRotation = hinge.localRotation;
            m_Angle = isOpen ? openAngle : 0f;
        }

        void OnEnable() => m_Interactable.selectEntered.AddListener(OnSelected);
        void OnDisable() => m_Interactable.selectEntered.RemoveListener(OnSelected);

        void OnSelected(SelectEnterEventArgs args) => Toggle();

        public void Toggle() => isOpen = !isOpen;

        void Update()
        {
            float target = isOpen ? openAngle : 0f;
            m_Angle = Mathf.Lerp(m_Angle, target, Time.deltaTime * speed);
            hinge.localRotation = m_ClosedRotation * Quaternion.Euler(0f, m_Angle, 0f);
        }
    }
}
