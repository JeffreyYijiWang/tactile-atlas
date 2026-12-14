# From a contact patch to a walkable mesh

[Overview](../README.md) · [Open the image sequence at full size](figures/pipeline.png) · [Output catalogue](collection-reconstruction.md)

The performance starts before the shutter. A hand meets the gel, pressure builds, the operator decides when to record, and the sensor lifts away. The pauses and changes of pressure influence which lines appear in each impression. The software preserves a series of individual contacts so a continuous-looking landscape can be checked against those separate moments.

[![Contact, Gabor response, candidate traces, relative-depth mosaic, oblique mesh and walking perspective](figures/pipeline.png)](figures/pipeline.png)

## Capture and reconstruction states

This diagram follows the **grid remote**. The upper path concerns one physical impression. Once the cell is saved, the operator can prepare another contact while a separate process updates the mesh. The saved cell is the handoff between the two paths.

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Connect
    Connect --> Blank : GelSight ready
    Blank --> Ready : 50 unloaded frames
    Ready --> Contact : Select a cell and position sensor
    Contact --> Pending : Enter
    Pending --> Ready : Moved or timed out
    Pending --> Blank : Calibration invalidated
    Pending --> Saving : Fresh calibrated frame
    Saving --> Ready : Write failed, retry
    Saving --> Saved : Cell folder complete
    Saved --> Ready : Release and advance
    Saved --> Analyze : Auto update or operator request
    Analyze --> Match : RGB, normals and relative depth
    Match --> Align : Consistent matches
    Match --> Grid : Insufficient evidence
    Align --> Fuse
    Grid --> Fuse
    Fuse --> Package : Affected sections ready
    Package --> Walk : Open GLB in viewer
    Package --> Retry : Export failed
    Retry --> Analyze : Run update again
    Walk --> [*]
```

**What the diagram simplifies.** Live wrinkle detection can run before a capture. Incremental processing extracts edge evidence and registration features per cell. The full reconstruction also runs separate wrinkle analyses after alignment. The registration algorithm compares image features directly. It does not require a successful wrinkle trace to place a tile. Opening the new file in the viewer is an operator action.

## 1. Position the sensor and record the gesture

| Feature | Implementation and observable behavior | Role in the performance |
| --- | --- | --- |
| Manual grid | [Grid remote](../tactile_atlas/grid_remote.py) attaches real sensors to a virtual position. Click a cell or use 8/2/4/6. Keys 9 and 3 change the nominal Z annotation by 5 mm. | Keeps human placement, tremor and pressure variation visible while retaining an order for the photographs. |
| External Rotrics DexArm | Use the arm's own controller to position the sensor, then select the corresponding cell in manual mode. No Rotrics driver, pose synchronization or automatic trigger is present here. | Lets a second positioning system participate while keeping the operator responsible for the correspondence between arm pose and cell. |
| ArtFrame remote | [Serial transport](../tactile_atlas/motion.py) reads controller status and machine position. The remote issues one jog at a time. It requires a homed, clear travel path. The speed multiplier changes requested feeds and firmware can limit them. | Returns to known centers, allowing repeat visits to be compared with freehand placement. |
| Model route | [Model grid](../tactile_atlas/model_grid.py) deskews the long axis to Y, samples the highest projected point within each footprint and writes six views, contours and a plan. On a loaded route, 7 starts, Enter captures, + advances and 0 stops. | Makes a proposed rhythm of lift, travel, approach and pause. The operator decides when an impression is ready. |
| Live sensors and cell gallery | [Sensor window](../tactile_atlas/grid_views.py) shares RGB, normals, relative depth and optional Morph pressure. Tabs show saved cells. The head highlight and Z indicator locate the current position. [Activity messages](../tactile_atlas/grid_remote.py) go to the terminal and `logs/`. | Lets an audience see the difference between live deformation and the frame that entered the archive. |

The configured workspace spans X 0–110 mm, Y 0–225 mm and Z −0.5–60 mm. All lateral ArtFrame travel uses Z60. The default 10 × 14 mm footprint yields **11 × 16 = 176 cells**. Cell (0, 0) has center (5, 7) mm, at the lower right of the display. Positive X goes up and positive Y goes left. A full-pitch route has zero designed overlap. It cannot guarantee shared features. Verify the useful crop, orientation and spacing with a known pattern before comparing areas.

On a machine route with no model, **7** traverses at clearance. A loaded model changes that behavior to confirmed steps. In manual mode a route only changes annotations. On the remote, **0** requests jog cancellation and **5** can return to a nearby valid center following a verified stop. The separate force workstation latches its stop and requires deliberate recovery.

## 2. Separate optical and load references

The gel's colored illumination makes local deformation visible. The embedded [p5.js viewer](../vendor/gelsight/gelsight_p5/) reconstructs live frames. Its blank is an unloaded average. In the grid session, changing the processing settings can invalidate calibration. Save a new blank with the face clear. A dark line already present on the blank could be fixed gel texture.

The [Sensel Morph reader](../tactile_atlas/morph.py) provides an optional 185 × 105 map of load underneath the supported object. With all support passing through the pad, the nominal additional vertical force in newtons is `(current total − object-only total) × 0.00980665` for gram-equivalent readings. The pad sees redistribution across the support. It cannot locate pressure on the gel face from those readings alone. A fixed-pattern correction, a temporary tare and a measured force qualification serve different purposes. See [Morph setup](morph-windows.md).

**Force feedback is a separate application path.** In [Engine](../tactile_atlas/engine.py), calibrated force feedback can come from a qualified Morph or a separately trained image-force model. The operator establishes the blank, tares the stationary object if using the Morph, registers the pad and verifies the setup. Each bounded descent waits for fresh feedback. Three in-band observations allow a target capture. Reaching the floor below target records `floor_without_target`. Excessive force or stale data interrupts the search. A successful save is followed by retraction. This path writes `measurement.npz` and `metadata.json`. The grid workflow below reads `geometry.npz` and `capture.json`. A grid **Enter** capture does not automatically assert a particular applied load.

## 3. Freeze a cell, then compute its geometry

The [capture handler](../tactile_atlas/grid_remote.py) checks the selected center within 0.05 mm and requires an idle controller in hardware mode. It requests a newer calibrated frame, cancels if the position or sensor revision changes, and times out after 15 seconds. Manual placement cannot be checked physically. The operator must hold the sensor still. [Native acquisition](../tactile_atlas/native_gel.py) writes a temporary folder before making a completed capture visible.

| Artifact in a timestamped cell folder | What it preserves |
| --- | --- |
| `rgb.png` and `untouched.png` | Delivered camera image and paired optical reference at matching resolution. |
| `capture.json` | Cell indices, position, acquisition mode, frame identity, ROI and delivered dimensions. Manual coordinates carry `position_measured: false`. |
| `geometry.npz` | Floating-point relative depth, unit normals and the untouched RGB array. Use these numbers for reconstruction. |
| `depth.png` and `normals.png` | A percentile-scaled color preview and encoded XYZ directions. Preview color varies between frames. |
| `mesh-native.ply` and `mesh.json` | An open surface with one vertex per retained native crop sample. |
| `maps-3000x2000/` | A 16-bit height texture, a tangent-space normal texture and decoding information. |

The native Mini model evaluates contact and blank separately. Subtracting the predicted slopes suppresses static bias. The unit normal is the normalized vector `(−gx, −gy, 1)`. A regularized Poisson solve finds a height field whose differences follow those slopes. Lambda controls regularization, while preview smoothing acts across frames. The native result preserves the delivered dimensions. Cell processing uses the central 80% along each axis when the saved crop specifies it.

## 4. Find wrinkle candidates

[![Four contacts from the same scan, each shown as RGB, surface normals, relative depth, Gabor response and a valley overlay](figures/wrinkle-grid.png)](figures/wrinkle-grid.png)

Read across a row to follow the same contact. The grayscale Gabor response emphasizes oriented texture. The orange overlay comes from the separate saved-depth valley detector. In cell (5, 10), the broad red area in the depth view contains several smaller creases. The color scale is relative to each tile. The archive used for these illustrations has 320 × 240 working images and no matched blank, so fixed gel marks can remain.

[![Three rows of adaptive Canny edge masks from color, relative depth and normals alongside the retained valley centerlines](figures/edge-comparison.png)](figures/edge-comparison.png)

The second grid runs the current [multichannel detector](../tactile_atlas/wrinkle_edges.py) on three of those archived cells. The first three columns show the raw edge evidence. The last shows the centerlines retained at 65% edge threshold, 60% prominence and 0.15 mm nominal minimum extent. The broad noisy field in the lower-left panel illustrates why the detector checks both flanks before retaining a line.

1. **Remove broad variations.** [The edge detector](../tactile_atlas/wrinkle_edges.py) subtracts a paired blank where available and compares fine and broad smoothing scales. A wide illumination gradient should contribute less than a narrow crease.
2. **Find boundaries.** Adaptive Canny thresholds operate on color changes, relative height and signed slopes recovered from the normals. Strong boundaries seed weaker connected edges. One groove may produce two edges.
3. **Find the center.** Local curvature estimates the direction across the groove. The center should sit below both flanks, with slopes turning across it. Nearby normal and depth evidence support the candidate. Strong prominence can compensate for weak RGB contrast.
4. **Clean and review.** Thin the candidate region to a line and reject short components. The [live window](../tactile_atlas/wrinkle_live.py) uses at most 320 × 240 and five previews per second. Lower edge, prominence or extent settings admit fainter or shorter marks and more noise. The [offline matrix](../tactile_atlas/wrinkle_matrix.py) adds neighborhood checks to help identify repeated sensor patterns.

The optional [GS Mini TouchNet path](../tactile_atlas/touchnet.py) uses the contact-minus-blank RGB channels and two image coordinates to predict two slopes. Integration and downstream analysis produce height and candidate traces. The CNN itself does not label a pixel as a wrinkle. The [experimental edge-input route](../tactile_atlas/edge_touchnet.py) substitutes three edge channels. Compare it separately because its input differs from training. The archive includes the Mini geometry weights. Obtain the optional TouchNet checkpoint separately using the [conversion instructions](collection-reconstruction.md).

## 5. Match neighbors and inspect the seams

[![Correspondence lines on normal residuals for cells (5, 10) and (6, 10), with the proposed common area highlighted in yellow](figures/candidate-pair.png)](figures/candidate-pair.png)

The [overlap study](../tactile_atlas/overlap_study.py) proposed a **48.8% shared area** for this pair. Each colored line connects corresponding locations in the two normal maps after subtraction of the collection background. The right panel projects one tile onto the other and marks the proposed intersection in yellow. Only the residual normal channel supported this fit. It remained a candidate and did not change the exported mesh.

[Registration](../tactile_atlas/reconstruct.py) checks up to eight neighbors in a 3 × 3 window, including diagonals. It enhances local contrast, computes SIFT descriptors on RGB luminance, directional normal shading and numeric depth, then compares each channel separately. A reciprocal nearest-neighbor ratio below 0.75 rejects ambiguous descriptors. Tentative displacements must agree with the expected grid pitch within 22% per axis.

An accepted channel needs at least five distinct inlier locations, at least 55% consensus among plausible vectors and spatial spread. Accepted channel shifts must agree within 2.5 panorama pixels. If those checks fail, the tile retains its positional constraint. A continuous surface can therefore contain seams with no verified feature match.

The [overlap inspector](../tactile_atlas/overlap_viewer.py) lets the operator inspect matched points and transformed images. The [wrinkle study](wrinkle-overlap.md) can propose rotations and translations across a wider set of pairs. The [layer editor](../tactile_atlas/alignment_editor.py) supports drag, rotation, opacity and per-layer thresholds. Those exploratory layouts remain separate from the automatic translation solve.

**Read the graph correctly.** If 18 out of 20 captured cells have at least one accepted connection, graph coverage is 90%. That says nothing about the percentage of shared pixels in any pair. Nine disconnected pairs and two isolated cells also give 90% coverage. Inspect component count, match distribution and competing alignments alongside coverage. A common crease that continues across the seam is more persuasive than a cluster of points on a single repeated spot.

### Inspect a real collection

Run this against a completed **full reconstruction** in a new output folder. The example paths assume a reconstruction named `run-01`. Substitute your own folder name.

```powershell
.\.venv\Scripts\python.exe -m tactile_atlas.overlap_study captures/reconstructions/run-01 outputs/overlap-01
```

Open `outputs/overlap-01/index.html` and inspect a pair. Look for points on the same bend or fork in each image. Compare the nominal grid with the proposed assembly. A mark that stays at exactly the same camera pixel across contacts may belong to the sensor. Separate provisional links from supported links in `report.json`. To try other thresholds, open **RGB Feature Lab** and choose that overlap folder. The [method notes](overlap-research.html) describe how this exploratory study differs from the main mesh registration.

## 6. Build the surface and make it walkable

[![A three by three selection of RGB tiles, the same region in the panorama and the larger reconstructed mesh](figures/stitch-detail.png)](figures/stitch-detail.png)

The left grid spans X indices 6 to 4 from top to bottom and Y indices 11 to 9 from left to right. The center shows their actual placement in the RGB panorama. The right panel pulls back to the larger surface. [Compare all 96 cells across four modalities](collection-reconstruction.md#registration-and-reconstruction).

[![Two projections of the same GLB, first looking across the grid and then from near its surface](figures/mesh-views.png)](figures/mesh-views.png)

These offline renders use the 792,000 triangles of the saved `stitched-tactile.glb`. Both exaggerate vertical relief 16× for visibility. The left uses the embedded sensor texture. The right uses a warm material and a low camera. A tile seam or broad contact deformation can become a ridge at this scale.

| Path | Placement and geometry | File to open |
| --- | --- | --- |
| [Incremental update](../tactile_atlas/incremental.py) | Hash the newest capture per cell. Reuse unchanged fields, freeze previous positions, test affected neighbor pairs and rebuild only intersecting sections with a transition margin. | `incremental/<source>/surface-upload.glb` |
| [Full reconstruction](../tactile_atlas/reconstruct.py) | Archive captures, solve all accepted translations jointly with position priors, blend overlaps, export coverage and run offline analyses. | `reconstructions/<run>/stitched-tactile.glb` |
| [Native mesh](../tactile_atlas/mesh_export.py) | Preserve a single tile's full retained samples for inspection in a PLY-capable editor. | `mesh-native.ply` |
| [Registered scan](../tactile_atlas/scan_texture.py) | Project source UV color from a registered model, or combine its coarse height with tactile relief. | `hand-on-scan-height.glb` or `original-scan-tactile-normal.glb` |

Both reconstruction paths fuse the relative depth field with slopes from the normals. The height anchor limits drift, and adjacent differences preserve local relief. At 12 panorama pixels/mm a nominal tile is 168 × 120 samples. A Gaussian transition fades missing areas toward a flat plane. Consult `coverage.png` on the full path to see where observations exist. The illustrative vertical conversion is 14/320 mm per solver unit. A known height reference is needed for a physical scale.

The [GLB packer](../tactile_atlas/glb_bundle.py) streams cached binary sections and embedded textures into a temporary file, then replaces the upload file. Packaging a changed scene copies the full bundle. The expensive image analysis remains local. If nothing changed, the current bundle is reused. A missing GLB can be recreated from the cache.

The [Three.js viewer](../hand-landscape/landscape.js) rotates a Z-up surface into a Y-up scene and fits it to the display world. Downward raycasts place the camera above the rendered triangles. A normal texture changes shading while the triangle heights determine walking and silhouette. Flipping the surface exposes its reverse. A single top scan contains no evidence of the opposite side of the hand. Increasing world scale, adding pores or varying the backlight changes the experience without measuring additional skin detail.

## Other ways to perform the archive

- **Continuous gesture.** [Video capture](../tactile_atlas/video_recorder.py) saves the blank, timing and a lossless recording. FFmpeg generates a 30 fps timeline. [Row capture](../tactile_atlas/row_video.py) stores directed passes and extracts at 24 fps. Repeated timeline frames can represent a single exposure. Optional GelSLAM replay requires an external installation and calibration.
- **Draw a touch.** The [local library](touch-library.md) searches texture descriptors by cosine distance, displays a t-SNE map, and traces equal-strength contours as SVG. The contours describe the image response. Sending paths to a physical plotter is a separate step.
- **Study the surface material.** [RGB Feature Lab](rgb-feature-lab.md) exposes contrast, matching thresholds and alternative texture views. The [Unity](../unity-hand-landscape/Assets/Scripts/) and [Unreal](../unreal-skin-corridor/Source/) references show locomotion and shading experiments. They are selected source files, with personal scene assets, engine caches and builds omitted. The Three.js viewer is the portable route in this repository.

## Repeatable comparison

For a human-versus-machine study, use the same **inanimate textured reference** for both positioning methods. Keep the same gel, lighting, crop and nominal pitch. Save the blank for each session. Record load separately if it is part of the comparison. Repeat a few cells, inspect differences in orientation and feature coverage, and retain rejected pairs. Compare movement and load variability separately from the number of detected lines. An increase in detected lines can also result from changes in pressure, registration or thresholds.
