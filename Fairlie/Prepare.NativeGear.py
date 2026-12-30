"""Private exact native S060 gear fixtures. Never package these game meshes."""
import argparse
import hashlib
import json
from pathlib import Path

import UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler

parser = argparse.ArgumentParser()
parser.add_argument("--game", required=True)
parser.add_argument("--output", required=True)
args = parser.parse_args()
source = Path(args.game) / "DerailValley_Data/resources.assets"
env = UnityPy.load(str(source))
names = {
    "s060_mech_wheels_connect", "s060_mech_push_rod_to_connect",
    "s060_mech_push_rod", "s060_brake_shoes",
}
objects = {obj.path_id: obj for obj in env.objects
           if obj.type.name == "Mesh" and obj.peek_name() in names}
assert len(objects) == len(names), "All four exact native gear meshes are required"
materials = {}
for obj in env.objects:
    if obj.type.name != "MeshFilter":
        continue
    component = obj.read()
    if component.m_Mesh.path_id not in objects:
        continue
    game_object = component.m_GameObject.read()
    renderer = next((c.component.read() for c in game_object.m_Component
                     if c.component.type.name == "MeshRenderer"), None)
    if renderer is not None:
        slots = [m.read().m_Name if m.path_id else "" for m in renderer.m_Materials]
        previous = materials.setdefault(component.m_Mesh.path_id, slots)
        assert previous == slots, "Native source uses differing material slots"


def vectors(values, axes):
    return [dict(zip(axes, map(float, value))) for value in values or []]


entries = []
for identity, obj in sorted(objects.items(), key=lambda item: item[1].peek_name()):
    mesh = obj.read()
    assert mesh.m_IsReadable, mesh.m_Name
    handler = MeshHandler(mesh)
    handler.process()
    colors = handler.m_Colors or []
    # MeshHandler returns integer color channels for the native Color32 stream.
    color_scale = 255.0 if any(channel > 1 for color in colors for channel in color) else 1.0
    sections = [dict(indices=[int(index) for triangle in triangles for index in triangle])
                for triangles in handler.get_triangles()]
    entry = dict(
        name=mesh.m_Name, identity=identity, readable=bool(mesh.m_IsReadable),
        materials=materials[identity],
        vertices=vectors(handler.m_Vertices, "xyz"),
        normals=vectors(handler.m_Normals, "xyz"),
        uv=vectors(handler.m_UV0, "xy"),
        uv2=vectors(handler.m_UV1, "xy"),
        tangents=vectors(handler.m_Tangents, "xyzw"),
        colors=[dict(zip("rgba", (float(channel) / color_scale for channel in color)))
                for color in colors],
        submeshes=sections,
    )
    assert len(entry["vertices"]) == len(entry["normals"]) == len(entry["uv"])
    assert len(entry["materials"]) == len(sections), mesh.m_Name
    entries.append(entry)

output = Path(args.output)
output.parent.mkdir(parents=True, exist_ok=True)
with source.open("rb") as stream:
    digest = hashlib.file_digest(stream, "sha256").hexdigest().upper()
output.write_text(json.dumps(dict(source=str(source), sourceSha256=digest, meshes=entries),
                             separators=(",", ":")), encoding="utf-8")
print("Prepared exact native Fairlie gear:", ", ".join(entry["name"] for entry in entries))
