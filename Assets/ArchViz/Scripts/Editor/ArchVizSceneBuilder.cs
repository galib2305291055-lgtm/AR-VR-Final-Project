using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace ArchViz.EditorTools
{
    /// <summary>
    /// Builds the VR ArchViz scene from the Maya FBX (Assets/ArchViz/Models/ArchViz_Interior.fbx):
    /// URP materials, colliders, teleport floors, interactions (TV, doors, lamps, light/fan switches,
    /// movable furniture, grabbable props), realistic baked lighting, probes, post-processing and the XR rig.
    /// </summary>
    public static class ArchVizSceneBuilder
    {
        const string Root = "Assets/ArchViz";
        const string ModelPath = Root + "/Models/ArchViz_Interior.fbx";
        const string TexDir = Root + "/Textures";
        const string MatDir = Root + "/Materials";
        const string SettingsDir = Root + "/Settings";
        const string ScenePath = Root + "/Scenes/ArchViz_Interior_VR.unity";

        static readonly string[] Rooms = { "LivingRoom", "Dining", "Kitchen", "Bedroom" };

        static readonly string[] GrabbablePrefixes =
        {
            "Pillow", "Cushion", "Bowl", "Fruit", "Candle", "Vase", "SBVase", "SBTray", "Board", "FruitBowl",
            "Book", "TVRemote", "ShelfVase", "ShelfOrb", "Throw"
        };

        static readonly string[] MovablePrefixes =
        {
            "Armchair", "ReadingChair", "CoffeeTable", "SideTable", "DiningChair", "Stool", "Plant_", "KitchenPlant"
        };

        static Dictionary<string, Material> s_Mats;

        // ------------------------------------------------------------------ menu

        [MenuItem("ArchViz/1. Build VR Interior Scene", priority = 0)]
        public static void Build()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (model == null)
            {
                EditorUtility.DisplayDialog("ArchViz", "Model not found at " + ModelPath + ".\nExport the Maya scene to FBX first.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(SettingsDir);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateMaterials();

            var root = (GameObject)PrefabUtility.InstantiatePrefab(model);
            PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            root.name = "ArchViz_Interior";

            RemapMaterials(root);
            SetupArchitecture(root);
            var props = SetupProps(root);
            SetupFurniture(root);
            var roomBounds = RoomBounds(root);
            var lightsByRoom = SetupLights(root, roomBounds);
            SetupInteractive(root, lightsByRoom, props);
            SetupDoors(root);
            SetupTV(root, props);
            SetupEnvironmentLighting(root, roomBounds);
            SetupPostProcessing();
            AddXRRig(root);

            EditorSceneManager.SaveScene(scene, ScenePath);
            var list = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            list.AddRange(EditorBuildSettings.scenes.Where(s => s.path != ScenePath));
            EditorBuildSettings.scenes = list.ToArray();
            Debug.Log("[ArchViz] VR scene built: " + ScenePath + ". Next: ArchViz > 2. Bake Lighting.");
        }

        [MenuItem("ArchViz/3. Update Materials Only", priority = 2)]
        public static void UpdateMaterials()
        {
            CreateMaterials();
            UpdateProfile();
            Debug.Log("[ArchViz] Materials and post-processing updated.");
        }

        [MenuItem("ArchViz/2. Bake Lighting", priority = 1)]
        public static void Bake()
        {
            if (!Lightmapping.BakeAsync())
                Debug.LogWarning("[ArchViz] Could not start bake. Use Window > Rendering > Lighting > Generate Lighting.");
        }

        // ------------------------------------------------------------------ materials

        static void CreateMaterials()
        {
            s_Mats = new Dictionary<string, Material>();
            M("Plaster", C(0.86f, 0.84f, 0.80f), 0.12f, normal: "plaster_nrm", nScale: 0.3f, tiling: new Vector2(3, 3));
            M("PaintSage", C(0.52f, 0.58f, 0.52f), 0.12f, normal: "plaster_nrm", nScale: 0.3f, tiling: new Vector2(3, 3));
            M("Ceiling", C(0.96f, 0.96f, 0.95f), 0.05f);
            M("Skirting", C(0.93f, 0.93f, 0.91f), 0.6f);
            M("OakFloor", Color.white, 0.55f, tex: "oak_floor_col", normal: "oak_floor_nrm", nScale: 0.6f);
            M("OakFloorWarm", Color.white, 0.55f, tex: "oak_floor_warm_col", normal: "oak_floor_warm_nrm", nScale: 0.6f);
            M("MarbleWhite", Color.white, 0.7f, tex: "marble_white_col");
            M("MarbleBlack", new Color(1.6f, 1.55f, 1.5f), 0.5f, tex: "marble_black_col");
            M("Walnut", Color.white, 0.6f, tex: "walnut_col");
            M("Ash", Color.white, 0.5f, tex: "ash_col");
            M("LinenSand", C(0.78f, 0.70f, 0.60f), 0.15f, tex: "fabric_col", normal: "fabric_nrm", nScale: 0.5f, tiling: new Vector2(4, 4));
            M("LinenGrey", C(0.55f, 0.56f, 0.57f), 0.15f, tex: "fabric_col", normal: "fabric_nrm", nScale: 0.5f, tiling: new Vector2(4, 4));
            M("LinenWhite", C(0.92f, 0.91f, 0.88f), 0.15f, tex: "fabric_col", normal: "fabric_nrm", nScale: 0.5f, tiling: new Vector2(4, 4), doubleSided: true);
            M("VelvetGreen", C(0.16f, 0.30f, 0.24f), 0.35f, tex: "fabric_col", normal: "fabric_nrm", nScale: 0.4f, tiling: new Vector2(4, 4));
            M("Terracotta", C(0.62f, 0.33f, 0.22f), 0.15f, tex: "fabric_col", normal: "knit_nrm", nScale: 0.6f, tiling: new Vector2(2, 2));
            M("Rug", Color.white, 0.05f, tex: "rug_col", normal: "rug_nrm", nScale: 0.5f);
            M("Curtain", new Color(0.93f, 0.92f, 0.88f, 0.82f), 0.1f, transparent: true, doubleSided: true);
            M("Glass", new Color(0.85f, 0.92f, 0.95f, 0.12f), 0.95f, transparent: true);
            M("FrostedGlass", new Color(0.98f, 0.96f, 0.92f, 0.85f), 0.4f, transparent: true, emission: new Color(1f, 0.85f, 0.65f) * 1.6f);
            M("Brass", C(0.86f, 0.68f, 0.40f), 0.75f, metallic: 1f);
            M("BlackMetal", C(0.04f, 0.04f, 0.04f), 0.6f, metallic: 1f);
            M("Steel", C(0.80f, 0.80f, 0.80f), 0.8f, metallic: 1f);
            M("Aluminium", C(0.20f, 0.20f, 0.21f), 0.65f, metallic: 1f);
            M("Lacquer", C(0.90f, 0.89f, 0.86f), 0.75f);
            M("LacquerSage", C(0.47f, 0.54f, 0.48f), 0.7f);
            M("Screen", C(0.02f, 0.02f, 0.02f), 0.8f);
            M("TV_On", Color.black, 0.9f, emissionTex: "tv_on", emission: Color.white * 1.2f);
            M("BlackGlass", C(0.01f, 0.01f, 0.01f), 0.97f);
            M("Ceramic", C(0.92f, 0.90f, 0.86f), 0.8f);
            M("CeramicDark", C(0.12f, 0.12f, 0.13f), 0.6f);
            M("Clay", C(0.66f, 0.42f, 0.30f), 0.15f);
            M("Fruit", C(0.75f, 0.10f, 0.08f), 0.6f);
            M("Soil", C(0.10f, 0.07f, 0.05f), 0.0f);
            M("Leaf", Color.white, 0.5f, tex: "leaf_col", doubleSided: true);
            M("Stem", C(0.20f, 0.28f, 0.12f), 0.3f);
            M("Grass", C(0.20f, 0.30f, 0.12f), 0.1f);
            M("LampShade", C(0.95f, 0.90f, 0.80f), 0.2f, doubleSided: true, emission: new Color(1f, 0.82f, 0.6f) * 0.9f);
            M("Bulb", Color.white, 0.5f, emission: new Color(1f, 0.85f, 0.65f) * 3f);
            M("Canvas01", Color.white, 0.1f, tex: "art_01");
            M("Canvas02", Color.white, 0.1f, tex: "art_02");
            M("Canvas03", Color.white, 0.1f, tex: "art_03");
            M("Subway", Color.white, 0.85f, tex: "subway_col", normal: "subway_nrm", nScale: 0.8f, tiling: new Vector2(2, 1));
            var books = new[] { C(0.55f, 0.15f, 0.12f), C(0.12f, 0.22f, 0.38f), C(0.75f, 0.68f, 0.52f), C(0.18f, 0.30f, 0.22f),
                                C(0.85f, 0.82f, 0.76f), C(0.30f, 0.18f, 0.12f), C(0.62f, 0.48f, 0.25f) };
            for (int i = 0; i < books.Length; i++) M("Book" + i, books[i], 0.4f);
            AssetDatabase.SaveAssets();
        }

        static Color C(float r, float g, float b) => new Color(r, g, b, 1f);

        static Texture2D T(string name) => string.IsNullOrEmpty(name) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/" + name + ".png");

        static Material M(string name, Color color, float smoothness, float metallic = 0f, string tex = null,
                          string normal = null, float nScale = 1f, Vector2? tiling = null, bool transparent = false,
                          bool doubleSided = false, Color? emission = null, string emissionTex = null)
        {
            string path = MatDir + "/M_" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool isNew = mat == null;
            if (isNew) mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));

            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            var bt = T(tex);
            if (bt != null) mat.SetTexture("_BaseMap", bt);
            var nt = T(normal);
            if (nt != null)
            {
                mat.SetTexture("_BumpMap", nt);
                mat.SetFloat("_BumpScale", nScale);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetTextureScale("_BaseMap", tiling ?? Vector2.one);
            if (doubleSided)
            {
                mat.SetFloat("_Cull", 0f);
                mat.doubleSidedGI = true;
            }
            if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
                var et = T(emissionTex);
                if (et != null) mat.SetTexture("_EmissionMap", et);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            if (isNew) AssetDatabase.CreateAsset(mat, path);
            else EditorUtility.SetDirty(mat);
            s_Mats[name] = mat;
            return mat;
        }

        static Material Lookup(string importedName)
        {
            if (string.IsNullOrEmpty(importedName)) return null;
            string n = importedName.Replace(" (Instance)", "");
            if (n.StartsWith("M_")) n = n.Substring(2);
            if (n.EndsWith("SG")) n = n.Substring(0, n.Length - 2);
            if (s_Mats.TryGetValue(n, out var m)) return m;
            // tolerate suffixes added by the FBX exporter, e.g. "M_Walnut1"
            var key = s_Mats.Keys.OrderByDescending(k => k.Length).FirstOrDefault(k => n.StartsWith(k));
            return key != null ? s_Mats[key] : null;
        }

        static void RemapMaterials(GameObject root)
        {
            int missing = 0;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i] != null ? Lookup(mats[i].name) : null;
                    if (m != null) mats[i] = m;
                    else missing++;
                }
                r.sharedMaterials = mats;
            }
            if (missing > 0) Debug.LogWarning("[ArchViz] " + missing + " material slots kept their imported material.");
        }

        // ------------------------------------------------------------------ helpers

        static IEnumerable<Transform> All(GameObject root) => root.GetComponentsInChildren<Transform>(true);

        static Transform Find(GameObject root, string name) => All(root).FirstOrDefault(t => t.name == name);

        static bool HasAncestor(Transform t, string prefix)
        {
            for (var p = t.parent; p != null; p = p.parent)
                if (p.name.StartsWith(prefix)) return true;
            return false;
        }

        static void SetStatic(GameObject go, bool contributeGI)
        {
            var flags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic |
                        StaticEditorFlags.ReflectionProbeStatic;
            if (contributeGI) flags |= StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic;
            GameObjectUtility.SetStaticEditorFlags(go, flags);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.receiveGI = contributeGI ? ReceiveGI.Lightmaps : ReceiveGI.LightProbes;
        }

        static Bounds LocalBounds(Transform t)
        {
            var b = new Bounds(Vector3.zero, Vector3.zero);
            bool first = true;
            foreach (var r in t.GetComponentsInChildren<Renderer>())
            {
                var wb = r.bounds;
                var c = wb.center;
                var e = wb.extents;
                for (int i = 0; i < 8; i++)
                {
                    var corner = c + Vector3.Scale(e, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var lc = t.InverseTransformPoint(corner);
                    if (first) { b = new Bounds(lc, Vector3.zero); first = false; }
                    else b.Encapsulate(lc);
                }
            }
            return b;
        }

        static BoxCollider FitBox(GameObject go)
        {
            var b = LocalBounds(go.transform);
            var bc = go.AddComponent<BoxCollider>();
            bc.center = b.center;
            bc.size = new Vector3(Mathf.Max(b.size.x, 0.01f), Mathf.Max(b.size.y, 0.01f), Mathf.Max(b.size.z, 0.01f));
            return bc;
        }

        static void MeshBox(GameObject go)
        {
            var mf = go.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null || go.GetComponent<Collider>() != null) return;
            var bc = go.AddComponent<BoxCollider>();
            bc.center = mf.sharedMesh.bounds.center;
            bc.size = mf.sharedMesh.bounds.size;
        }

        // ------------------------------------------------------------------ architecture & furniture

        static void SetupArchitecture(GameObject root)
        {
            foreach (var groupName in new[] { "House", "Fixtures" })
            {
                var g = Find(root, groupName);
                if (g == null) continue;
                foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true))
                {
                    var go = mf.gameObject;
                    bool isDoor = HasAncestor(go.transform, "DoorLeaf") || go.name.StartsWith("DoorLeaf");
                    if (isDoor) continue;
                    SetStatic(go, groupName == "House");
                    if (go.name.StartsWith("Roof")) continue;
                    go.AddComponent<MeshCollider>();
                    if (go.name.EndsWith("_Floor"))
                    {
                        var area = go.AddComponent<TeleportationArea>();
                        SetTeleportLayer(area);
                    }
                }
            }
            var curtains = Find(root, "Curtains");
            if (curtains != null)
                foreach (var r in curtains.GetComponentsInChildren<MeshRenderer>(true))
                    SetStatic(r.gameObject, false);
        }

        static void SetTeleportLayer(BaseTeleportationInteractable area)
        {
            int mask = InteractionLayerMask.GetMask("Teleport");
            area.interactionLayers = mask != 0 ? mask : -1;
        }

        static List<Transform> SetupProps(GameObject root)
        {
            var propsRoot = new GameObject("Props").transform;
            var furniture = Find(root, "Furniture");
            var found = new List<Transform>();
            if (furniture == null) return found;
            foreach (var t in furniture.GetComponentsInChildren<Transform>(true))
            {
                if (t.GetComponent<MeshFilter>() == null) continue;
                if (!GrabbablePrefixes.Any(p => t.name.StartsWith(p))) continue;
                if (t.name.StartsWith("BookCover")) continue;
                if (HasAncestor(t, "Bookshelf")) continue;
                found.Add(t);
            }
            foreach (var t in found)
            {
                t.SetParent(propsRoot, true);
                var go = t.gameObject;
                MeshBox(go);
                var rb = go.AddComponent<Rigidbody>();
                rb.mass = 0.4f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                var grab = go.AddComponent<XRGrabInteractable>();
                grab.throwOnDetach = true;
                grab.useDynamicAttach = true;
                go.AddComponent<PropRespawner>();
                var mr = go.GetComponent<MeshRenderer>();
                if (mr != null) mr.receiveGI = ReceiveGI.LightProbes;
            }
            return found;
        }

        static void SetupFurniture(GameObject root)
        {
            var furniture = Find(root, "Furniture");
            if (furniture == null) return;
            foreach (Transform roomGroup in furniture)
            {
                foreach (Transform item in roomGroup.Cast<Transform>().ToList())
                {
                    if (MovablePrefixes.Any(p => item.name.StartsWith(p)))
                    {
                        FitBox(item.gameObject);
                        var rb = item.gameObject.AddComponent<Rigidbody>();
                        rb.isKinematic = true;
                        rb.useGravity = false;
                        var grab = item.gameObject.AddComponent<XRGrabInteractable>();
                        grab.movementType = XRBaseInteractable.MovementType.Kinematic;
                        grab.useDynamicAttach = true;
                        grab.throwOnDetach = false;
                        item.gameObject.AddComponent<MovableFurniture>();
                        foreach (var mr in item.GetComponentsInChildren<MeshRenderer>(true))
                            mr.receiveGI = ReceiveGI.LightProbes;
                    }
                    else
                    {
                        foreach (var mf in item.GetComponentsInChildren<MeshFilter>(true))
                        {
                            var go = mf.gameObject;
                            var size = mf.sharedMesh != null ? mf.sharedMesh.bounds.size : Vector3.zero;
                            bool big = Mathf.Max(size.x, size.y, size.z) * go.transform.lossyScale.x > 0.35f;
                            SetStatic(go, big && !go.name.StartsWith("Leaf") && !go.name.Contains("Book"));
                            MeshBox(go);
                        }
                    }
                }
            }
        }

        // ------------------------------------------------------------------ lights

        static Dictionary<string, Bounds> RoomBounds(GameObject root)
        {
            var d = new Dictionary<string, Bounds>();
            foreach (var room in Rooms)
            {
                var f = Find(root, room + "_Floor");
                if (f == null) continue;
                var b = f.GetComponent<Renderer>().bounds;
                b.Encapsulate(b.center + Vector3.up * 2.8f);
                b.Expand(new Vector3(0.05f, 0.2f, 0.05f));
                d[room] = b;
            }
            return d;
        }

        static string RoomAt(Dictionary<string, Bounds> rooms, Vector3 p)
        {
            foreach (var kv in rooms)
                if (kv.Value.Contains(p)) return kv.Key;
            return null;
        }

        static Light AddLight(Transform marker, LightType type, float intensity, float range, float kelvin, bool shadows)
        {
            var l = marker.gameObject.AddComponent<Light>();
            l.type = type;
            l.intensity = intensity;
            l.range = range;
            l.useColorTemperature = true;
            l.colorTemperature = kelvin;
            l.color = Color.white;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            l.lightmapBakeType = LightmapBakeType.Mixed;   // baked bounce + realtime direct, still switchable
            l.bounceIntensity = 1.5f;
            return l;
        }

        static Dictionary<string, List<Light>> SetupLights(GameObject root, Dictionary<string, Bounds> rooms)
        {
            var byRoom = new Dictionary<string, List<Light>>();
            foreach (var r in Rooms) byRoom[r] = new List<Light>();

            foreach (var t in All(root).Where(t => t.name.StartsWith("LM_")).ToList())
            {
                if (t.name.Contains("_Down"))
                {
                    t.rotation = Quaternion.Euler(90f, 0f, 0f);
                    var l = AddLight(t, LightType.Spot, 4.5f, 5.5f, 4000f, false);
                    l.spotAngle = 130f;
                    l.innerSpotAngle = 80f;
                    var room = RoomAt(rooms, t.position);
                    if (room != null) byRoom[room].Add(l);
                }
                else if (t.name.Contains("Lamp"))
                {
                    var l = AddLight(t, LightType.Point, 2.0f, 4.0f, 3200f, false);
                    l.lightmapBakeType = LightmapBakeType.Realtime; // lamps can be moved/switched freely
                    var parent = t.parent;
                    var shade = parent != null ? parent.GetComponentsInChildren<Transform>().FirstOrDefault(x => x.name.Contains("Shade") && x.GetComponent<MeshFilter>() != null) : null;
                    var glows = parent != null ? parent.GetComponentsInChildren<Renderer>().Where(r => r.name.Contains("Shade") || r.name.Contains("Bulb")).ToArray() : new Renderer[0];
                    if (shade != null)
                    {
                        MeshBox(shade.gameObject);
                        shade.gameObject.AddComponent<XRSimpleInteractable>();
                        var lt = shade.gameObject.AddComponent<LampToggle>();
                        lt.lights = new[] { l };
                        lt.glowRenderers = glows;
                    }
                }
                else
                {
                    // pendants: controlled by the room switch
                    var l = AddLight(t, LightType.Point, 2.5f, 4.5f, 3200f, false);
                    var room = RoomAt(rooms, t.position);
                    if (room != null) byRoom[room].Add(l);
                }
            }
            return byRoom;
        }

        static void SetupInteractive(GameObject root, Dictionary<string, List<Light>> lightsByRoom, List<Transform> props)
        {
            foreach (var room in Rooms)
            {
                var sw = Find(root, "Switch_" + room);
                if (sw != null)
                {
                    var plate = sw.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name.Contains("_Plate"));
                    var rocker = sw.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name.Contains("_Rocker"));
                    var target = plate != null ? plate.gameObject : sw.gameObject;
                    FitBox(target).size *= 1.6f; // easier to hit in VR
                    target.AddComponent<XRSimpleInteractable>();
                    var ls = target.AddComponent<LightSwitch>();
                    ls.lights = lightsByRoom[room].ToArray();
                    var glows = new List<Renderer>();
                    foreach (var l in ls.lights)
                        if (l.transform.parent != null)
                            glows.AddRange(l.transform.parent.GetComponentsInChildren<Renderer>().Where(r => r.name.Contains("Globe")));
                    ls.emissiveRenderers = glows.ToArray();
                    ls.toggleVisual = rocker;
                }

                var fs = Find(root, "FanSwitch_" + room);
                var fanRoot = Find(root, "CeilingFan_" + room);
                if (fanRoot != null)
                {
                    var rotor = fanRoot.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name.StartsWith("FanRotor"));
                    if (rotor != null)
                    {
                        var fan = rotor.gameObject.AddComponent<CeilingFan>();
                        fan.rpm = 70f;
                        fan.isOn = false;
                        if (fs != null)
                        {
                            var plate = fs.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name.Contains("_Plate"));
                            var target = plate != null ? plate.gameObject : fs.gameObject;
                            FitBox(target).size *= 1.6f;
                            target.AddComponent<XRSimpleInteractable>();
                            var s = target.AddComponent<FanSwitch>();
                            s.fans = new[] { fan };
                            s.toggleVisual = fs.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name.Contains("_Rocker"));
                        }
                    }
                    foreach (var r in fanRoot.GetComponentsInChildren<MeshRenderer>()) r.receiveGI = ReceiveGI.LightProbes;
                }
            }
        }

        static void SetupDoors(GameObject root)
        {
            foreach (var t in All(root).Where(t => t.name.StartsWith("DoorLeaf") && t.GetComponent<MeshFilter>() == null).ToList())
            {
                var doorBox = FitBox(t.gameObject);
                var doorInteractable = t.gameObject.AddComponent<XRSimpleInteractable>();
                doorInteractable.colliders.Clear();
                doorInteractable.colliders.Add(doorBox); // the lock has its own collider + interactable
                var door = t.gameObject.AddComponent<DoorHinge>();
                door.hinge = t;
                door.openAngle = 95f;
                door.doorLock = AddDoorLock(t, doorBox);
                foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) r.receiveGI = ReceiveGI.LightProbes;
            }
        }

        static GameObject Cube(string name, Transform parent, Vector3 localPos, Vector3 sizeMeters, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            var ls = parent.lossyScale;
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = new Vector3(sizeMeters.x / Mathf.Abs(ls.x), sizeMeters.y / Mathf.Abs(ls.y), sizeMeters.z / Mathf.Abs(ls.z));
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        /// <summary>Thumb-turn lock above the door handle (red = locked, green = unlocked).</summary>
        static DoorLock AddDoorLock(Transform door, BoxCollider doorBox)
        {
            var handle = door.GetComponentsInChildren<Transform>().FirstOrDefault(c => c.name.StartsWith("Rose"))
                         ?? door.GetComponentsInChildren<Transform>().FirstOrDefault(c => c.name.StartsWith("Handle"));
            Vector3 lp = handle != null ? door.InverseTransformPoint(handle.position) : doorBox.center;
            var ls = door.lossyScale;
            lp.y += 0.14f / Mathf.Abs(ls.y);
            bool thinX = doorBox.size.x * Mathf.Abs(ls.x) < doorBox.size.z * Mathf.Abs(ls.z);
            lp = thinX ? new Vector3(doorBox.center.x, lp.y, lp.z) : new Vector3(lp.x, lp.y, doorBox.center.z);
            float depth = 0.075f;
            Vector3 Size(float w, float h, float d) => thinX ? new Vector3(d, h, w) : new Vector3(w, h, d);

            var lockGo = new GameObject("Door Lock");
            lockGo.transform.SetParent(door, false);
            lockGo.transform.localPosition = lp;
            var plate = Cube("Lock Plate", lockGo.transform, Vector3.zero, Size(0.05f, 0.09f, depth), s_Mats["Brass"]);
            var turn = Cube("Thumb Turn", lockGo.transform, Vector3.zero, Size(0.012f, 0.045f, depth + 0.02f), s_Mats["BlackMetal"]);
            var indicator = Cube("Lock Indicator", lockGo.transform, new Vector3(0f, -0.03f / Mathf.Abs(ls.y), 0f),
                                 Size(0.02f, 0.012f, depth + 0.012f), s_Mats["Bulb"]);
            var col = lockGo.AddComponent<BoxCollider>();
            col.size = new Vector3(Size(0.08f, 0.12f, depth + 0.04f).x / Mathf.Abs(ls.x), 0.12f / Mathf.Abs(ls.y), Size(0.08f, 0.12f, depth + 0.04f).z / Mathf.Abs(ls.z));
            lockGo.AddComponent<XRSimpleInteractable>();
            var dl = lockGo.AddComponent<DoorLock>();
            dl.thumbTurn = turn.transform;
            dl.indicator = indicator.GetComponent<Renderer>();
            dl.isLocked = true;
            foreach (var r in lockGo.GetComponentsInChildren<MeshRenderer>()) r.receiveGI = ReceiveGI.LightProbes;
            return dl;
        }

        static void SetupTV(GameObject root, List<Transform> props)
        {
            var screen = All(root).FirstOrDefault(t => t.name.StartsWith("TVScreen") && t.GetComponent<MeshRenderer>() != null);
            if (screen == null) return;
            MeshBox(screen.gameObject);
            var tv = screen.gameObject.AddComponent<TVController>(); // switched only with the remote
            tv.screen = screen.GetComponent<MeshRenderer>();
            tv.offMaterial = s_Mats["Screen"];
            tv.onMaterial = s_Mats["TV_On"];
            var glowGo = new GameObject("TV Glow");
            glowGo.transform.SetParent(screen, false);
            glowGo.transform.position = screen.GetComponent<Renderer>().bounds.center + (Find(root, "Look_Target") != null ? Vector3.zero : Vector3.zero);
            var glow = glowGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.range = 2.5f;
            glow.intensity = 0.6f;
            glow.color = new Color(0.65f, 0.75f, 1f);
            glow.lightmapBakeType = LightmapBakeType.Realtime;
            glow.shadows = LightShadows.None;
            tv.screenGlow = glow;
            var remote = props.FirstOrDefault(p => p.name.StartsWith("TVRemote"));
            if (remote != null)
            {
                var rc = remote.gameObject.AddComponent<TVRemote>();
                rc.tv = tv;
                // red power button on top of the remote
                var mf = remote.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    var mb = mf.sharedMesh.bounds;
                    var rls = remote.lossyScale;
                    var top = mb.center + Vector3.up * mb.extents.y;
                    float longAxis = Mathf.Max(mb.size.x, mb.size.z);
                    var bpos = top + (mb.size.z >= mb.size.x ? Vector3.forward : Vector3.right) * (longAxis * 0.3f);
                    var btn = Cube("Power Button", remote, bpos, new Vector3(0.014f, 0.014f, 0.014f), s_Mats["Fruit"]);
                    rc.powerButton = btn.transform;
                }
            }
        }

        // ------------------------------------------------------------------ realistic lighting

        static void SetupEnvironmentLighting(GameObject root, Dictionary<string, Bounds> rooms)
        {
            var lighting = new GameObject("Environment Lighting").transform;

            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(lighting);
            sunGo.transform.rotation = Quaternion.Euler(38f, 150f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.useColorTemperature = true;
            sun.colorTemperature = 5600f;
            sun.intensity = 3.0f;
            sun.shadows = LightShadows.Soft;
            sun.lightmapBakeType = LightmapBakeType.Baked;
            sun.bounceIntensity = 1.8f;
            RenderSettings.sun = sun;

            var skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                var skyPath = MatDir + "/M_Sky.mat";
                var sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
                if (sky == null) { sky = new Material(skyShader); AssetDatabase.CreateAsset(sky, skyPath); }
                sky.SetFloat("_SunSize", 0.035f);
                sky.SetFloat("_AtmosphereThickness", 0.9f);
                sky.SetColor("_SkyTint", new Color(0.45f, 0.55f, 0.7f));
                sky.SetColor("_GroundColor", new Color(0.35f, 0.33f, 0.3f));
                sky.SetFloat("_Exposure", 1.4f);
                RenderSettings.skybox = sky;
            }
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 1.5f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 0.7f;

            // reflection probes + light probes per room
            foreach (var kv in rooms)
            {
                var b = kv.Value;
                var rp = new GameObject("Reflection Probe " + kv.Key);
                rp.transform.SetParent(lighting);
                rp.transform.position = new Vector3(b.center.x, b.min.y + 1.4f, b.center.z);
                var probe = rp.AddComponent<ReflectionProbe>();
                probe.mode = ReflectionProbeMode.Baked;
                probe.boxProjection = true;
                probe.size = new Vector3(b.size.x, 2.8f, b.size.z);
                probe.center = Vector3.zero;
                probe.resolution = 256;
                probe.importance = 1;

                var lp = new GameObject("Light Probes " + kv.Key);
                lp.transform.SetParent(lighting);
                var grp = lp.AddComponent<LightProbeGroup>();
                var pts = new List<Vector3>();
                int nx = Mathf.Max(2, Mathf.CeilToInt(b.size.x / 1.2f) + 1);
                int nz = Mathf.Max(2, Mathf.CeilToInt(b.size.z / 1.2f) + 1);
                foreach (var y in new[] { 0.3f, 1.2f, 2.3f })
                    for (int i = 0; i < nx; i++)
                        for (int j = 0; j < nz; j++)
                            pts.Add(new Vector3(b.min.x + 0.25f + (b.size.x - 0.5f) * i / (nx - 1), b.min.y + y,
                                                b.min.z + 0.25f + (b.size.z - 0.5f) * j / (nz - 1)));
                grp.probePositions = pts.ToArray();
            }

            string lsPath = SettingsDir + "/ArchViz_Lighting.lighting";
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(lsPath);
            if (ls == null)
            {
                ls = new LightingSettings();
                AssetDatabase.CreateAsset(ls, lsPath);
            }
            ls.bakedGI = true;
            ls.realtimeGI = false;
            ls.mixedBakeMode = MixedLightingMode.IndirectOnly;
            ls.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
            ls.lightmapResolution = 14f;
            ls.lightmapPadding = 4;
            ls.lightmapMaxSize = 2048;
            ls.ao = true;
            ls.aoMaxDistance = 0.8f;
            ls.directSampleCount = 32;
            ls.indirectSampleCount = 256;
            ls.environmentSampleCount = 256;
            ls.maxBounces = 3;
            EditorUtility.SetDirty(ls);
            Lightmapping.lightingSettings = ls;
        }

        static T Comp<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (!profile.TryGet(out T c))
            {
                c = profile.Add<T>(true);
                AssetDatabase.AddObjectToAsset(c, profile);
            }
            return c;
        }

        static void SetupPostProcessing()
        {
            var profile = UpdateProfile();
            var go = new GameObject("Post Processing");
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
        }

        static VolumeProfile UpdateProfile()
        {
            string path = SettingsDir + "/ArchViz_PostProcessing.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            Comp<Tonemapping>(profile).mode.Override(TonemappingMode.ACES);
            var bloom = Comp<Bloom>(profile);
            bloom.intensity.Override(0.4f);
            bloom.threshold.Override(1.0f);
            bloom.scatter.Override(0.6f);
            var color = Comp<ColorAdjustments>(profile);
            color.postExposure.Override(0.6f);
            color.contrast.Override(10f);
            color.saturation.Override(5f);
            var wb = Comp<WhiteBalance>(profile);
            wb.temperature.Override(4f);
            Comp<Vignette>(profile).intensity.Override(0.15f);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        // ------------------------------------------------------------------ XR rig

        static void AddXRRig(GameObject root)
        {
            var spawn = Find(root, "Spawn_Point");
            var look = Find(root, "Look_Target");
            GameObject rig = null;
            foreach (var name in new[] { "XR Origin Hands (XR Rig)", "XR Interaction Setup", "XR Origin (XR Rig)" })
            {
                foreach (var guid in AssetDatabase.FindAssets(name + " t:Prefab"))
                {
                    var p = AssetDatabase.GUIDToAssetPath(guid);
                    if (Path.GetFileNameWithoutExtension(p) != name) continue;
                    rig = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(p));
                    break;
                }
                if (rig != null) break;
            }
            if (rig == null)
            {
                Debug.LogWarning("[ArchViz] XR rig prefab not found. Import XR Interaction Toolkit Starter Assets.");
                return;
            }
            Physics.SyncTransforms();
            Vector3 start = spawn != null ? new Vector3(spawn.position.x, 0f, spawn.position.z) : rig.transform.position;
            // never spawn inside or against furniture: free spot with 1.5 m of open floor towards the TV
            Vector3 lookDir = look != null ? look.position - start : Vector3.forward;
            start = SpawnUtil.FindFreeSpot(start, 0f, 3.5f, lookDir, 1.5f);
            rig.transform.position = start;
            if (look != null)
            {
                var dir = look.position - start;
                dir.y = 0;
                if (dir.sqrMagnitude > 0.01f) rig.transform.rotation = Quaternion.LookRotation(dir);
            }
            if (Object.FindFirstObjectByType<XRInteractionManager>() == null)
                new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();
            foreach (var cam in rig.GetComponentsInChildren<Camera>(true))
            {
                var data = cam.GetUniversalAdditionalCameraData();
                if (data != null) data.renderPostProcessing = true;
            }
            AddDesktopPlayer(rig);
        }

        /// <summary>Keyboard + mouse player, switched on automatically when no headset is connected.</summary>
        static void AddDesktopPlayer(GameObject rig)
        {
            var player = new GameObject("Desktop Player (keyboard + mouse)");
            player.transform.SetPositionAndRotation(rig.transform.position + Vector3.up * 0.05f, rig.transform.rotation);
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.75f;
            cc.radius = 0.25f;
            cc.center = new Vector3(0f, 0.875f, 0f);
            cc.stepOffset = 0.25f;
            cc.slopeLimit = 50f;
            var camGo = new GameObject("Player Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(player.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.62f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.fieldOfView = 70f;
            camGo.AddComponent<AudioListener>();
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null) data.renderPostProcessing = true;
            var dp = player.AddComponent<DesktopPlayer>();
            dp.playerCamera = cam;
            player.SetActive(false);

            var sw = new GameObject("Desktop / VR Mode Switcher").AddComponent<DesktopModeSwitcher>();
            sw.xrRig = rig;
            sw.desktopPlayer = dp;
        }
    }
}
