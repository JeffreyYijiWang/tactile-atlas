# Tactile Atlas

**Turn a series of small impressions into a landscape you can walk across.** A GelSight Mini photographs the deformation of a lit, flexible gel. Tactile Atlas records each impression in a grid, finds candidate wrinkles, estimates where neighboring captures meet and builds a textured 3D surface for Three.js.

A hand is usually the tool we use to explore a surface. Here it becomes the surface. A crease that fits beneath one fingertip becomes a path the viewer can follow. The project keeps the original images, estimated geometry and registration evidence separate so the viewer can trace that path back to its source.

[![GelSight contact, directional response, wrinkle traces, panorama detail, textured mesh and ground-level view](docs/figures/pipeline.png)](docs/figures/pipeline.png)

[Technical guide and state diagram](docs/technical-guide.md) · [Capture reference](docs/windows-reference.md) · [Stitching and outputs](docs/collection-reconstruction.md) · [Overlap inspector](docs/wrinkle-overlap.md)

[**Windows guide with 28 screenshots**](docs/window-guide.md) · [Force workstation](docs/window-guide.md#workstation) · [Grid controls](docs/window-guide.md#grid) · [Mesh export](docs/window-guide.md#mesh-export)

[![ArtFrame capture, wrinkle alignment and Touch Library workflows](docs/windows/workflows.png)](docs/window-guide.md)

## Wrinkle detection

[![Four GelSight contacts compared across RGB, surface normals, relative depth, directional filters and candidate wrinkle traces](docs/figures/wrinkle-grid.png)](docs/figures/wrinkle-grid.png)

Each row follows one contact. Compare the diagonal creases in cell (6, 11) with the crossing lines in (5, 10). Orange marks show candidate valleys. [Compare the individual edge detectors](docs/technical-guide.md#4-find-wrinkle-candidates).

## Panoramic stitching

[![Nine adjacent cells, the corresponding assembled RGB region and a view of the stitched surface](docs/figures/stitch-detail.png)](docs/figures/stitch-detail.png)

This scan combines **96 occupied cells**. The automatic matcher retained the recorded grid locations for all 166 neighbor comparisons. [Inspect a proposed overlap](docs/technical-guide.md#5-match-neighbors-and-inspect-the-seams) or [compare the four panoramas](docs/collection-reconstruction.md#registration-and-reconstruction).

[![Oblique and ground-level views of the reconstructed GelSight mesh](docs/figures/mesh-views.png)](docs/figures/mesh-views.png)

Both views use the same stitched mesh with **16× vertical exaggeration**. The ground-level view adds warm lighting. The visible peaks include contact and tile-boundary effects.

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
