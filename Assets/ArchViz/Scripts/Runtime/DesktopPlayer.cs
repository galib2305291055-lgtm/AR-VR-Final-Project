using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ArchViz
{
    /// <summary>
    /// Keyboard + mouse first-person player (used automatically when no VR headset is connected).
    ///   W A S D / arrows  walk          Shift        run
    ///   Mouse             look          E / Left click   use (switch, lock, door, lamp)
    ///   Hold left mouse   pick up / carry an object or furniture, release to put it down
    ///   R / Right mouse   press the TV remote button (while holding the remote)
    ///   Mouse wheel       hold distance        Z / X   rotate what you hold
    ///   Esc               free the mouse cursor (click to capture it again)
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class DesktopPlayer : MonoBehaviour
    {
        public Camera playerCamera;
        public float walkSpeed = 2.0f;
        public float runSpeed = 3.8f;
        public float mouseSensitivity = 0.12f;
        public float reach = 2.2f;
        public float gravity = -9.81f;

        CharacterController m_Controller;
        float m_Pitch;
        float m_VerticalSpeed;

        // what the player is looking at
        RaycastHit m_Hit;
        bool m_HasHit;
        IUsable m_Usable;
        XRGrabInteractable m_Grabbable;

        // what the player is carrying
        Transform m_Held;
        Rigidbody m_HeldBody;
        MovableFurniture m_HeldFurniture;
        Collider[] m_HeldColliders;
        bool m_HeldWasKinematic;
        float m_HoldDistance = 1.3f;
        float m_HeldYaw;
        float m_FurnitureY;
        Vector3 m_LastHeldPos;
        Vector3 m_HeldVelocity;
        float m_LeftDownTime;
        bool m_LeftDownOnUsable;

        string m_Message = "";
        float m_MessageTime;

        public Transform Held => m_Held;

        void Awake()
        {
            m_Controller = GetComponent<CharacterController>();
            if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
        }

        void OnEnable()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            Say("W A S D to walk, mouse to look, E / click to use, hold left mouse to carry things");
        }

        void OnDisable()
        {
            Drop();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null || mouse == null) return;

            if (kb.escapeKey.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            bool captured = Cursor.lockState == CursorLockMode.Locked;
            if (!captured)
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
                Move(kb);
                return;
            }

            Look(mouse.delta.ReadValue());
            Move(kb);
            FindTarget();

            // use (E or a quick left click on something usable)
            if (kb.eKey.wasPressedThisFrame && m_Usable != null && m_Held == null)
                Say(m_Usable.TryUse(playerCamera.transform.position));

            if (mouse.leftButton.wasPressedThisFrame)
            {
                m_LeftDownTime = Time.time;
                m_LeftDownOnUsable = m_Usable != null && m_Grabbable == null;
                if (m_LeftDownOnUsable && m_Held == null)
                    Say(m_Usable.TryUse(playerCamera.transform.position));
                else if (m_Grabbable != null && m_Held == null)
                    PickUp(m_Grabbable.transform);
            }
            if (mouse.leftButton.wasReleasedThisFrame && m_Held != null)
                Drop();

            // TV remote button
            if (m_Held != null && (kb.rKey.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
            {
                var remote = m_Held.GetComponent<TVRemote>();
                if (remote != null)
                {
                    remote.Press();
                    Say(remote.tv != null && remote.tv.isOn ? "TV ON" : "TV OFF");
                }
            }
            else if (m_Held == null && (kb.rKey.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame) &&
                     m_HasHit && m_Hit.collider.GetComponentInParent<TVController>() != null)
            {
                Say("Pick up the remote on the coffee table to switch the TV on");
            }

            if (m_Held != null)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f) m_HoldDistance = Mathf.Clamp(m_HoldDistance + Mathf.Sign(scroll) * 0.1f, 0.6f, 2.5f);
                if (kb.zKey.isPressed) m_HeldYaw -= 90f * Time.deltaTime;
                if (kb.xKey.isPressed) m_HeldYaw += 90f * Time.deltaTime;
            }
        }

        void LateUpdate() => CarryHeld();

        // ------------------------------------------------------------------ movement

        void Look(Vector2 delta)
        {
            delta *= mouseSensitivity;
            transform.Rotate(0f, delta.x, 0f);
            m_Pitch = Mathf.Clamp(m_Pitch - delta.y, -85f, 85f);
            playerCamera.transform.localRotation = Quaternion.Euler(m_Pitch, 0f, 0f);
        }

        void Move(Keyboard kb)
        {
            Vector2 input = Vector2.zero;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) input.y += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) input.y -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input.x -= 1f;
            input = Vector2.ClampMagnitude(input, 1f);
            float speed = kb.leftShiftKey.isPressed ? runSpeed : walkSpeed;
            Vector3 move = (transform.right * input.x + transform.forward * input.y) * speed;

            if (m_Controller.isGrounded && m_VerticalSpeed < 0f) m_VerticalSpeed = -1f;
            m_VerticalSpeed += gravity * Time.deltaTime;
            move.y = m_VerticalSpeed;
            m_Controller.Move(move * Time.deltaTime);
        }

        /// <summary>Walk by a world-space offset (used by the automated test).</summary>
        public void MoveBy(Vector3 delta) => m_Controller.Move(delta);

        // ------------------------------------------------------------------ looking at things

        void FindTarget()
        {
            m_Usable = null;
            m_Grabbable = null;
            m_HasHit = false;
            var ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            var hits = Physics.RaycastAll(ray, reach, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var h in hits)
            {
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (m_Held != null && h.collider.transform.IsChildOf(m_Held)) continue;
                m_Hit = h;
                m_HasHit = true;
                // nearest usable component (a lock sits on its own collider, so it wins over the door)
                foreach (var mb in h.collider.GetComponentsInParent<MonoBehaviour>())
                    if (mb is IUsable u) { m_Usable = u; break; }
                m_Grabbable = h.collider.GetComponentInParent<XRGrabInteractable>();
                break;
            }
        }

        // ------------------------------------------------------------------ carrying

        public void PickUp(Transform target)
        {
            if (target == null) return;
            m_Held = target;
            m_HeldBody = target.GetComponent<Rigidbody>();
            m_HeldFurniture = target.GetComponent<MovableFurniture>();
            m_HeldColliders = target.GetComponentsInChildren<Collider>();
            foreach (var c in m_HeldColliders) Physics.IgnoreCollision(m_Controller, c, true);
            if (m_HeldBody != null)
            {
                m_HeldWasKinematic = m_HeldBody.isKinematic;
                m_HeldBody.isKinematic = true;
            }
            m_HoldDistance = Mathf.Clamp(Vector3.Distance(playerCamera.transform.position, target.position), 0.8f, 2.0f);
            m_HeldYaw = target.eulerAngles.y - transform.eulerAngles.y;
            m_FurnitureY = target.position.y + 0.02f;
            m_LastHeldPos = target.position;
            Say(m_HeldFurniture != null ? "Carrying " + Pretty(target.name) + " - release the mouse to put it down"
                : target.GetComponent<TVRemote>() != null ? "Holding the TV remote - press R or right mouse to switch the TV"
                : "Holding " + Pretty(target.name));
        }

        void CarryHeld()
        {
            if (m_Held == null) return;
            var cam = playerCamera.transform;
            Vector3 target = cam.position + cam.forward * m_HoldDistance;
            Quaternion rot = Quaternion.Euler(0f, transform.eulerAngles.y + m_HeldYaw, 0f);
            if (m_HeldFurniture != null)
            {
                target.y = m_FurnitureY; // furniture slides along the floor
                Vector3 flat = cam.forward;
                flat.y = 0f;
                target = new Vector3(cam.position.x, m_FurnitureY, cam.position.z) + flat.normalized * Mathf.Max(m_HoldDistance, 1.1f);
            }
            m_Held.position = Vector3.Lerp(m_Held.position, target, 1f - Mathf.Exp(-15f * Time.deltaTime));
            m_Held.rotation = Quaternion.Slerp(m_Held.rotation, m_HeldFurniture != null ? rot : rot * Quaternion.identity, 1f - Mathf.Exp(-10f * Time.deltaTime));
            m_HeldVelocity = (m_Held.position - m_LastHeldPos) / Mathf.Max(Time.deltaTime, 0.0001f);
            m_LastHeldPos = m_Held.position;
        }

        public void Drop()
        {
            if (m_Held == null) return;
            if (m_HeldFurniture != null)
            {
                m_HeldFurniture.SettleOnFloor();
                Say(Pretty(m_Held.name) + " placed");
            }
            if (m_HeldBody != null)
            {
                m_HeldBody.isKinematic = m_HeldWasKinematic;
                if (!m_HeldBody.isKinematic)
                    m_HeldBody.linearVelocity = Vector3.ClampMagnitude(m_HeldVelocity, 6f);
            }
            if (m_HeldColliders != null)
                foreach (var c in m_HeldColliders)
                    if (c != null) Physics.IgnoreCollision(m_Controller, c, false);
            m_Held = null;
            m_HeldBody = null;
            m_HeldFurniture = null;
        }

        // ------------------------------------------------------------------ on-screen help

        void Say(string msg)
        {
            if (string.IsNullOrEmpty(msg)) return;
            m_Message = msg;
            m_MessageTime = Time.time + 3f;
        }

        static string Pretty(string n)
        {
            var s = System.Text.RegularExpressions.Regex.Replace(n, @"\d+$", "").Replace("_", " ");
            return System.Text.RegularExpressions.Regex.Replace(s, "([a-z])([A-Z])", "$1 $2");
        }

        void OnGUI()
        {
            float w = Screen.width, h = Screen.height;
            var center = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(h / 40f) };
            center.normal.textColor = Color.white;
            var shadow = new GUIStyle(center);
            shadow.normal.textColor = new Color(0f, 0f, 0f, 0.8f);

            // crosshair
            GUI.Label(new Rect(w / 2 - 20 + 1, h / 2 - 20 + 1, 40, 40), "+", shadow);
            GUI.Label(new Rect(w / 2 - 20, h / 2 - 20, 40, 40), "+", center);

            string prompt = "";
            if (m_Held != null)
                prompt = m_Held.GetComponent<TVRemote>() != null ? "R / Right click: TV power   |   Release left mouse: put down"
                    : "Release left mouse: put down   |   Z / X: rotate   |   Wheel: distance";
            else if (m_Grabbable != null)
                prompt = "Hold left mouse: pick up " + Pretty(m_Grabbable.name);
            else if (m_Usable != null)
                prompt = m_Usable.Prompt;
            if (prompt.Length > 0)
            {
                GUI.Label(new Rect(1, h * 0.62f + 1, w, 40), prompt, shadow);
                GUI.Label(new Rect(0, h * 0.62f, w, 40), prompt, center);
            }
            if (Time.time < m_MessageTime)
            {
                GUI.Label(new Rect(1, h * 0.12f + 1, w, 40), m_Message, shadow);
                GUI.Label(new Rect(0, h * 0.12f, w, 40), m_Message, center);
            }

            var help = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = Mathf.RoundToInt(h / 60f) };
            GUI.Box(new Rect(10, 10, h / 2.4f, h / 5.2f),
                "WASD / arrows: walk   Shift: run\nMouse: look around\nE / click: use switch, lock, door, lamp\n" +
                "Hold left mouse: pick up & carry\nR / right click: remote button\nZ / X: rotate   Wheel: distance\nEsc: free mouse", help);
        }
    }
}
