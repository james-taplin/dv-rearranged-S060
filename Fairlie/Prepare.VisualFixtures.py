"""Local native detail fixtures; never bundled with the mod."""
import argparse
import hashlib
import json
from pathlib import Path

import UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler

parser = argparse.ArgumentParser()
parser.add_argument("--game", required=True)
parser.add_argument("--output", required=True)
parser.add_argument("--coal-output")
args = parser.parse_args()
source = Path(args.game) / "DerailValley_Data/resources.assets"
env = UnityPy.load(str(source))
meshes = []
for obj in env.objects:
    if obj.type.name != "Mesh" or obj.peek_name() != "s060_smokebox_door":
        continue
    mesh = obj.read()
    handler = MeshHandler(mesh)
    handler.process()
    meshes.append(dict(
        name=mesh.m_Name,
        vertices=[dict(zip("xyz", p)) for p in handler.m_Vertices],
        normals=[dict(zip("xyz", p)) for p in handler.m_Normals],
        uv=[dict(zip("xy", p)) for p in handler.m_UV0],
        triangles=[i for sub in handler.get_triangles() for tri in sub for i in tri],
    ))
assert len(meshes) == 1
output = Path(args.output)
output.parent.mkdir(parents=True, exist_ok=True)
output.write_text(json.dumps(dict(
    source=str(source),
    sourceSha256=hashlib.sha256(source.read_bytes()).hexdigest().upper(),
    # The native mesh, its parent and Static root use identity transforms.
    nativePath="LocoS060/LocoS060_Body/Static/smokebox_door/s060_smokebox_door",
    meshes=meshes,
)), encoding="utf-8")
print("Prepared native Fairlie door fixture:", output)
if args.coal_output:
    coal = []
    for obj in env.objects:
        if obj.type.name != "Mesh" or obj.peek_name() not in {f"LocoS060_coal{i}" for i in range(1, 8)}:
            continue
        mesh = obj.read()
        handler = MeshHandler(mesh)
        handler.process()
        coal.append(dict(
            name=mesh.m_Name,
            vertices=[dict(zip("xyz", p)) for p in handler.m_Vertices],
            normals=[dict(zip("xyz", p)) for p in handler.m_Normals],
            uv=[dict(zip("xy", p)) for p in handler.m_UV0],
            triangles=[i for sub in handler.get_triangles() for tri in sub for i in tri],
        ))
    assert len(coal) == 7
    Path(args.coal_output).write_text(json.dumps(dict(
        source=str(source),
        sourceSha256=hashlib.sha256(source.read_bytes()).hexdigest().upper(),
        nativePath="LocoS060_ExternalInteractables/Indicators/I_CoalStorage",
        # Checked native parent/child translations cancel, with identity
        # rotations/scales. These vertices are already in car coordinates.
        meshes=sorted(coal, key=lambda m: m["name"]),
    )), encoding="utf-8")
    print("Prepared native Fairlie coal fixture:", args.coal_output)
