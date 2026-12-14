# Tactile Atlas

**Walking across the back of my hand**

Jeffrey Wang · [Download the illustrated PDF](docs/Tactile-Atlas.pdf) · [Try the demo](#try-the-pipeline-without-a-sensor) · [Windows guide](docs/window-guide.md)

*Would I recognize the back of my hand from inside a crease?*

I built Tactile Atlas to turn small impressions of skin into a landscape you can walk through. A camera inside a GelSight Mini records how a small patch of my hand deforms a soft gel. I join those impressions into a 3D surface, then lower the viewer to the height of a wrinkle.

[![Overhead GelSight mesh and warm walking view of the same surface](docs/figures/mesh-views.png)](docs/figures/mesh-views.png)

*The same 792,000 triangles viewed from above and from inside the landscape. Both views amplify height 16×.*

I make things with my hands. Here, my hand makes the mark and supplies the material. When I lift the sensor away, the skin springs back. The landscape holds on to that moment of contact.

## Recording a touch

I built a Windows application in Python and Qt around Golan Levin’s p5.js GelSight viewer. Inside the GelSight Mini, colored lights illuminate a soft gel. When skin presses into the gel, the changing colors reveal which way the surface tilts. A neural network estimates those slopes, and the software combines them into a relative height map.

For skin, I hold the sensor by hand. I record the untouched gel, choose a grid cell, make contact and press Enter. I wait for the save, lift clear and move to the next patch. If I press harder or tilt my wrist, different lines appear. Each pause gives me a choice about which impression to keep.

[![RGB gallery showing the occupied grid cells and the selected contact](docs/windows/rgb.png)](docs/windows/rgb.png)

*The gallery contains 96 occupied cells. Selecting a tile brings up its saved impression on the right.*

I also built a mode for the Bantam Tools ArtFrame to revisit positions on fixed test objects. An optional Sensel Morph measures changes in load beneath the object. Returning to the same position and repeating the same pressure are two different problems.

## Finding one crease

A single groove can produce two strong edges. I look between them for a low point where the slope changes direction. In the second row below, the broad red patch in the depth view breaks into several crossing lines in the final column.

[![Four contacts compared across color, normals, depth, directional response and valley traces](docs/figures/wrinkle-grid.png)](docs/figures/wrinkle-grid.png)

*Read each row from left to right. The orange traces mark possible wrinkles. Depth colors are relative.*

[Compare the edge detectors](docs/technical-guide.md#4-find-wrinkle-candidates)

## Where two impressions meet

I compare each patch with up to eight neighbors. The software looks for distinctive bends and crossings in the color image, surface directions and relative depth. A promising match should carry several details across the same seam.

[![A proposed alignment of two captures with a highlighted intersection](docs/figures/candidate-pair.png)](docs/figures/candidate-pair.png)

*The colored lines connect similar features. The yellow region shows a proposed 48.8% overlap for this pair.*

Only the surface directions supported this match. Across 166 neighbor comparisons, the software found too little evidence to shift any tiles. It kept the recorded grid positions. Some ridges in the terrain mark the boundary between two presses.

[![A three by three neighborhood, an assembled panorama and the surface mesh](docs/figures/stitch-detail.png)](docs/figures/stitch-detail.png)

*Nine individual contacts, their placement in the panorama and the resulting surface.*

[Inspect the match](docs/technical-guide.md#5-match-neighbors-and-inspect-the-seams) · [Compare the panoramas](docs/collection-reconstruction.md#registration-and-reconstruction)

## Walking on the scan

I blend the edges of neighboring patches and let unmeasured areas taper toward a plane. I export the surface as a GLB file and open it in Three.js. Double-click a ridge to land, drag to look around, use WASD to walk and press Esc to pull back. Try following a crease until it meets the edge of a capture.

From above, I can see the grid of individual touches. From the ground, I have to decide whether the ridge in front of me belongs to my skin or to the way I touched it.

[![Six stages from touch to terrain](docs/figures/pipeline.png)](docs/figures/pipeline.png)

*One impression, directional texture, traced creases, a depth mosaic and two views of the surface.*

## Inside the application

[**Windows guide with 28 screenshots**](docs/window-guide.md) · [Technical guide and state diagram](docs/technical-guide.md) · [Capture reference](docs/windows-reference.md) · [Stitching and outputs](docs/collection-reconstruction.md) · [Overlap inspector](docs/wrinkle-overlap.md)

[![ArtFrame capture, wrinkle alignment and Touch Library workflows](docs/windows/workflows.png)](docs/window-guide.md)

## Try the pipeline without a sensor

Use Windows and Python 3.10 or later. Run these commands in PowerShell from the cloned repository.

```powershell
python -m venv .venv
.\.venv\Scripts\python.exe -m pip install -e ".[dev,touch-library]"
.\.venv\Scripts\python.exe -m examples.demo
.\.venv\Scripts\python.exe -m http.server 5187 --bind 127.0.0.1 --directory hand-landscape
```

1. Open [the local viewer](http://127.0.0.1:5187/). Choose **Upload mesh** and select `outputs/demo/mesh/surface-upload.glb`.
2. Check **Z up** and set **Height exaggeration** to **1×**. Double-click the surface to land there. Drag to look around, use **WASD** to move, **Space** to jump and **Esc** to orbit.
3. Run `python -m examples.demo` again with the same virtual environment. The second run should reuse all four cells. The demo generates a mathematical crease and exercises the incremental exporter. It skips the sensor, physical motion and camera calibration.

## Record a collection

| What you want to do | Windows entry point | What it controls |
| --- | --- | --- |
| Hold the sensor or position it with an external Rotrics DexArm controller | `Manual Grid Capture.cmd` | GelSight, optional Morph and a manually selected grid index. Arm coordinates are nominal. |
| Position the sensor on a Bantam Tools ArtFrame | `.\launch.ps1 -MotionOnly` | ArtFrame serial jogs and grid routes. Capture uses **Enter**. A planned height is a position target. |
| Rehearse force-based contact and release | `.\launch.ps1` | The separate scan workstation starts in simulation. See [hardware setup](docs/scan-workflow.md) before physical operation. |
| Inspect fine lines while touching the gel | **Wrinkles** in the grid window | A small preview shares the live stream. Full-resolution maps are computed on save. |

Start with manual capture. Create a **New collection**, hold the gel clear, click **Calibrate untouched gel** and wait for **Blank saved**. Choose the cell, establish contact, press **Enter** and wait for the saved message. Release the contact before moving. Enable **Update mesh after each capture** or click **Update changed mesh cells** when ready.

**Open the latest mesh** from `captures/projects/<collection>/incremental/<source>/surface-upload.glb`. For manual work the source is `manual`. Each successful change replaces this self-contained file. Select it again in the viewer to refresh the scene. **Reconstruct collection** instead produces a separate, globally aligned `stitched-tactile.glb` in a new reconstruction folder.

## Explore the methods

| Question | Guide |
| --- | --- |
| What changes between a handheld capture and a machine-positioned one? | [Feature map, coordinate system and capture states](docs/technical-guide.md) |
| How can I measure the additional load through the support? | [Morph setup and force qualification](docs/morph-windows.md) |
| How do I turn a reference mesh into a proposed route? | [Model registration and height plans](docs/model-grid.md) |
| How do I inspect whether the same crease appears in two tiles? | [Wrinkle matching](docs/wrinkle-overlap.md) and [RGB feature controls](docs/rgb-feature-lab.md) |
| How do I compare the CNN and edge traces, process video or reconstruct a whole collection? | [Offline reconstruction](docs/collection-reconstruction.md) |
| How do I retrieve similar touches and draw strength contours? | [Local touch library and SVG exports](docs/touch-library.md) |

The grid remote and the force-feedback workstation have different capture formats. Use the **grid remote** for the GLB workflow shown here. Depth is relative. Enlarging a surface changes its display scale. Gap filling, simulated pores and amplified height are visual interpretations. Hardware stopping accuracy has not been validated for human contact. Use handheld capture for skin and inanimate fixtures for machine commissioning.

## Project scope and license

This repository contains the Windows acquisition and reconstruction source, an upload-based Three.js viewer, tests, and selected Unity and Unreal research source. The engine examples require additional assets and setup. The figures use selected outputs from a real GelSight session. The raw scan archive, calibration profiles, recordings, executable builds and optional TouchNet weights are excluded. The [original workstation repository](https://github.com/JeffreyYijiWang/real_time_bantum_gel_sight) remains available separately.

Distributed under [GPL-3.0-or-later](LICENSE). See [third-party notices](THIRD_PARTY_NOTICES.md) for the GelSight viewer and models, Sensel decoder, Qt and Three.js.
