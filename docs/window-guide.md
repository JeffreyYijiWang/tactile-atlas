# ArtFrame window guide

[![Three routes through the desktop tools. Choose a grid cell, check contact and review maps. Inspect a pair, align creases and check edges. Find similar touches, explore the map and export contours.](windows/workflows.png)](windows/workflows.png)

[Workstation](#workstation) · [Grid](#grid) · [Collections](#collections) · [Live sensors](#live-sensors) · [Cell captures](#cell-captures) · [Wrinkles](#wrinkles) · [Alignment](#alignment) · [Mesh export](#mesh-export) · [Recording](#recording) · [Touch Library](#touch-library)

**Choose your starting point.** The [original ArtFrame project](https://github.com/JeffreyYijiWang/real_time_bantum_gel_sight) includes the force workstation. For the grid and companion windows, use the [full Tactile Atlas project](https://github.com/JeffreyYijiWang/tactile-atlas). Run commands from that project's folder after installing its dependencies.

Select any screenshot to enlarge it. The workstation and motion controls show the simulator. The manual grid shows a saved height plan with device access disabled. The galleries and analysis tools use recorded GelSight data. The examples use no live pressure or physical motion.

## Workstation

Run `.\launch.ps1`. The workstation starts in **Simulator**. The four panels show the gel image, relative depth, rotatable surface and surface normals. The right side shows the current force source, position and operating state.

[![Workstation with the four GelSight views, simulated force, position and Motion / grid controls](windows/motion.png)](windows/motion.png)

**Motion / grid** controls a force-guided scan. To rehearse in the simulator, zero the untouched gel, wait for calibration, home the simulated head and select a cell. **Capture current frame** saves the current observation. **Press to target + capture** runs the contact search. **Scan all cells** repeats the search across the grid. **Esc** latches a stop in this workstation.

| Settings · travel and contact | Settings · grid footprint |
| --- | --- |
| [![Upper Settings panel with clearance, descent, target and stop limit](windows/settings.png)](windows/settings.png) | [![Lower Settings panel with timing, origin, footprint, overlap and grid counts](windows/footprint.png)](windows/footprint.png) |
| Check the Z floor, clearance, step and feeds. The target is the desired contact force. The stop limit interrupts the search. | Scroll down to set the origin, short X edge, long Y edge and overlap. Return to **Motion / grid** and apply the settings. |

| Calibration · known loads | Morph pressure · measured load |
| --- | --- |
| [![Force label, sample save button, validated model loader and output folder](windows/calibration.png)](windows/calibration.png) | [![Morph device selection, tare, qualification and pressure export with no device attached](windows/pressure.png)](windows/pressure.png) |
| **Zero untouched gel** sets the optical baseline. **Calibration** stores an independently measured load alongside an image for fitting a force model. | Connect the Morph separately. Tare the stationary object with the probe clear. The panel also saves pressure measurements and loads a measured qualification. |

### Register the sensing area

[![Lower Morph pressure panel showing the four active-area edges, margin and registration control](windows/registration.png)](windows/registration.png)

Scroll down in **Morph pressure**. The four edge values describe the active rectangle in machine coordinates. The margin keeps the cell footprint inside it. **Register edges + set first cell** updates the grid origin. The machine still needs its own homing and clearance checks. See [Morph setup](morph-windows.md) and the [scan workflow](scan-workflow.md).

## Grid

For a disconnected rehearsal, run `.\.venv\Scripts\python.exe -m tactile_atlas.grid_remote`, select **Simulator** and click **Connect all devices**. The `.\launch.ps1 -MotionOnly` shortcut can detect and connect a real adapter. The grid saves a cell when you press **Enter**. That action does not guarantee a particular force.

| ArtFrame grid · simulator | Manual grid · saved height plan |
| --- | --- |
| [![Simulator grid with a red active cell, vertical Z indicator and jog controls](windows/grid.png)](windows/grid.png) | [![Manual grid with 176 model heights and a red selected cell](windows/manual.png)](windows/manual.png) |
| The red square follows the head. Read Z on the right. The speed slider changes subsequent moves. **Load model / height plan** fills the grid with planned Z values. | Open `Manual Grid Capture.cmd` to use real sensors without an ArtFrame. Select a cell by clicking it. Z changes the annotation only. Use this mode for hand placement or an externally controlled arm. |

| Grid keys | Action |
| --- | --- |
| **8 / 2** and **4 / 6** | Move up / down and left / right. The origin is at the bottom right. X increases upward and Y increases leftward. |
| **9 / 3** | Jog Z up / down by 5 mm within bounds. |
| **7** and **+** | Start a route. With a loaded plan, confirm each advance with **+**. The motion route lifts to Z60 before travelling to the next cell. |
| **Enter** | Save the selected cell. Wait for the save message and release the contact before moving on. |
| **0** and **5** | Stop a route or jog. After an ordinary grid stop, **5** requests a move to the nearest cell. A controller fault requires separate recovery. |

### Activity terminal

[![Timestamped activity log showing a simulated snap, lift, travel, Z jog and sensor status](windows/terminal.png)](windows/terminal.png)

Open **Activity terminal** below the grid. Follow a request through its target, arrival and completion messages. The example shows a simulated lift and jog. A stale-frame warning concerns the camera feed. Check for a fresh frame before trying to save again. Reconstruction jobs report their output folder here.

## Collections

| Collection menu | Choose where the next capture goes |
| --- | --- |
| [![Collection menu with capture, reconstruction, export, alignment and recording actions](windows/collection.png)](windows/collection.png) | **New collection** starts an empty matrix. **Open collection** restores a named matrix. **Open original captures** returns to the legacy grid. The active name appears below the grid. |

| New collection | Open collection |
| --- | --- |
| [![New collection dialog with an example name](windows/new.png)](windows/new.png) | [![Open collection dialog with a saved collection selected](windows/open.png)](windows/open.png) |

**Reconstruct collection** builds panoramas and a stitched mesh from the active source. Choose a registered OBJ for scan-based outputs or cancel the OBJ picker for tactile-only processing. **Reconstruct with wrinkle CNN** also needs compatible ONNX weights. **Align cell photos** opens the editor shown [below](#alignment).

## Live sensors

[![Live sensors showing simulated RGB, relative depth, normals and an empty pressure panel](windows/sensors.png)](windows/sensors.png)

Open **Live sensors** from the grid. Choose the camera request and preview resolution. **Smoothing** blends frames over time. **Lambda** controls regularization in the depth reconstruction. Keep the gel clear, click **Calibrate untouched gel** and wait for **Blank saved**. Use **Open last saved blank** to check the reference.

Read clockwise from the upper left. RGB shows the illuminated contact, depth shows relative relief, the Morph panel shows support load when connected, and normals show local surface direction. **Calibrate Morph** loads the device calibration. **Zero current Morph load** subtracts the stationary object's baseline. The simulator leaves that panel empty.

## Cell captures

[![GelSight RGB gallery with the recorded matrix and the selected contact enlarged at right](windows/rgb.png)](windows/rgb.png)

Open **Cell captures** and select a thumbnail. The preview on the right follows the selected cell when you switch tabs. This archive contains 96 occupied cells. All three views show cell **(6, 11)**, at **X65, Y161** on this grid.

| Depth | Normals |
| --- | --- |
| [![Depth gallery with the selected cell shown as a color gradient](windows/depth.png)](windows/depth.png) | [![Normals gallery with diagonal creases visible in the same selected cell](windows/normals.png)](windows/normals.png) |
| The colors show relative relief within the capture. Avoid comparing colors as absolute millimetres across cells. | Color encodes surface direction. Look for the fine diagonal changes in the upper left of the enlarged tile. |

To copy the original maps, select the cell and choose **Collection → Export selected full-resolution RGB / depth / normals**. This older example has 320 × 240 samples. New native captures preserve the delivered camera dimensions.

## Wrinkles

[![Live wrinkles panel replaying cell 6,11 with gold edges, red candidate valleys, channel evidence, normals and depth](windows/wrinkles.png)](windows/wrinkles.png)

Open **Wrinkles** from the grid or launch `Live Wrinkles.cmd`. In this replay, gold marks edge evidence and red marks candidate valleys. The upper-right composite assigns red to RGB, green to depth and blue to normals. The bottom panels show the source geometry.

Lower **Edge threshold** to admit weaker changes. Lower **Valley prominence** to include shallower valleys. Lower **Minimum extent** to retain shorter fragments. Look for the same crease in the normals before accepting it. This fast preview uses edge filters at up to 320 × 240 and 5 fps. The optional CNN runs separately. [Compare the detectors](https://github.com/JeffreyYijiWang/tactile-atlas/blob/main/docs/technical-guide.md#4-find-wrinkle-candidates).

## Alignment

### RGB Feature Lab

Open an existing overlap study with `.\.venv\Scripts\python.exe -m tactile_atlas.feature_lab "path\to\overlap-study"`. Select a matched pair and switch **Graph placement** to compare the layouts.

| Machine XY | Candidate assembly |
| --- | --- |
| [![Feature Lab showing original positions with a selected neighboring pair and its matched points](windows/features.png)](windows/features.png) | [![Feature Lab showing shifted and rotated candidate placements for the same study](windows/assembly.png)](windows/assembly.png) |
| The top strip compares the image, contrast enhancement and edges. The middle starts at the recorded positions. | The middle applies proposed transforms. Yellow points in the lower overlay show candidate correspondences. Check whether multiple creases continue across the seam. |

The percentage below the pair describes its shared area. The linked-cell percentage counts cells with at least one candidate neighbor. A stationary mark on the gel can create a false match. [Inspect the matching method](https://github.com/JeffreyYijiWang/tactile-atlas/blob/main/docs/rgb-feature-lab.md).

### Wrinkle Alignment

| Whole collection | Selected cell |
| --- | --- |
| [![Wrinkle Alignment editor with all 96 occupied cells and a layer list](windows/alignment.png)](windows/alignment.png) | [![Zoomed view of candidate wrinkle lines over the GelSight image of cell 6,11](windows/detail.png)](windows/detail.png) |

Open `Wrinkle Alignment.cmd` and choose a reconstruction. Use **Fit layers** to see the assembly and **Zoom to cell** for fine adjustments. Drag a layer to translate it, **Shift-drag** to rotate, and lower opacity to see through it. **Save layout** preserves editable transforms. **Export composite PNG** saves a flattened image.

### TouchNet edge input

[![TouchNet edge dialog with six thresholds and a native 320 × 240 tile preview](windows/edges.png)](windows/edges.png)

Open **Fine TouchNet edge controls** in Wrinkle Alignment. Each channel has a high threshold to start an edge and a low threshold to continue it. Pick a tile column and row to inspect original pixels. Here, column 5 and row 4 start at pixel (1280, 720). The red traces are RGB edge input to the network.

This preview and Feature Lab use a second, 31-cell collection. The edge preview requires a paired untouched frame, which the older 96-cell archive lacks.

## Mesh export

[![Native mesh export window showing a completed 320 by 240 mesh with 76800 vertices and 152482 triangles](windows/mesh.png)](windows/mesh.png)

Choose the output that fits the next step.

| Goal | Control and result |
| --- | --- |
| Inspect a cell at its original sampling | `Native Mesh Export.cmd` writes a PLY surface and maps. Choose the whole sensor or the recorded contact crop. Rebuilding from RGB requires a matching blank. The example exported **76,800 vertices and 152,482 triangles**. |
| Walk on the growing collection | Enable **Update mesh after each capture** or click **Update changed mesh cells**. Load `captures/projects/<collection>/incremental/<source>/surface-upload.glb` in Three.js with Z up. Reload after an update. |
| Compare globally aligned panoramas | Run **Collection → Reconstruct collection**. Open the new folder listed in the terminal for `stitched-tactile.glb` and the [panorama images](https://github.com/JeffreyYijiWang/tactile-atlas/blob/main/docs/collection-reconstruction.md#registration-and-reconstruction). |

## Recording

| GelSight Video Recorder | GelSight Row Video Recorder |
| --- | --- |
| [![Video recorder with calibration, GelSLAM configuration, start and stop controls](windows/video.png)](windows/video.png) | [![Row recorder with record, confirm, discard and post-process controls](windows/rows.png)](windows/rows.png) |
| Open from **Collection** or `GelSight Video Recorder.cmd`. Calibrate in Live sensors. **Start recording** begins one take. **Stop and process** starts offline frame and map processing. | Open `GelSight Row Video Recorder.cmd`. Record each pass in the same direction. Stop and confirm or discard it. Each confirmed row goes below the last. Columns represent time samples at 24 fps. |

Both windows are shown idle. Use the grid's shared sensor window when recording from a collection. Close the camera owner before starting a separate camera application.

## Touch Library

Open `Touch Library.cmd` for live input or run `.\.venv\Scripts\python.exe -m tactile_atlas.touch_library_app` for file import alone. This example uses an isolated local library of saved images.

| Closest images | t-SNE map |
| --- | --- |
| [![Query image at left and closest local textures ranked by distance at right](windows/closest.png)](windows/closest.png) | [![Two-dimensional t-SNE thumbnail map with the query outlined in red](windows/map.png)](windows/map.png) |
| **Import image + find similar** ranks local examples by texture distance. Smaller values mean closer matches. | The red border marks the query among similar textures. Double-click a thumbnail to make it the new query. The map does not identify body sites. |

### Printable SVG

[![Printable SVG tab with print width, contour levels and a black-on-white preview of the wrinkle contours](windows/svg.png)](windows/svg.png)

Adjust print width, strength range, contour count and minimum line length. Click **Regenerate printable SVG** and open the output folder. Lines follow wrinkle strength. The preview reports the path count and total line length for plotting. [Touch Library details](https://github.com/JeffreyYijiWang/tactile-atlas/blob/main/docs/touch-library.md).
