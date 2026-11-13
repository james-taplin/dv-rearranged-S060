"""Screen native S060 body vertices against the moved rear LP barrel.

This uses the unmodified native body fixture, so contacts in regions removed
by runtime mesh splitting must be classified before treating them as live.
The LP barrel model matches the donor authoring recipe. This is not a full
triangle-intersection or front native-cylinder test.
"""
import argparse
import hashlib
import json
from pathlib import Path
import runpy

import numpy as np


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--native', required=True)
    parser.add_argument('--output', required=True)
    args = parser.parse_args()
    here = Path(__file__).resolve().parent
    repo = here.parents[1]
    helpers = runpy.run_path(str(here / 'Probe.SixCoupledRear.py'))
    rotation, datum = helpers['rotation'], helpers['datum']
    plan = (repo / 'Meyer/Authoring/MeyerPlan.cs').read_text()
    candidate = (repo / 'RearrangedS060/S060Meyer0660Plan.cs').read_text()
    radius = datum(plan, 'DriverRadius') * datum(candidate, 'DriverScale')
    pivot = datum(plan, 'RearCentre')
    cylinder_z = datum(plan, 'CylinderZ') + datum(candidate, 'CylinderShiftZ')
    fixture = Path(args.native)
    meshes = json.loads(fixture.read_text())['meshes']
    body = next(m for m in meshes if m['name'] == 's060_body')
    vertices = np.array([[v[k] for k in 'xyz'] for v in body['vertices']])
    used = np.unique(np.asarray(body['triangles'], dtype=int))
    vertices = vertices[used]
    hits = []
    for yaw in (-6, 0, 6):
        # Inverse of frame's pure yaw around its body-space pivot.
        local = (vertices - np.array([0, 0, pivot])) @ rotation(1, yaw)
        for side in (-1, 1):
            inside = ((local[:, 0] - side * 1.075) ** 2 + (local[:, 1] - radius) ** 2 < (.337 - .001) ** 2) & (np.abs(local[:, 2] - cylinder_z) < .299)
            selected = vertices[inside]
            hits.append({'yaw': yaw, 'side': side, 'interior_vertices': int(len(selected)),
                         'sample_body_coordinates_m': selected[:5].tolist()})
    result = {'native_fixture_sha256': hashlib.sha256(fixture.read_bytes()).hexdigest(),
              'cylinder_z_on_rear_frame_m': cylinder_z, 'results': hits,
              'limits': 'Actual referenced native body vertices versus rear LP barrel volume; '
                        'runtime split/mask classification, triangles, front cylinder, '
                        'pitch/roll, pipes and all other components not checked.',
              'game_executed': False}
    output = Path(args.output)
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text(json.dumps(result, indent=2) + '\n')
    print(json.dumps(result, indent=2))


if __name__ == '__main__':
    main()
