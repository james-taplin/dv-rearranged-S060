"""Sample native front casting against the native S060 body triangle shell.

Uses the original preview's removed-island rules. Samples three pure-yaw
poses and detects non-coplanar triangle crossings only; complete runtime
split ownership and other moving parts require Unity/game validation.
"""
import argparse
import hashlib
import json
from pathlib import Path
import runpy

import numpy as np


def main():
    p = argparse.ArgumentParser()
    p.add_argument('--native', required=True)
    p.add_argument('--output', required=True)
    p.add_argument('--shift', type=float, required=True)
    p.add_argument('--pivot-offset', type=float, default=0, help='Move the front engine unit in body coordinates, metres')
    p.add_argument('--side-offset', type=float, default=0, help='Move each casting outward from the centreline, metres')
    p.add_argument('--keep-cylinder-height', action='store_true', help='Keep the original full-size cylinder height')
    p.add_argument('--contact-details', action='store_true', help='Include body triangle bounds and coordinate samples')
    p.add_argument('--remove-obsolete-slide-bars', action='store_true', help='Remove the exact legacy slide-bar triangles already retired by 0.23.2')
    p.add_argument('--casting-scale', type=float, default=1.0, help='Scale the entire native casting about its piston axis as a design study')
    args = p.parse_args()
    here = Path(__file__).resolve().parent
    repo = here.parents[1]
    helpers = runpy.run_path(str(here / 'Probe.SixCoupledRear.py'))
    datum, rotation = helpers['datum'], helpers['rotation']
    crossings = runpy.run_path(str(here / 'Probe.SixCoupledFrontCylinder.py'))['crossings']
    plan = (repo / 'Meyer/Authoring/MeyerPlan.cs').read_text()
    candidate = (repo / 'RearrangedS060/S060Meyer0660Plan.cs').read_text()
    pipes = (repo / 'RearrangedS060/S060PipeGeometry.cs').read_text()
    scale, radius = datum(candidate, 'DriverScale'), datum(plan, 'DriverRadius')
    pivot = datum(plan, 'FrontCentre') + args.pivot_offset
    delta = np.array([0, 0 if args.keep_cylinder_height else radius * (scale - 1), datum(plan, 'CylinderZ') - datum(pipes, 'NativeCylinderCentreZ') + args.shift])
    fixture = Path(args.native)
    body = next(m for m in json.loads(fixture.read_text())['meshes'] if m['name'] == 's060_body')
    v = np.array([[x[k] for k in 'xyz'] for x in body['vertices']])
    tri = np.array(body['triangles']).reshape(-1, 3)
    ax = np.abs(v[:, 0])
    removed = ((ax >= .8) & (ax <= 1.25) & (v[:, 1] >= 1.25) & (v[:, 1] <= 1.79) & (v[:, 2] < -3.9)) | \
              ((ax >= .77) & (v[:, 1] <= 1.57) & (v[:, 2] >= 2.55) & (v[:, 2] <= 3.7)) | \
              ((ax >= .41) & (ax <= 1) & (v[:, 1] <= .8215) & (((v[:, 2] >= 2.16) & (v[:, 2] <= 2.59)) | ((v[:, 2] >= .6) & (v[:, 2] <= 1.31)) | ((v[:, 2] >= -.91) & (v[:, 2] <= -.57))))
    prior_keep = ~removed[tri].all(axis=1)
    if args.remove_obsolete_slide_bars:
        removed |= (ax >= 1.035) & (ax <= 1.071) & (v[:, 2] >= 1.109) & (v[:, 2] <= 2.735) & \
                   (((v[:, 1] >= .864) & (v[:, 1] <= .949)) | ((v[:, 1] >= 1.019) & (v[:, 1] <= 1.104)))
    kept = ~removed[tri].all(axis=1)
    retired_triangles = int(np.count_nonzero(prior_keep & ~kept))
    shell = v[tri[kept]]
    results = []
    for side in (-1, 1):
        selected = ((v[:, 0] * side >= .77) & (v[:, 0] * side <= 4) & (v[:, 1] >= 0) & (v[:, 1] <= 1.57) & (v[:, 2] >= 2.55) & (v[:, 2] <= 3.7))
        moved_delta = delta + np.array([side * args.side_offset, 0, 0])
        anchor = np.array([side * 1.075, radius, datum(pipes, 'NativeCylinderCentreZ')])
        casting_vertices = anchor + (v - anchor) * args.casting_scale + moved_delta
        cylinder = casting_vertices[tri[selected[tri].all(axis=1)]]
        for yaw in (-6, 0, 6):
            moved = cylinder @ rotation(1, yaw).T + np.array([0, 0, pivot])
            lo, hi = moved.min(axis=(0, 1)), moved.max(axis=(0, 1))
            candidates = shell[((shell.max(axis=1) >= lo) & (shell.min(axis=1) <= hi)).all(axis=1)]
            count = crossings(moved, candidates)
            entry = {'side': side, 'yaw': yaw, 'crossing_triangle_pairs': count, 'candidate_body_triangles': len(candidates)}
            if args.contact_details and count:
                indexes = np.unique(crossings(moved, candidates, details=True))
                contacted = candidates[indexes]
                entry['distinct_contacted_body_triangles'] = len(indexes)
                entry['body_contact_bounds'] = {'min': contacted.min(axis=(0, 1)).tolist(), 'max': contacted.max(axis=(0, 1)).tolist()}
                entry['body_triangle_samples'] = contacted[:5].tolist()
            results.append(entry)
    result = {'native_fixture_sha256': hashlib.sha256(fixture.read_bytes()).hexdigest(),
              'front_cylinder_shift_m': args.shift, 'front_pivot_offset_m': args.pivot_offset,
              'casting_outward_offset_m': args.side_offset, 'keep_cylinder_height': args.keep_cylinder_height,
              'casting_scale': args.casting_scale,
              'removed_obsolete_slide_bars': args.remove_obsolete_slide_bars,
              'additional_triangles_removed_by_slide_mask': retired_triangles, 'results': results,
              'any_crossings': any(r['crossing_triangle_pairs'] for r in results),
              'limits': 'Extracted front-cylinder and preview-masked body triangles; three pure-yaw poses, '
                        'non-coplanar crossings only. Actual runtime mesh-split ownership, containment, pitch/roll, '
                        'pipes, rods, buffers, physics and gameplay not validated.', 'game_executed': False}
    out = Path(args.output)
    out.parent.mkdir(parents=True, exist_ok=True)
    out.write_text(json.dumps(result, indent=2) + '\n')
    print(json.dumps(result, indent=2))


if __name__ == '__main__':
    main()
