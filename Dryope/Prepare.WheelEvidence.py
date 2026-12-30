"""Exact installed native wheel fixtures for offline QA only; never packaged."""
import json
from pathlib import Path
import UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler

root = Path(__file__).resolve().parent.parent
source = Path(r'B:\SteamLibrary\steamapps\common\Derail Valley\DerailValley_Data\resources.assets')
meshes = []
for obj in UnityPy.load(str(source)).objects:
    if obj.type.name != 'Mesh':
        continue
    mesh = obj.read()
    if mesh.m_Name not in ('s060_Wheels_02', 's060_Wheels_02_LOD1'):
        continue
    h = MeshHandler(mesh)
    h.process()
    meshes.append(dict(name=mesh.m_Name,
                       vertices=[dict(zip('xyz', v)) for v in h.m_Vertices],
                       normals=[dict(zip('xyz', v)) for v in h.m_Normals],
                       uv=[dict(zip('xy', v)) for v in h.m_UV0],
                       triangles=[i for sub in h.get_triangles() for tri in sub for i in tri]))
assert len(meshes) == 2
out = root / 'build/qa/dryope-native-wheels.json'
out.write_text(json.dumps(dict(source=str(source), meshes=meshes)))
print(out)
for m in meshes:
    contact = [v for v in m['vertices'] if .7375 < v['x'] < .8025]
    print(m['name'], len(m['vertices']), 'tread band max radius', max((v['y']**2+v['z']**2)**.5 for v in contact))
