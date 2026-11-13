"""Check native small-wheel vertices against the rear donor cylinder barrel.

This is a deliberately narrow penetration test: cylinder is the actual
procedural barrel's radius, axis and length in MeyerDraftBuilder, placed at
the 0.70 candidate piston height. It does not cover cover flanges, chests,
native front cylinder, rods, pipework or articulation. Positive vertex counts
show a candidate interference; zero is not a comprehensive clearance proof.
"""
import argparse
import hashlib
import json
import math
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
    scale = datum(candidate, 'DriverScale')
    radius = datum(plan, 'DriverRadius') * scale
    pitch = datum(plan, 'AxlePitch') * scale
    cylinder_z = datum(plan, 'CylinderZ')
    fixture = Path(args.native)
    data = json.loads(fixture.read_text())
    wheel = next(m for m in data['meshes'] if m['name'] == 's060_Wheels_02')
    vertices = np.array([[v[k] for k in 'xyz'] for v in wheel['vertices']])
    if len(vertices) <= 1000:
        raise ValueError('Expected native S060 coupling-only driver')
    reports = {}
    for shift in (0, datum(candidate, 'CylinderShiftZ')):
        report = []
        for axle in (-1, 0, 1):
            for side in (-1, 1):
                worst = (0, None)
                for step in range(128):
                    pts = vertices @ rotation(0, step * 360 / 128).T
                    pts[:, 0] *= side
                    pts *= np.array([1, scale, scale])
                    pts += np.array([0, radius, axle * pitch])
                    # The donor's LP barrel is a cylinder along z, at x=+/-1.075,
                    # radius .337 and length .60. Exclude its end/side boundary.
                    inside = ((pts[:, 0] - side * 1.075) ** 2 + (pts[:, 1] - radius) ** 2 < (.337 - .001) ** 2) & (np.abs(pts[:, 2] - cylinder_z - shift) < .299)
                    count = int(np.count_nonzero(inside))
                    if count > worst[0]:
                        worst = (count, step / 128)
                report.append({'axle': axle, 'side': side, 'maximum_interior_vertices': worst[0], 'phase_turns': worst[1]})
        reports[str(shift)] = {'results': report, 'any_penetration': any(item['maximum_interior_vertices'] > 0 for item in report)}
    result = {'native_fixture_sha256': hashlib.sha256(fixture.read_bytes()).hexdigest(),
              'driver_scale': scale, 'rear_cylinder_barrel_radius_m': .337,
              'rear_cylinder_centre_z_m': cylinder_z, 'samples_per_axle_side': 128,
              'cylinder_shift_candidates_m': reports,
              'limits': 'Specific native wheel vertices against the model LP cylinder barrel only; no triangle intersection or other parts.',
              'game_executed': False}
    out = Path(args.output)
    out.parent.mkdir(parents=True, exist_ok=True)
    out.write_text(json.dumps(result, indent=2) + '\n')
    print(json.dumps(result, indent=2))


if __name__ == '__main__':
    main()
