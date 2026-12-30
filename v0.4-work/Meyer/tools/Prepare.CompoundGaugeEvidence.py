"""Exports the installed S060 cab parts around the CHEST gauge for CompoundGaugeNativeAudit."""
import argparse, json, struct
from pathlib import Path
import UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler

parser = argparse.ArgumentParser(); parser.add_argument("--game", required=True); parser.add_argument("--output", required=True)
args = parser.parse_args(); output = Path(args.output); output.parent.mkdir(parents=True, exist_ok=True)
env = UnityPy.load(str(Path(args.game) / "DerailValley_Data" / "resources.assets"))
CHEST, REACH = (.55, 2.705, -1.948), .55
nodes, textures = [], {}

def script(data):
    try: return data.read(check_read=False).m_Script.read().m_ClassName
    except Exception: return ""

def geometry(mesh):
    handler = MeshHandler(mesh); handler.process()
    v = [p[:3] for p in handler.m_Vertices]; t = [int(i) for sub in handler.get_triangles() for corner in sub for i in corner]
    return v, [n[:3] for n in handler.m_Normals], [q[:4] for q in handler.m_Tangents], [u[:2] for u in handler.m_UV0], t

def visit(transform, parent, root):
    go = transform.m_GameObject.read(); path = go.m_Name if parent is None else f"{parent}/{go.m_Name}"
    p, q, s = transform.m_LocalPosition, transform.m_LocalRotation, transform.m_LocalScale
    node = dict(path=path, position=[p.x, p.y, p.z], rotation=[q.x, q.y, q.z, q.w], scale=[s.x, s.y, s.z], layer=go.m_Layer, mesh="", material="", gauge="", port="",
        range=[], vertices=[], normals=[], tangents=[], uv=[], triangles=[])
    leaf = go.m_Name; keep = leaf in ("s060_cab", "s060_gauge_labels", "s060_gauge_glass", "s060_needle_chest_pressure", "s060_lever_regulator") or "ressuremeter" in leaf
    for item in go.m_Component:
        data = item.component.deref(); kind = data.type.name
        if kind == "MeshFilter" and keep:
            pointer = data.read().m_Mesh
            if pointer.path_id:
                mesh = pointer.read(); node["mesh"] = mesh.m_Name; v, n, g, u, t = geometry(mesh)
                if leaf == "s060_cab": # only the shell near the gauge; every whole triangle in reach stays
                    t = [i for k in range(0, len(t), 3) if any(sum((a - b) ** 2 for a, b in zip(v[j], CHEST)) < REACH ** 2 for j in t[k:k + 3]) for i in t[k:k + 3]]
                    used = sorted(set(t)); index = {a: b for b, a in enumerate(used)}
                    v, n, g, u, t = [v[i] for i in used], [n[i] for i in used], [g[i] for i in used], [u[i] for i in used], [index[i] for i in t]
                node.update(vertices=[x for p in v for x in p], normals=[x for p in n for x in p], tangents=[x for p in g for x in p], uv=[x for p in u for x in p], triangles=t)
        elif kind == "MeshRenderer" and keep:
            for pointer in data.read().m_Materials:
                material = pointer.read(); node["material"] = material.m_Name
                for name, value in material.m_SavedProperties.m_TexEnvs:
                    if name == "_MainTex" and value.m_Texture.path_id and material.m_Name not in textures:
                        textures[material.m_Name] = value.m_Texture.read().image
        elif kind == "MonoBehaviour" and leaf in ("I_ChestPressure", "I_MainRes"):
            name = script(data)
            if name.startswith("IndicatorGauge"):
                raw = data.get_raw_data(); start = 32  # GameObject, enabled, script and empty name
                value, low, high = struct.unpack_from("<3f", raw, start)
                # absoluteNormalizedValue (aligned bool), needle pointer, then minAngle and maxAngle
                node["gauge"] = name; node["range"] = [low, high, *struct.unpack_from("<2f", raw, start + 12 + 4 + 12)]
            elif name == "IndicatorPortReader": node["port"] = "steamEngine.STEAM_CHEST_PRESSURE"; assert b"steamEngine.STEAM_CHEST_PRESSURE" in data.get_raw_data()
    children = [c.read() for c in transform.m_Children]
    before = len(nodes); nodes.append(node)
    for child in children: visit(child, path, root)
    if len(nodes) == before + 1 and not node["mesh"] and not node["gauge"]: nodes.pop()

for item in env.objects:
    if item.type.name != "Transform": continue
    transform = item.read()
    if transform.m_Father.path_id: continue
    name = transform.m_GameObject.read().m_Name
    if name in ("LocoS060_Interior", "LocoS060"): visit(transform, None, name)
for name, image in textures.items(): image.convert("RGBA").save(output.parent / f"compound-gauge-{name}.png")
output.write_text(json.dumps(dict(nodes=nodes, textures=sorted(textures))))
print({n["path"]: (len(n["triangles"]) // 3, n["range"]) for n in nodes if n["mesh"] or n["gauge"]}, sorted(textures))
