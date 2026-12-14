"""Create four artificial tactile tiles, then run the real incremental exporter."""
import json
from pathlib import Path

import cv2
import numpy as np

from tactile_atlas.incremental import update


def main():
    base = Path("outputs/demo")
    source = base / "synthetic"
    for i in range(2):
        for j in range(2):
            folder = source / f"sample-{i}-{j}"
            folder.mkdir(parents=True, exist_ok=True)
            y, x = np.indices((240, 320), dtype=np.float32)
            x += (1-j)*320
            y += (1-i)*240
            # Sample one continuous field so a crease crosses tile boundaries.
            v = y - 42*np.sin(x/105) - 16*np.sin(x/43)
            depth = 2*np.cos(v/19) - 8*np.exp(-((v-235)/7)**2) + .3*np.sin(.15*x+.08*y)
            dy, dx = np.gradient(depth)
            normals = np.dstack((-dx, -dy, np.ones_like(dx)))
            normals /= np.linalg.norm(normals, axis=2, keepdims=True)
            rgb = np.clip([174, 114, 90] + normals * [57, 70, 23] + depth[..., None]*3,
                          0, 255).astype(np.uint8)
            if not cv2.imwrite(str(folder/'rgb.png'), rgb[:, :, ::-1]):
                raise OSError('Could not save the synthetic tile')
            np.savez_compressed(folder/'geometry.npz', depth=depth, normals=normals)
            record = dict(cell=[i, j], position=[5+10*i, 7+14*j, 60],
                          acquisition_mode='synthetic', position_measured=False)
            (folder/'capture.json').write_text(json.dumps(record), encoding='utf8')
    report = update(source, base/'mesh')
    print(f"{report['total_cells']} synthetic cells, {len(report['processed_cells'])} processed, "
          f"{len(report['mesh_chunks_rebuilt'])} sections rebuilt")
    print((base/'mesh'/report['upload_mesh']).resolve())


if __name__ == '__main__':
    main()
