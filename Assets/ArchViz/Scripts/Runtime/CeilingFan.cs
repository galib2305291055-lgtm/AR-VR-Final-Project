using UnityEngine;

namespace ArchViz
{
    /// <summary>Spins the fan rotor. Call Toggle() from a switch to turn it on/off.</summary>
    public class CeilingFan : MonoBehaviour
    {
        public float rpm = 90f;
        public bool isOn = true;

        float m_Speed;

        void Update()
        {
            float target = isOn ? rpm * 6f : 0f; // degrees per second
            m_Speed = Mathf.MoveTowards(m_Speed, target, 180f * Time.deltaTime);
            transform.Rotate(0f, m_Speed * Time.deltaTime, 0f, Space.Self);
        }

        public void Toggle() => isOn = !isOn;
    }
}
