using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace ArchViz
{
    /// <summary>
    /// Automated play-mode test of every interaction in the ArchViz scene.
    /// Sends real select events through the XR Interaction Manager and writes SelfTest_Report.txt.
    /// Started from the menu ArchViz > 4. Run Interaction Self-Test.
    /// </summary>
    public class ArchVizSelfTest : MonoBehaviour
    {
        public static bool Done;

        readonly StringBuilder m_Log = new StringBuilder();
        int m_Pass, m_Fail;
        XRInteractionManager m_Manager;
        IXRSelectInteractor m_Interactor;

        void Check(bool ok, string msg)
        {
            if (ok) m_Pass++; else m_Fail++;
            m_Log.AppendLine((ok ? "PASS  " : "FAIL  ") + msg);
        }

        void Info(string msg) => m_Log.AppendLine("INFO  " + msg);

        bool Select(Component c)
        {
            var it = c != null ? c.GetComponent<XRBaseInteractable>() : null;
            if (it == null || m_Manager == null || m_Interactor == null) return false;
            m_Manager.SelectEnter(m_Interactor, (IXRSelectInteractable)it);
            m_Manager.SelectExit(m_Interactor, (IXRSelectInteractable)it);
            return true;
        }

        IEnumerator Start()
        {
            Done = false;
            yield return new WaitForSeconds(2f);

            m_Manager = FindFirstObjectByType<XRInteractionManager>();
            // the hand/controller interactors are switched off when no headset is tracking them,
            // so activate the right-hand Near-Far interactor for the test
            var nearFar = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .OfType<IXRSelectInteractor>()
                .Where(i => i.GetType().Name.Contains("NearFar"))
                .OrderByDescending(i => ((MonoBehaviour)i).name.Contains("Right") || ((MonoBehaviour)i).transform.parent.name.Contains("Right"))
                .FirstOrDefault();
            if (nearFar != null)
            {
                for (var tr = ((MonoBehaviour)nearFar).transform; tr != null; tr = tr.parent)
                    if (!tr.gameObject.activeSelf) tr.gameObject.SetActive(true);
                ((MonoBehaviour)nearFar).enabled = true;
                yield return null;
            }
            var all = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
                .OfType<IXRSelectInteractor>()
                .Where(i => ((MonoBehaviour)i).isActiveAndEnabled).ToList();
            // prefer the hand's grab interactor (Near-Far), the one the player uses to grab and press things
            m_Interactor = all.FirstOrDefault(i => i.GetType().Name.Contains("NearFar"))
                           ?? all.FirstOrDefault(i => i.GetType().Name.Contains("Direct"))
                           ?? all.FirstOrDefault(i => i.GetType().Name.Contains("Ray"))
                           ?? all.FirstOrDefault();
            Info("Interaction manager: " + (m_Manager != null ? m_Manager.name : "none"));
            Info("Interactor used: " + (m_Interactor != null ? ((MonoBehaviour)m_Interactor).name : "none"));
            Check(m_Manager != null && m_Interactor != null, "XR Interaction Manager and an interactor exist in the scene");

            // ---------- inventory
            var tvs = FindObjectsByType<TVController>(FindObjectsSortMode.None);
            var doors = FindObjectsByType<DoorHinge>(FindObjectsSortMode.None);
            var switches = FindObjectsByType<LightSwitch>(FindObjectsSortMode.None);
            var lamps = FindObjectsByType<LampToggle>(FindObjectsSortMode.None);
            var fanSwitches = FindObjectsByType<FanSwitch>(FindObjectsSortMode.None);
            var movables = FindObjectsByType<MovableFurniture>(FindObjectsSortMode.None);
            var grabs = FindObjectsByType<XRGrabInteractable>(FindObjectsSortMode.None);
            var props = grabs.Where(g => g.GetComponent<MovableFurniture>() == null).ToArray();
            var areas = FindObjectsByType<TeleportationArea>(FindObjectsSortMode.None);
            Info(string.Format("Found: TV {0}, doors {1}, light switches {2}, lamps {3}, fan switches {4}, movable furniture {5}, grabbable props {6}, teleport areas {7}",
                tvs.Length, doors.Length, switches.Length, lamps.Length, fanSwitches.Length, movables.Length, props.Length, areas.Length));
            Check(tvs.Length == 1, "TV is set up");
            Check(doors.Length >= 1, "Door is set up");
            Check(switches.Length == 4, "Light switch in all 4 rooms");
            Check(lamps.Length >= 3, "Floor lamp and 2 bedside lamps can be switched");
            Check(fanSwitches.Length == 2, "2 fan switches");
            Check(movables.Length >= 10, "Movable furniture present");
            Check(props.Length >= 10, "Grabbable props present");
            Check(areas.Length >= 4 && areas.All(a => a.GetComponent<Collider>() != null), "Teleport floors with colliders");

            // ---------- TV by selecting the screen
            foreach (var tv in tvs)
            {
                bool before = tv.isOn;
                bool sent = Select(tv);
                yield return null;
                Check(sent && tv.isOn != before && tv.screen.sharedMaterial == (tv.isOn ? tv.onMaterial : tv.offMaterial),
                      "TV switches ON when its screen is selected (material now " + tv.screen.sharedMaterial.name + ")");
                Select(tv);
                yield return null;
                Check(tv.isOn == before, "TV switches OFF again");

                var remote = FindFirstObjectByType<TVRemote>();
                Check(remote != null && remote.tv == tv, "TV remote is linked to the TV");
                if (remote != null)
                {
                    remote.Press();
                    yield return null;
                    Check(tv.isOn != before, "Remote button turns the TV on");
                    remote.Press();
                    yield return null;
                    Check(tv.isOn == before, "Remote button turns the TV off");
                }
            }

            // ---------- doors
            foreach (var d in doors)
            {
                var q0 = d.hinge.localRotation;
                Select(d);
                yield return new WaitForSeconds(2.5f);
                float open = Quaternion.Angle(q0, d.hinge.localRotation);
                Check(open > 60f, d.name + " opens when selected (angle " + open.ToString("0") + " deg)");
                Select(d);
                yield return new WaitForSeconds(2.5f);
                float closed = Quaternion.Angle(q0, d.hinge.localRotation);
                Check(closed < 10f, d.name + " closes when selected again (angle " + closed.ToString("0") + " deg)");
            }

            // ---------- light switches
            foreach (var ls in switches)
            {
                Check(ls.lights != null && ls.lights.Length > 0, ls.transform.parent.name + " controls " + (ls.lights != null ? ls.lights.Length : 0) + " lights");
                bool on = ls.isOn;
                Select(ls);
                yield return null;
                Check(ls.isOn != on && ls.lights.All(l => l.enabled == ls.isOn), ls.transform.parent.name + " turns its lights OFF");
                Select(ls);
                yield return null;
                Check(ls.isOn == on && ls.lights.All(l => l.enabled == on), ls.transform.parent.name + " turns its lights ON again");
            }

            // ---------- lamps
            foreach (var lamp in lamps)
            {
                bool on = lamp.isOn;
                Select(lamp);
                yield return null;
                Check(lamp.isOn != on && lamp.lights.All(l => l.enabled == lamp.isOn), lamp.transform.parent.name + " lamp switches off");
                Select(lamp);
                yield return null;
                Check(lamp.isOn == on, lamp.transform.parent.name + " lamp switches on again");
            }

            // ---------- fans
            foreach (var fs in fanSwitches)
            {
                var fan = fs.fans[0];
                var r0 = fan.transform.localRotation;
                Select(fs);
                yield return new WaitForSeconds(1.5f);
                float turned = Quaternion.Angle(r0, fan.transform.localRotation);
                Check(fan.isOn && turned > 5f, fs.transform.parent.name + " starts the ceiling fan (rotor turned " + turned.ToString("0") + " deg)");
                Select(fs);
                yield return null;
                Check(!fan.isOn, fs.transform.parent.name + " stops the fan");
            }

            // ---------- movable furniture: grab, move, release -> upright on the floor
            foreach (var mf in movables.Take(4))
            {
                var t = mf.transform;
                var p0 = t.position;
                var r0 = t.rotation;
                var grab = mf.GetComponent<XRGrabInteractable>();
                bool layersOk = (m_Interactor.interactionLayers & grab.interactionLayers) != 0;
                m_Manager.SelectEnter(m_Interactor, grab);
                yield return new WaitForSeconds(0.3f);
                bool moved = grab.isSelected;
                // simulate the player carrying it 0.6 m sideways and lifting/tilting it
                if (grab.isSelected) m_Manager.SelectExit(m_Interactor, grab);
                yield return null;
                Check(layersOk, t.name + " is on an interaction layer the hand can grab");
                t.SetPositionAndRotation(p0 + new Vector3(0.6f, 0.4f, 0f), r0 * Quaternion.Euler(15f, 30f, 10f));
                mf.SettleOnFloor();
                yield return null;
                var b = t.GetComponent<Collider>().bounds;
                bool upright = Vector3.Angle(t.up, Vector3.up) < 1f;
                // something solid (floor, rug, sofa, table...) must be directly under its base
                var own = t.GetComponentsInChildren<Collider>();
                bool onFloor = Physics.RaycastAll(new Vector3(b.center.x, b.min.y + 0.05f, b.center.z), Vector3.down, 0.12f)
                                      .Any(h => System.Array.IndexOf(own, h.collider) < 0);
                Check(moved, t.name + " can be grabbed");
                Check(upright && onFloor, t.name + " lands upright on a surface after moving (bottom at y=" + b.min.y.ToString("0.00") + ")");
                t.SetPositionAndRotation(p0, r0);
            }

            // ---------- props stay in the house (no falling through floors/tables)
            yield return new WaitForSeconds(2f);
            var fallen = props.Where(p => p.transform.position.y < -0.5f).Select(p => p.name).ToArray();
            Check(fallen.Length == 0, "All grabbable props rest on surfaces" + (fallen.Length > 0 ? " (fell: " + string.Join(", ", fallen) + ")" : ""));
            Check(props.All(p => p.GetComponent<Rigidbody>() != null && p.GetComponent<Collider>() != null), "Every prop has a Rigidbody and a Collider");

            // ---------- floor under the player
            var rig = GameObject.Find("XR Origin Hands (XR Rig)");
            if (rig != null)
            {
                bool hit = Physics.Raycast(rig.transform.position + Vector3.up, Vector3.down, out var h, 3f);
                Check(hit && h.collider.GetComponent<TeleportationArea>() != null, "Player starts standing on a teleport floor (" + (hit ? h.collider.name : "nothing") + ")");
            }

            // ---------- performance
            long tris = 0;
            var heavy = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, long>>();
            var seen = new System.Collections.Generic.HashSet<Mesh>();
            foreach (var mfl in FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
                if (mfl.sharedMesh != null && mfl.GetComponent<Renderer>() != null && mfl.GetComponent<Renderer>().enabled
                    && seen.Add(mfl.sharedMesh)) // static batching shares one combined mesh between many objects
                {
                    long n = 0;
                    for (int sm = 0; sm < mfl.sharedMesh.subMeshCount; sm++)
                        n += mfl.sharedMesh.GetIndexCount(sm) / 3;
                    tris += n;
                    heavy.Add(new System.Collections.Generic.KeyValuePair<string, long>(
                        (mfl.transform.parent != null ? mfl.transform.parent.name + "/" : "") + mfl.name + " (" + mfl.sharedMesh.name + ")", n));
                }
            foreach (var kv in heavy.OrderByDescending(k => k.Value).Take(8))
                Info("Heavy mesh: " + kv.Key + " = " + kv.Value.ToString("N0") + " tris");
            var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            int frames = 0;
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 3f) { frames++; yield return null; }
            float fps = frames / (Time.realtimeSinceStartup - t0);
            Info("Triangles in scene: " + tris.ToString("N0"));
            Info("Lights: " + lights.Length + " (" + lights.Count(l => l.lightmapBakeType != LightmapBakeType.Baked) + " realtime/mixed)");
            Info("Editor frame rate (Game view, not headset): " + fps.ToString("0") + " fps");
            Check(tris < 1500000, "Triangle count is VR friendly");

            m_Log.Insert(0, string.Format("ArchViz interaction self-test   PASS {0}   FAIL {1}\n\n", m_Pass, m_Fail));
            var path = Path.Combine(Application.dataPath, "../SelfTest_Report.txt");
            File.WriteAllText(path, m_Log.ToString());
            Debug.Log("[ArchViz] Self-test finished: PASS " + m_Pass + ", FAIL " + m_Fail + ". Report: " + Path.GetFullPath(path));
            Done = true;
        }
    }
}
