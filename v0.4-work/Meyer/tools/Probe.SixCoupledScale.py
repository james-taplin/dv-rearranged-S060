"""Survey scaled native rear drivers against the existing R2 beam band.

The wheel mesh is scaled only radially (Y/Z), not along its axle (X). The
three axle stations are -pitch, 0, +pitch with pitch proportional to scale.
This is a conservative beam clearance screen, not a full locomotive fit.
"""
import argparse
import hashlib
import itertools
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
    body = (repo / 'RearrangedS060/S060MeyerBodywork.cs').read_text()
    native_pitch = datum(plan, 'AxlePitch')
    radius = datum(plan, 'DriverRadius')
    pivot = datum(plan, 'RearCentre')
    beam = datum(body, 'BeamFront')
    fixture = Path(args.native)
    meshes = json.loads(fixture.read_text())['meshes']
    mesh = next(m for m in meshes if m['name'] == 's060_Wheels_01')
    vertices = np.array([[v[k] for k in 'xyz'] for v in mesh['vertices']])
    if len(vertices) <= 1000:
        raise ValueError('Expected exported native wheel mesh')

    scales = [1.0, .9, .8, .75, .70, .65, .60, .55]
    results = {scale: {'minimum_gap_m': math.inf, 'worst_pose': None,
                       'poses_with_vertices_in_beam_band': 0} for scale in scales}
    count = 0
    for yaw, pitch, roll, side, turns, dy in itertools.product(
            (-6, 0, 6), (-1, 0, 1), (-1, 0, 1), (-1, 1), range(129), (-.02, .02)):
        wheel = vertices @ rotation(0, turns * 360 / 128).T
        wheel[:, 0] *= side
        orient = rotation(1, yaw) @ rotation(0, pitch) @ rotation(2, roll)
        for scale in scales:
            scaled = wheel * np.array([1, scale, scale])
            points = (scaled + np.array([0, radius * scale, -native_pitch * scale])) @ orient.T
            points += np.array([0, dy, pivot])
            band = points[(points[:, 1] >= .898) & (points[:, 1] <= 1.252)
                          & (np.abs(points[:, 0]) <= 1.252)]
            if not len(band):
                continue
            result = results[scale]
            result['poses_with_vertices_in_beam_band'] += 1
            gap = float(band[:, 2].min()) - .02 - beam
            if gap < result['minimum_gap_m']:
                result['minimum_gap_m'] = gap
                result['worst_pose'] = {'yaw': yaw, 'pitch': pitch, 'roll': roll,
                                        'side': side, 'turns': turns / 128,
                                        'vertical_m': dy, 'longitudinal_m': -.02}
        count += 1
    for scale, result in results.items():
        if math.isinf(result['minimum_gap_m']):
            result['minimum_gap_m'] = None
            result['passes_15mm_longitudinal_target'] = None
        else:
            result['passes_15mm_longitudinal_target'] = result['minimum_gap_m'] >= .015
        result['driver_diameter_m'] = 2 * radius * scale
        result['axle_pitch_m'] = native_pitch * scale
        result['axle_local_z_m'] = [-native_pitch * scale, 0, native_pitch * scale]
    result = {'native_fixture_sha256': hashlib.sha256(fixture.read_bytes()).hexdigest(),
              'rear_pivot_m': pivot, 'beam_front_m': beam,
              'scaling': 'radial Y/Z only; original lateral X and track gauge retained',
              'poses_per_candidate': count, 'results': results,
              'limits': 'Rear-most wheel versus rigid beam height/width band only; '
                        'no full triangle collision, other wheels, front unit, rods, '
                        'cylinders, pipes, running gear, track physics or gameplay.',
              'game_executed': False}
    output = Path(args.output)
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text(json.dumps(result, indent=2, allow_nan=False) + '\n')
    print(json.dumps(result, indent=2, allow_nan=False))


if __name__ == '__main__':
    main()
