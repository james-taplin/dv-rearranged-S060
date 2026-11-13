"""Probe native S060 rear-wheel clearance for candidate 0-6+6-0 bogies.

Development tool only: reports wheel/beam separation, never changes the mod.
It uses the same mesh fixture, operating sweep and beam band as the 0.23.2
rear-wheel fit audit. A passing result is not a complete collision assessment.
"""
import argparse
import hashlib
import itertools
import json
import math
from pathlib import Path
import re

import numpy as np


def rotation(axis, degrees):
    angle = math.radians(degrees)
    c, s = math.cos(angle), math.sin(angle)
    return (np.array([[1, 0, 0], [0, c, -s], [0, s, c]]),
            np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]]),
            np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]]))[axis]


def datum(source, name):
    match = re.search(r'\b' + name + r'\s*=\s*([-.\d]+)f?\b', source)
    if not match:
        raise ValueError('Missing datum: ' + name)
    return float(match[1])


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--native', required=True)
    parser.add_argument('--output', required=True)
    args = parser.parse_args()
    repo = Path(__file__).resolve().parents[2]
    plan = (repo / 'Meyer/Authoring/MeyerPlan.cs').read_text()
    body = (repo / 'RearrangedS060/S060MeyerBodywork.cs').read_text()
    layout = (repo / 'RearrangedS060/S060MeyerLayout.cs').read_text()
    pitch = datum(plan, 'AxlePitch')
    radius = datum(plan, 'DriverRadius')
    pivot = datum(plan, 'RearCentre')
    beam = datum(body, 'BeamFront')
    offset = datum(layout, 'RearVisualOffsetZ')
    fixture = Path(args.native)
    meshes = json.loads(fixture.read_text())['meshes']
    mesh = next(m for m in meshes if m['name'] == 's060_Wheels_01')
    vertices = np.array([[v[k] for k in 'xyz'] for v in mesh['vertices']])
    if len(vertices) <= 1000:
        raise ValueError('Expected exported native wheel mesh')

    # Baseline plus two possible three-axle envelopes. The third retains the
    # previous extreme rear axle by moving the proposed wheel group forward;
    # it is not a proposed final mechanical layout.
    candidates = [
        ('baseline_0232', -pitch / 2 + offset),
        ('original_layout_three_axles_centred', -pitch),
        ('three_axles_group_shifted_forward', -pitch / 2),
    ]
    results = {name: {'minimum_gap_m': math.inf, 'worst_pose': None} for name, _ in candidates}
    count = 0
    for yaw, pitch_angle, roll, side, turns, dy in itertools.product(
            (-6, 0, 6), (-1, 0, 1), (-1, 0, 1), (-1, 1), range(129), (-.02, .02)):
        wheel = vertices @ rotation(0, turns * 360 / 128).T
        wheel[:, 0] *= side
        orient = rotation(1, yaw) @ rotation(0, pitch_angle) @ rotation(2, roll)
        for name, axle_z in candidates:
            points = (wheel + np.array([0, radius, axle_z])) @ orient.T
            points += np.array([0, dy, pivot])
            band = points[(points[:, 1] >= .898) & (points[:, 1] <= 1.252)
                          & (np.abs(points[:, 0]) <= 1.252)]
            if not len(band):
                raise ValueError('No wheel vertices intersect the sampled beam-height band')
            gap = float(band[:, 2].min()) - .02 - beam
            if gap < results[name]['minimum_gap_m']:
                results[name] = {'minimum_gap_m': gap, 'worst_pose': {
                    'yaw': yaw, 'pitch': pitch_angle, 'roll': roll, 'side': side,
                    'turns': turns / 128, 'vertical_m': dy, 'longitudinal_m': -.02}}
        count += 1
    for result in results.values():
        result['passes_15mm_target'] = result['minimum_gap_m'] >= .015
    result = {
        'native_fixture_sha256': hashlib.sha256(fixture.read_bytes()).hexdigest(),
        'rear_pivot_m': pivot, 'wheel_pitch_m': pitch, 'beam_front_m': beam,
        'tested_poses_per_candidate': count, 'results': results,
        'scope': 'Rearmost native driver against R2 rigid rear beam band only; '
                 'not a complete contact, axle spacing, coupling rod, cylinder, '
                 'front unit, track, physics, or gameplay validation.',
        'game_executed': False,
    }
    output = Path(args.output)
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text(json.dumps(result, indent=2) + '\n')
    print(json.dumps(result, indent=2))


if __name__ == '__main__':
    main()
