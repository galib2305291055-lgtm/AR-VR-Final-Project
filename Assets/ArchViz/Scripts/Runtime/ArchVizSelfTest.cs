using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace ArchViz
{
    /// <summary>
    /// Automated play-mode test of the ArchViz interactions (menu ArchViz > 4. Run Interaction Self-Test).
    /// Writes SelfTest_Report.txt next to the Assets folder.
    /// </summary>
    public class ArchVizSelfTest : MonoBehaviour
    {
        public static bool Done;

        readonly StringBuilder m_Log = new StringBuilder();
        int m_Pass, m_Fail;

        void Check(bool ok, string msg)
        {
            if (ok) m_Pass++; else m_Fail++;
            m_Log.AppendLine((ok ? "PASS  " : "FAIL  ") + msg);
        }

        void Info(string msg) => m_Log.AppendLine("INFO  " + msg);

        static Vector3 At(Component c)
        {
            var col = c.GetComponentInChildren<Collider>();
            return col != null ? col.bounds.center : c.transform.position;
        }

        static Vector3 Far(Component c) => At(c) + new Vector3(0f, 0f, 8f);

        IEnumerator Start()
        {
            Done = false;
            yield return new WaitForSeconds(2.5f);

            // ---------- inventory
            var tv = FindFirstObjectByType<TVController>();
            var remote = FindFirstObjectByType<TVRemote>();
            var doors = FindObjectsByType<DoorHinge>(FindObjectsSortMode.None);
            var switches = FindObjectsByType<LightSwitch>(FindObjectsSortMode.None);
            var lamps = FindObjectsByType<LampToggle>(FindObjectsSortMode.None);
            var fanSwitches = FindObjectsByType<FanSwitch>(FindObjectsSortMode.None);
            var fans = FindObjectsByType<CeilingFan>(FindObjectsSortMode.None);
            var movables = FindObjectsByType<MovableFurniture>(FindObjectsSortMode.None);
            var props = FindObjectsByType<XRGrabInteractable>(FindObjectsSortMode.None).Where(g => g.GetComponent<MovableFurniture>() == null).ToArray();
            var areas = FindObjectsByType<TeleportationArea>(FindObjectsSortMode.None);
            var player = FindFirstObjectByType<DesktopPlayer>();
            Info(string.Format("Found: TV {0}, remote {1}, doors {2}, light switches {3}, lamps {4}, fan switches {5}, fans {6}, movable furniture {7}, props {8}, teleport floors {9}",
                tv != null, remote != null, doors.Length, switches.Length, lamps.Length, fanSwitches.Length, fans.Length, movables.Length, props.Length, areas.Length));

            // ---------- keyboard mode
            Check(DesktopModeSwitcher.DesktopActive && player != null && player.isActiveAndEnabled,
                  "No headset -> keyboard + mouse player is active");
            var rig = GameObject.Find("XR Origin Hands (XR Rig)");
            Check(rig == null || !rig.activeInHierarchy, "VR rig is switched off in keyboard mode");

            // ---------- fans are off until switched
            Check(fans.Length == 2 && fans.All(f => !f.isOn), "Ceiling fans are OFF at start");
            var r0 = fans.Select(f => f.transform.localRotation).ToArray();
            yield return new WaitForSeconds(1f);
            Check(fans.Select((f, i) => Quaternion.Angle(r0[i], f.transform.localRotation)).All(a => a < 1f), "Fans do not turn before the switch is used");
            foreach (var fs in fanSwitches)
            {
                Check(fs.TryUse(Far(fs)) == "Go closer to the switch" && !fs.fans[0].isOn, fs.transform.parent.name + ": cannot be used from far away");
                var rr = fs.fans[0].transform.localRotation;
                fs.TryUse(At(fs));
                yield return new WaitForSeconds(1.5f);
                Check(fs.fans[0].isOn && Quaternion.Angle(rr, fs.fans[0].transform.localRotation) > 5f, fs.transform.parent.name + ": switch ON -> fan spins");
                fs.TryUse(At(fs));
                Check(!fs.fans[0].isOn, fs.transform.parent.name + ": switch OFF -> fan stops");
            }

            // ---------- TV only with the remote
            Check(tv != null && !tv.isOn, "TV is OFF at start");
            Check(tv != null && tv.GetComponent<XRBaseInteractable>() == null, "TV screen itself is not a button (use the remote)");
            if (remote != null && player != null && tv != null)
            {
                Check(remote.tv == tv, "Remote is paired with the TV");
                player.PickUp(remote.transform);
                yield return new WaitForSeconds(0.6f);
                float d = Vector3.Distance(remote.transform.position, player.playerCamera.transform.position);
                Check(player.Held == remote.transform && d < 2.6f, "Player picks up the remote (now " + d.ToString("0.0") + " m from the eyes)");
                remote.Press();
                yield return null;
                Check(tv.isOn && tv.screen.sharedMaterial == tv.onMaterial, "Remote button -> TV ON");
                remote.Press();
                yield return null;
                Check(!tv.isOn, "Remote button again -> TV OFF");
                player.Drop();
                yield return new WaitForSeconds(1.5f);
                Check(remote.transform.position.y > -0.2f, "Remote drops and stays on a surface");
            }

            // ---------- door: lock + proximity
            foreach (var door in doors)
            {
                Check(door.doorLock != null && door.doorLock.isLocked, "Door has a lock and starts LOCKED");
                if (door.doorLock == null) continue;
                var q0 = door.hinge.localRotation;
                Check(door.TryUse(At(door)) == "The door is locked" && !door.isOpen, "Locked door does not open");
                Check(door.doorLock.TryUse(Far(door.doorLock)) == "Go closer to the lock" && door.doorLock.isLocked, "Lock cannot be used from far away");
                Check(door.doorLock.TryUse(At(door.doorLock)) == "Door unlocked" && !door.doorLock.isLocked, "Lock touched from close by -> UNLOCKED (green)");
                Check(door.TryUse(Far(door)) == "Go closer to the door" && !door.isOpen, "Unlocked door does not open from far away");
                door.TryUse(At(door));
                yield return new WaitForSeconds(2.5f);
                float open = Quaternion.Angle(q0, door.hinge.localRotation);
                Check(open > 60f, "Door touched from close by -> opens (" + open.ToString("0") + " deg)");
                door.TryUse(At(door));
                yield return new WaitForSeconds(2.5f);
                Check(Quaternion.Angle(q0, door.hinge.localRotation) < 10f, "Door touched again -> closes");
            }

            // ---------- light switches & lamps
            foreach (var ls in switches)
            {
                bool on = ls.isOn;
                Check(ls.TryUse(Far(ls)) == "Go closer to the switch" && ls.isOn == on, ls.transform.parent.name + ": cannot be used from far away");
                ls.TryUse(At(ls));
                Check(ls.isOn != on && ls.lights.All(l => l.enabled == ls.isOn), ls.transform.parent.name + " -> " + ls.lights.Length + " lights OFF");
                ls.TryUse(At(ls));
                Check(ls.isOn == on && ls.lights.All(l => l.enabled == on), ls.transform.parent.name + " -> lights ON again");
            }
            foreach (var lamp in lamps)
            {
                bool on = lamp.isOn;
                lamp.TryUse(At(lamp));
                Check(lamp.isOn != on && lamp.lights.All(l => l.enabled == lamp.isOn), lamp.transform.parent.name + " lamp OFF");
                lamp.TryUse(At(lamp));
                Check(lamp.isOn == on, lamp.transform.parent.name + " lamp ON again");
            }

            // ---------- walking with the keyboard player
            if (player != null)
            {
                var p0 = player.transform.position;
                var q = player.transform.rotation;
                var walkDir = SpawnUtil.ClearDirection(p0, 1.2f, player.transform.forward);
                for (int i = 0; i < 30; i++) { player.MoveBy(walkDir * 0.03f); yield return null; }
                float walked = (player.transform.position - p0).magnitude;
                Check(walked > 0.5f, "Keyboard player walks (" + walked.ToString("0.0") + " m)");
                for (int i = 0; i < 200; i++) { player.MoveBy(player.transform.right * 0.05f); yield return null; }
                bool floorHit = Physics.Raycast(player.transform.position + Vector3.up, Vector3.down, out var fh, 3f);
                Check(floorHit && (fh.collider.name.EndsWith("_Floor") || fh.collider.name.StartsWith("Rug")), "Walls stop the player (still inside, on " + (floorHit ? fh.collider.name : "nothing") + ")");
                player.transform.SetPositionAndRotation(p0, q);
                yield return null;
            }

            // ---------- carry furniture and props
            if (player != null)
            {
                var homePos = player.transform.position;
                foreach (var mf in movables.Where(m => m.name.StartsWith("DiningChair") || m.name.StartsWith("Armchair") || m.name.StartsWith("Plant")).Take(3))
                {
                    var t = mf.transform;
                    var start = t.position;
                    var startRot = t.rotation;
                    // stand on a free spot next to it, pick it up and walk 1 m towards the middle of the room
                    var stand = SpawnUtil.FindFreeSpot(new Vector3(start.x, 0f, start.z), 0.9f, 2.5f);
                    player.transform.position = new Vector3(stand.x, player.transform.position.y, stand.z);
                    yield return null;
                    var dir = SpawnUtil.ClearDirection(player.transform.position, 1.4f, homePos - stand);
                    player.PickUp(t);
                    for (int i = 0; i < 40; i++) { player.MoveBy(dir * 0.025f); yield return null; }
                    player.Drop();
                    yield return null;
                    var b = t.GetComponent<Collider>().bounds;
                    bool moved = Vector3.Distance(new Vector3(start.x, 0, start.z), new Vector3(t.position.x, 0, t.position.z)) > 0.3f;
                    bool upright = Vector3.Angle(t.up, Vector3.up) < 1f;
                    var own = t.GetComponentsInChildren<Collider>();
                    bool onSurface = Physics.RaycastAll(new Vector3(b.center.x, b.min.y + 0.05f, b.center.z), Vector3.down, 0.12f)
                                            .Any(h => System.Array.IndexOf(own, h.collider) < 0);
                    Check(moved && upright && onSurface, "Carry " + t.name + " to a new place -> stands upright on a surface" +
                          string.Format(" (moved {0}, upright {1}, on surface {2}, walk dir {3})", moved, upright, onSurface, dir));
                    t.SetPositionAndRotation(start, startRot);
                }

                var prop = props.FirstOrDefault(p => p.name.StartsWith("Book") && p.GetComponent<TVRemote>() == null) ?? props.FirstOrDefault();
                if (prop != null)
                {
                    var start = prop.transform.position;
                    var stand = SpawnUtil.FindFreeSpot(new Vector3(start.x, 0f, start.z), 0.7f, 2.5f);
                    player.transform.position = new Vector3(stand.x, player.transform.position.y, stand.z);
                    yield return null;
                    var dir = SpawnUtil.ClearDirection(player.transform.position, 1.4f, homePos - stand);
                    player.PickUp(prop.transform);
                    yield return new WaitForSeconds(0.6f);
                    bool inHand = Vector3.Distance(prop.transform.position, player.playerCamera.transform.position) < 2.6f;
                    for (int i = 0; i < 30; i++) { player.MoveBy(dir * 0.03f); yield return null; }
                    player.Drop();
                    yield return new WaitForSeconds(2f);
                    Check(inHand && Vector3.Distance(start, prop.transform.position) > 0.3f && prop.transform.position.y > -0.2f,
                          "Pick up " + prop.name + ", carry it and drop it somewhere else");
                }
            }

            // ---------- general
            yield return new WaitForSeconds(1f);
            Check(props.All(p => p.transform.position.y > -0.5f), "No object fell through the floor");
            Check(areas.Length >= 4, "Teleport floors for VR mode");

            long tris = 0;
            var seen = new System.Collections.Generic.HashSet<Mesh>();
            foreach (var mfl in FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
                if (mfl.sharedMesh != null && seen.Add(mfl.sharedMesh))
                    for (int sm = 0; sm < mfl.sharedMesh.subMeshCount; sm++)
                        tris += mfl.sharedMesh.GetIndexCount(sm) / 3;
            int frames = 0;
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 3f) { frames++; yield return null; }
            Info("Triangles: " + tris.ToString("N0") + "   Lights: " + FindObjectsByType<Light>(FindObjectsSortMode.None).Length +
                 "   Editor frame rate: " + (frames / (Time.realtimeSinceStartup - t0)).ToString("0") + " fps");

            m_Log.Insert(0, string.Format("ArchViz interaction self-test   PASS {0}   FAIL {1}\n\n", m_Pass, m_Fail));
            File.WriteAllText(Path.Combine(Application.dataPath, "../SelfTest_Report.txt"), m_Log.ToString());
            Debug.Log("[ArchViz] Self-test finished: PASS " + m_Pass + ", FAIL " + m_Fail);
            Done = true;
        }
    }
}
