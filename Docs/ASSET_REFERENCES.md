# Asset Reference List

**Student:** Md. Asadulla Al Galib – **ID:** 232-40-055

## Frameworks, packages and templates

| Asset | Source | Used for |
|---|---|---|
| Unity VR Template (Unity 6000.3.25f1, 6.3 LTS) | Unity Hub – Unity Technologies | Project base, XR rig, XR Device Simulator |
| XR Interaction Toolkit + Starter Assets | Unity Package Manager | Teleport, continuous move, snap turn, grab, ray/poke/direct interaction |
| OpenXR Plugin | Unity Package Manager | PC VR runtime (SteamVR, Meta Quest Link) |
| Universal Render Pipeline (URP) | Unity Package Manager | Rendering, Lit materials, post-processing |
| Autodesk Maya 2027 + Arnold | Autodesk | Modelling, texturing and render previews |

## Made for this project

| Asset | How it was made |
|---|---|
| House (walls, floors, ceilings, windows, door, skirting) | Modelled in Maya (`Maya/build_archviz.py`) |
| Furniture: sofa, armchairs, coffee/side tables, TV wall and unit, bookshelf, dining table and chairs, sideboard, kitchen cabinets and island, stools, bed, nightstands, wardrobe, slat wall, lamps, pendants, ceiling fans, plants, curtains, switches | Modelled in Maya |
| Textures: oak floor, walnut, ash, white and black marble, linen fabric, knit, rug, subway tiles, plaster, leaves | Generated procedurally (original), normal maps generated from height maps |
| Wall art and TV picture | Original generated images |
| Materials | Arnold standardSurface (Maya) and URP Lit (Unity) |
| Scripts | `LightSwitch`, `LampToggle`, `FanSwitch`, `CeilingFan`, `DoorHinge`, `TVController`, `TVRemote`, `MovableFurniture`, `PropRespawner`, `ArchVizSceneBuilder`, `ArchVizImportSettings`, Maya `build_archviz.py` |

## Downloaded third-party models / textures

None. If you add any, list them here with website, author, link and licence.

## AI assistance

AI (Claude) was used to help write the Maya build script and the Unity C# scripts.
