using UnityEngine;

namespace ArchViz
{
    /// <summary>Returns a grabbable prop to where it started if it falls out of the house.</summary>
    public class PropRespawner : MonoBehaviour
    {
        public float minHeight = -2f;

        Vector3 m_StartPosition;
        Quaternion m_StartRotation;
        Rigidbody m_Body;

        void Start()
        {
            m_StartPosition = transform.position;
            m_StartRotation = transform.rotation;
            m_Body = GetComponent<Rigidbody>();
        }

        void Update()
        {
            if (transform.position.y < minHeight) Respawn();
        }

        public void Respawn()
        {
            if (m_Body != null)
            {
                m_Body.linearVelocity = Vector3.zero;
                m_Body.angularVelocity = Vector3.zero;
            }
            transform.SetPositionAndRotation(m_StartPosition, m_StartRotation);
        }
    }
}
