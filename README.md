# AR/VR Final Project – VR Architectural Visualization (ArchViz)

**Student:** Md. Asadulla Al Galib  
**ID:** 232-40-055  
**Course:** 0613-413 – Augmented and Virtual Reality Development, Department of MCT, Daffodil International University

A PC VR walkthrough of a realistic residential interior (living room, dining, kitchen and bedroom), modelled and textured in **Autodesk Maya**, exported as FBX and made interactive in **Unity 6.3 LTS (6000.3.25f1)** with the XR Interaction Toolkit (Unity VR Template, OpenXR, URP).

## What you can do in VR

| Interaction | How |
|---|---|
| Walk around | Teleport (point at the floor), continuous move with the thumbstick, snap turn |
| TV on / off | Point at the TV screen and select, or pick up the TV remote on the coffee table and pull the trigger |
| Open / close the door | Select the bedroom door |
| Room lights on / off | Wall switch in every room (living, dining, kitchen, bedroom) |
| Lamps on / off | Select the shade of the floor lamp or a bedside lamp |
| Ceiling fans on / off | Fan switch next to the light switch (living room and bedroom) |
| Move furniture | Grab chairs, armchairs, stools, coffee/side tables and plants (near or with the ray) and put them somewhere else – they settle on the floor when released |
| Pick up objects | Cushions, pillows, books, vases, bowls, fruit, candles, remote, chopping board – grab, move and throw |

## Realistic lighting

- Baked global illumination (Progressive GPU lightmapper) from a daylight sun and sky, with ambient occlusion and 3 bounces
- Room lights in **Mixed / Baked Indirect** mode: realistic baked bounce light, while the direct light can still be switched on and off
- Box-projected reflection probes and light probes in every room (movable objects are lit correctly)
- ACES tonemapping, bloom, white balance and colour grading (URP post-processing)

## Open and run

1. Open the folder in Unity Hub with **Unity 6000.3.25f1**.
2. Open `Assets/ArchViz/Scenes/ArchViz_Interior_VR.unity`.
3. Connect a PC VR headset (SteamVR / Meta Quest Link, OpenXR) and press **Play**. Without a headset the **XR Device Simulator** lets you test with mouse and keyboard.

## Automated test

Menu **ArchViz > 4. Run Interaction Self-Test** enters Play mode, sends real XR select events through the XR Interaction Manager to every interactable (TV, remote, door, all light switches, lamps, fan switches, movable furniture, props) and writes `SelfTest_Report.txt`. Last result: **54 passed, 0 failed**, about 165k triangles, 21 lights.

## Project structure

```
Assets/ArchViz/
  Models/      ArchViz_Interior.fbx (exported from Maya)
  Textures/    wood, marble, fabric, rug, tile textures + normal maps, artwork, TV image
  Materials/   URP Lit materials
  Scripts/     Runtime: LightSwitch, LampToggle, FanSwitch, CeilingFan, DoorHinge, TVController, TVRemote,
               MovableFurniture, PropRespawner
               Editor: ArchVizSceneBuilder (menu ArchViz > 1. Build VR Interior Scene / 2. Bake Lighting / 3. Update Materials Only)
  Settings/    Lighting settings, post-processing profile
  Scenes/      ArchViz_Interior_VR.unity
Maya/          Maya build script that creates the interior and exports the FBX
```

## Asset references

Full list: [`Docs/ASSET_REFERENCES.md`](Docs/ASSET_REFERENCES.md).
All models, textures and artwork were made for this project in Maya and with procedural texture generation (no downloaded third-party models).
Frameworks: Unity VR Template, XR Interaction Toolkit (+ Starter Assets), OpenXR Plugin, Universal Render Pipeline – © Unity Technologies.
AI assistance (Claude) was used to help write the Maya and Unity scripts.
