# AR/VR Final Project – VR Architectural Visualization (ArchViz)

**Student:** Md. Asadulla Al Galib  
**ID:** 232-40-055  
**Course:** 0613-413 – Augmented and Virtual Reality Development, Department of MCT, Daffodil International University

A PC VR walkthrough of a realistic residential interior (living room, dining, kitchen and bedroom), modelled and textured in **Autodesk Maya**, exported as FBX and made interactive in **Unity 6.3 LTS (6000.3.25f1)** with the XR Interaction Toolkit (Unity VR Template, OpenXR, URP).

## Two ways to play

**No headset (keyboard + mouse)** – starts automatically when no VR headset is running:

| Key | Action |
|---|---|
| W A S D / arrow keys | Walk (walls and furniture block you) |
| Shift | Run |
| Mouse | Look around |
| E or left click | Use what you look at: light switch, fan switch, door lock, door, lamp |
| Hold left mouse | Pick up and carry an object or furniture, release to put it down |
| R or right click | Press the TV remote button (while holding the remote) |
| Z / X, mouse wheel | Rotate / move what you are holding |
| Esc | Free the mouse cursor (click to capture it again) |

**VR headset (OpenXR)** – teleport, continuous move, snap turn; touch/press with your hands or controllers, grab with grip, remote button with trigger.

## Interactions

| What | How it works |
|---|---|
| Bedroom door | Starts **locked** (red lock). Go up to the door, touch the lock to unlock it (green), then touch the door to open or close it. It does not react from far away. |
| Ceiling fans | Stopped at the start. They only spin after you turn on the **fan switch** next to the light switch (living room, bedroom). |
| TV | Only with the **remote**: pick up the remote from the coffee table and press its button. |
| Room lights | Wall switch in every room, used from close by. |
| Lamps | Touch the shade of the floor lamp or a bedside lamp. |
| Furniture | Chairs, armchairs, stools, coffee/side tables and plants can be carried to a new place; they stand upright on the floor when put down. |
| Small objects | Cushions, pillows, books, vases, bowl, fruit, candles, remote… can be picked up, carried, dropped and thrown. |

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

Menu **ArchViz > 4. Run Interaction Self-Test** enters Play mode, checks keyboard mode, walking, the door lock and distance rules, TV by remote only, fans only by switch, every light switch and lamp, and carrying furniture and objects and writes `SelfTest_Report.txt`. Last result: **50 passed, 0 failed**, about 165k triangles, 21 lights.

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
