"""Exact installed S060 bunker/rear-end fixture for the offline 0-6-2 bunker audit.
Local-only evidence (native game geometry); never packaged or distributed."""
import argparse, hashlib, json, struct
from pathlib import Path
import UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler

p = argparse.ArgumentParser(); p.add_argument('--game', required=True); p.add_argument('--output', required=True); a = p.parse_args()
source = Path(a.game) / 'DerailValley_Data/resources.assets'
env = UnityPy.load(str(source))
meshes = {}
xyz = lambda v: {k: float(getattr(v, k)) for k in 'xyz'}

def mesh_entry(reference):
    if not reference.path_id:
        return ''
    m = reference.read()
    if m.m_Name not in meshes:
        h = MeshHandler(m); h.process()
        meshes[m.m_Name] = dict(name=m.m_Name, readable=bool(m.m_IsReadable),
            vertices=[dict(zip('xyz', map(float, q))) for q in h.m_Vertices],
            normals=[dict(zip('xyz', map(float, q))) for q in (h.m_Normals or [])],
            uv=[dict(zip('xy', map(float, q))) for q in (h.m_UV0 or [])],
            triangles=[i for sub in h.get_triangles() for tri in sub for i in tri])
    return m.m_Name

def flatten(pointer, parent, out, only=None):
    t = pointer.read(); go = t.m_GameObject.read()
    node = dict(name=go.m_Name, parent=parent, active=bool(go.m_IsActive), position=xyz(t.m_LocalPosition),
                rotation={k: float(getattr(t.m_LocalRotation, k)) for k in 'xyzw'}, scale=xyz(t.m_LocalScale),
                mesh='', meshCollider='', colliders=[])
    for pair in go.m_Component:
        kind = pair.component.type.name
        if kind == 'MeshFilter' and (only is None or go.m_Name in only):
            node['mesh'] = mesh_entry(pair.component.read().m_Mesh)
        elif kind == 'MeshCollider' and only is None:
            node['meshCollider'] = mesh_entry(pair.component.read().m_Mesh)
        elif kind in ('BoxCollider', 'CapsuleCollider', 'SphereCollider') and only is None:
            c = pair.component.read()
            shape = dict(type=kind, isTrigger=bool(c.m_IsTrigger), center=xyz(c.m_Center), size=dict(x=0, y=0, z=0), radius=0.0, height=0.0, direction=0)
            if kind == 'BoxCollider': shape['size'] = xyz(c.m_Size)
            else: shape['radius'] = float(c.m_Radius)
            if kind == 'CapsuleCollider': shape['height'] = float(c.m_Height); shape['direction'] = int(c.m_Direction)
            node['colliders'].append(shape)
    index = len(out); out.append(node)
    for child in t.m_Children:
        flatten(child, index, out, only)
    return index

def prefab(name):
    go = next(o.read() for o in env.objects if o.type.name == 'GameObject' and o.peek_name() == name)
    return next(c.component for c in go.m_Component if c.component.type.name == 'Transform')

def group(name, keep, only=None):
    root = prefab(name).read(); out = []
    for child in root.m_Children:
        if keep is None or child.read().m_GameObject.read().m_Name in keep:
            flatten(child, -1, out, only)
    return out

car = group('LocoS060', {'LocoS060_Body', '[interior LOD]', '[colliders]', 'LocoLicenseBlocker', 'LocoS060_Headlights', '[buffers]', '[coupler front]', '[coupler rear]'})
# Interior: transforms only, plus the cab shell, the one mesh reaching the bunker.
interior = group('LocoS060_Interior', None, {'s060_cab'})
exploded = group('LocoS060Exploded_Interior', None, {'s060_cab'})
external = []
ext_root = prefab('LocoS060_ExternalInteractables').read()
for child in ext_root.m_Children:
    t = child.read(); name = t.m_GameObject.read().m_Name
    if name not in ('Indicators', 'Interactables'): continue
    parent = len(external); external.append(dict(name=name, parent=-1, active=True, position=xyz(t.m_LocalPosition),
        rotation={k: float(getattr(t.m_LocalRotation, k)) for k in 'xyzw'}, scale=xyz(t.m_LocalScale), mesh='', meshCollider='', colliders=[]))
    for grand in t.m_Children:
        if grand.read().m_GameObject.read().m_Name in ('I_CoalStorage', 'Coal', 'WaterHatchL', 'WaterHatchR',
                'WaterRefillTargetL', 'WaterRefillTargetR', 'WaterRefillBlockerL', 'WaterRefillBlockerR'):
            flatten(grand, parent, external)

def capacity(kind):
    for obj in env.objects:
        if obj.type.name != 'MonoBehaviour': continue
        b = obj.read(check_read=False)
        if not b.m_Script.path_id or not b.m_GameObject.path_id or b.m_Script.read().m_ClassName != kind: continue
        go = b.m_GameObject.read(); t = next(c.component.read() for c in go.m_Component if c.component.type.name == 'Transform')
        root = t
        while root.m_Father.path_id: root = root.m_Father.read()
        if root.m_GameObject.read().m_Name != 'LocoS060': continue
        raw = obj.get_raw_data(); at = 28
        for _ in range(2):  # m_Name and ID strings
            n, = struct.unpack_from("<i", raw, at); at = (at + 4 + n + 3) & ~3
        value, = struct.unpack_from('<f', raw, at)
        if not 100 < value < 20000: raise ValueError('Native ' + kind + ' layout changed')
        return value
    raise ValueError('Native ' + kind + ' missing')

with source.open('rb') as f: digest = hashlib.file_digest(f, 'sha256').hexdigest().upper()
data = dict(source=str(source), sha256=digest, coalCapacity=capacity('CoalContainerDefinition'), waterCapacity=capacity('WaterContainerDefinition'),
            car=car, interior=interior, explodedInterior=exploded, external=external, meshes=list(meshes.values()))
for required in ('s060_body', 's060_body_LOD2', 's060_cab', 's060_buffer_stems', 'LocoS060_coal1', 'CarHook'):
    if required not in meshes: raise ValueError('Fixture missing ' + required)
out = Path(a.output); out.parent.mkdir(parents=True, exist_ok=True); out.write_text(json.dumps(data), encoding='utf-8')
print(f"0-6-2 bunker fixture: {len(car)} car nodes, {len(interior)} interior, {len(external)} external, {len(meshes)} meshes, "
      f"coal {data['coalCapacity']} kg, water {data['waterCapacity']} kg -> {out}")
