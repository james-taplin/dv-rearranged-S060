"""Analytic geometry check for the 0-6+6-0 prototype linkage.

Checks both sides of the middle-axle main rod, three-pin coupling and simple
guide bounds over one crank revolution. This does not sample Unity clips,
measure native pin meshes or test collision with other locomotive parts.
"""
import argparse
import json
import math
from pathlib import Path
import runpy


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--output', required=True)
    parser.add_argument('--keep-cylinder-height', action='store_true', help='Use the original cylinder height while retaining smaller wheels')
    args = parser.parse_args()
    here = Path(__file__).resolve().parent
    repo = here.parents[1]
    datum = runpy.run_path(str(here / 'Probe.SixCoupledRear.py'))['datum']
    plan = (repo / 'Meyer/Authoring/MeyerPlan.cs').read_text()
    candidate = (repo / 'RearrangedS060/S060Meyer0660Plan.cs').read_text()
    scale = datum(candidate, 'DriverScale')
    pitch = datum(plan, 'AxlePitch') * scale
    length = datum(plan, 'MainRodLength')
    # MeyerPlan.CrankRadius is a reference to the measured steam calibration.
    calibration = (repo / 'RearrangedS060/S060SteamCalibration.cs').read_text()
    crank = datum(calibration, 'NativeCrankRadius') * scale
    wheel_axis_y = datum(plan, 'DriverRadius') * scale
    cylinder_axis_y = datum(plan, 'DriverRadius') if args.keep_cylinder_height else wheel_axis_y
    gland_z = datum(plan, 'CylinderZ') + datum(candidate, 'CylinderShiftZ') + .05
    guide_min, guide_max = length - .45, length + .45
    min_cross, max_cross, min_piston = math.inf, -math.inf, math.inf
    max_rod_error = max_pitch_error = 0.0
    samples = 0
    for side in (-1, 1):
        for step in range(1024):
            angle = 2 * math.pi * (step / 1024 + (.25 if side < 0 else 0))
            pin_y = wheel_axis_y - crank * math.sin(angle)
            middle_z = crank * math.cos(angle)
            pins = [middle_z - pitch, middle_z, middle_z + pitch]
            offset_y = pin_y - cylinder_axis_y
            if abs(offset_y) >= length:
                raise ValueError('Main rod cannot span the wheel-to-cylinder height difference')
            cross_z = middle_z + math.sqrt(length * length - offset_y * offset_y)
            actual_length = math.hypot(cross_z - middle_z, offset_y)
            max_rod_error = max(max_rod_error, abs(actual_length - length))
            max_pitch_error = max(max_pitch_error, abs(pins[1] - pins[0] - pitch), abs(pins[2] - pins[1] - pitch))
            min_cross, max_cross = min(min_cross, cross_z), max(max_cross, cross_z)
            min_piston = min(min_piston, gland_z - cross_z)
            samples += 1
    result = {'samples': samples, 'crank_radius_m': crank,
              'twice_crank_radius_m': 2 * crank, 'sampled_piston_stroke_m': max_cross - min_cross,
              'wheel_axis_y_m': wheel_axis_y, 'cylinder_axis_y_m': cylinder_axis_y,
              'existing_meyer_piston_stroke_m': .6707097,
              'axle_pitch_m': pitch, 'maximum_rod_length_error_m': max_rod_error,
              'maximum_pin_spacing_error_m': max_pitch_error,
              'crosshead_z_range_m': [min_cross, max_cross],
              'guide_z_range_m': [guide_min, guide_max],
              'minimum_guide_margin_m': min(min_cross - guide_min, guide_max - max_cross),
              'minimum_piston_rod_length_m': min_piston,
              'passed_analytic_geometry': max_rod_error < 1e-10 and max_pitch_error < 1e-10 and min_cross > guide_min and max_cross < guide_max and min_piston > 0,
              'limits': 'Analytic candidate only; actual rod holes, mesh surface contacts, clip interpolation, engine orientation, pressure simulation, and gameplay are unverified.',
              'game_executed': False}
    out = Path(args.output)
    out.parent.mkdir(parents=True, exist_ok=True)
    out.write_text(json.dumps(result, indent=2) + '\n')
    print(json.dumps(result, indent=2))
    if not result['passed_analytic_geometry']:
        raise SystemExit('Rod geometry failed')


if __name__ == '__main__':
    main()
