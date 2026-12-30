"""Sample actual native front-cylinder/wheel triangle crossings.

Mirrors SteamNativePreview's cylinder extraction and original fitting offset,
then applies the 0.70 candidate wheel and cylinder shift. Tests non-coplanar
triangle-edge crossings, not contained shells or coplanar triangles. This is
not a complete rendering, pipe, body or articulation acceptance test.
"""
import argparse
import hashlib
import json
from pathlib import Path
import runpy

import numpy as np


def segment_hits(p, q, tri):
    direction = q - p
    e1, e2 = tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0]
    h = np.cross(direction, e2)
    det = np.einsum('ij,ij->i', e1, h)
    valid = np.abs(det) > 1e-10
    inv = np.zeros_like(det)
    inv[valid] = 1 / det[valid]
    s = p - tri[:, 0]
    u = inv * np.einsum('ij,ij->i', s, h)
    cross = np.cross(s, e1)
    v = inv * np.einsum('ij,ij->i', direction, cross)
    distance = inv * np.einsum('ij,ij->i', e2, cross)
    return valid & (u >= 0) & (v >= 0) & (u + v <= 1) & (distance >= 0) & (distance <= 1)


def crossings(a, b, details=False):
    # Chunked AABB rejection keeps actual triangle tests bounded.
    amin, amax = a.min(axis=1), a.max(axis=1)
    bmin, bmax = b.min(axis=1), b.max(axis=1)
    found = 0
    indices = []
    for start in range(0, len(a), 128):
        overlap = ((amin[start:start+128, None, :] <= bmax[None, :, :] + 1e-7) &
                   (amax[start:start+128, None, :] >= bmin[None, :, :] - 1e-7)).all(axis=2)
        left, right = np.nonzero(overlap)
        if not len(left):
            continue
        aa, bb = a[start + left], b[right]
        hit = np.zeros(len(left), dtype=bool)
        for i in range(3):
            hit |= segment_hits(aa[:, i], aa[:, (i + 1) % 3], bb)
            hit |= segment_hits(bb[:, i], bb[:, (i + 1) % 3], aa)
        found += int(hit.sum())
        if details:
            indices.extend(right[hit].tolist())
    return indices if details else found


def main():
    p = argparse.ArgumentParser()
    p.add_argument('--native', required=True)
    p.add_argument('--output', required=True)
    p.add_argument('--shift', type=float, default=None, help='Override cylinder forward shift in metres for comparison')
    p.add_argument('--keep-cylinder-height', action='store_true', help='Keep the original full-size cylinder height')
    p.add_argument('--casting-scale', type=float, default=1.0, help='Scale the native casting about its piston axis as a design study')
    args = p.parse_args()
    here = Path(__file__).resolve().parent
    repo = here.parents[1]
    h = runpy.run_path(str(here / 'Probe.SixCoupledRear.py'))
    datum, rotation = h['datum'], h['rotation']
    plan = (repo / 'Meyer/Authoring/MeyerPlan.cs').read_text()
    candidate = (repo / 'RearrangedS060/S060Meyer0660Plan.cs').read_text()
    pipes = (repo / 'RearrangedS060/S060PipeGeometry.cs').read_text()
    scale = datum(candidate, 'DriverScale')
    radius, pitch = datum(plan, 'DriverRadius'), datum(plan, 'AxlePitch')
    shift = datum(candidate, 'CylinderShiftZ') if args.shift is None else args.shift
    delta = np.array([0, 0 if args.keep_cylinder_height else radius * (scale - 1), datum(plan, 'CylinderZ') - datum(pipes, 'NativeCylinderCentreZ') + shift])
    fixture = Path(args.native)
    meshes = json.loads(fixture.read_text())['meshes']
    def mesh(name):
        m = next(m for m in meshes if m['name'] == name)
        return np.array([[p[k] for k in 'xyz'] for p in m['vertices']]), np.array(m['triangles']).reshape(-1, 3)
    body, body_idx = mesh('s060_body')
    wheel, wheel_idx = mesh('s060_Wheels_02')
    results = []
    for side in (-1, 1):
        mask = ((body[:, 0] * side >= .77) & (body[:, 0] * side <= 4) & (body[:, 1] >= 0) & (body[:, 1] <= 1.57) & (body[:, 2] >= 2.55) & (body[:, 2] <= 3.7))
        anchor = np.array([side * 1.075, radius, datum(pipes, 'NativeCylinderCentreZ')])
        cylinder = (anchor + (body - anchor) * args.casting_scale + delta)[body_idx[mask[body_idx].all(axis=1)]]
        for phase in range(16):
            w = wheel @ rotation(0, phase * 360 / 16).T
            w[:, 0] *= side
            w *= np.array([1, scale, scale])
            w += np.array([0, radius * scale, pitch * scale])
            count = crossings(w[wheel_idx], cylinder)
            results.append({'side': side, 'turns': phase / 16, 'crossing_triangle_pairs': count})
    result = {'native_fixture_sha256': hashlib.sha256(fixture.read_bytes()).hexdigest(),
              'phase_samples_per_side': 16, 'cylinder_shift_m': shift, 'keep_cylinder_height': args.keep_cylinder_height,
              'casting_scale': args.casting_scale,
              'results': results, 'any_crossings': any(r['crossing_triangle_pairs'] for r in results),
              'limits': 'Native front cylinder extraction versus leading native wheel, straight frame, 16 phases/side. '
                        'Non-coplanar surface crossings only; no containment, other wheels, body, rods, pipes, yaw, physics or gameplay.',
              'game_executed': False}
    out = Path(args.output)
    out.parent.mkdir(parents=True, exist_ok=True)
    out.write_text(json.dumps(result, indent=2) + '\n')
    print(json.dumps(result, indent=2))


if __name__ == '__main__':
    main()
