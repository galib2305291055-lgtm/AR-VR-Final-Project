using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ArchViz
{
    /// <summary>
    /// Furniture you can grab (near or with the ray) and move to a new place.
    /// When released it stands upright again and drops onto the floor.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class MovableFurniture : MonoBehaviour
    {
        public float maxDrop = 3f;

        XRGrabInteractable m_Grab;
        Collider[] m_Own;

        void Awake()
        {
            m_Grab = GetComponent<XRGrabInteractable>();
            m_Own = GetComponentsInChildren<Collider>();
        }

        void OnEnable() => m_Grab.selectExited.AddListener(OnReleased);
        void OnDisable() => m_Grab.selectExited.RemoveListener(OnReleased);

        void OnReleased(SelectExitEventArgs args) => SettleOnFloor();

        public void SettleOnFloor()
        {
            // keep only the turn around the vertical axis
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

            var bounds = new Bounds(transform.position, Vector3.zero);
            bool first = true;
            foreach (var c in m_Own)
            {
                if (first) { bounds = c.bounds; first = false; }
                else bounds.Encapsulate(c.bounds);
            }

            var origin = new Vector3(bounds.center.x, bounds.max.y + 0.05f, bounds.center.z);
            var hits = Physics.RaycastAll(origin, Vector3.down, maxDrop + bounds.size.y, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            float floorY = 0f;
            bool found = false;
            foreach (var h in hits)
            {
                if (System.Array.IndexOf(m_Own, h.collider) >= 0) continue;
                if (h.point.y > bounds.min.y + 0.25f) continue; // ignore things above our base (tables we are under)
                if (h.distance < best) { best = h.distance; floorY = h.point.y; found = true; }
            }
            if (found)
                transform.position += Vector3.up * (floorY - bounds.min.y);
        }
    }
}
