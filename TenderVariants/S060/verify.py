"""Compare exported CCL assets to the installed 1.0.7 short tender."""
from collections import Counter, defaultdict
from pathlib import Path
import sys
import numpy as np
import UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler
from atlas import regions

ID = "RearrangedS060_ShortTender"


def unpack(file):
    meshes, positions, components = {}, defaultdict(list), defaultdict(list)
    for obj in UnityPy.load(str(file)).objects:
        if obj.type.name == "Mesh":
            mesh = obj.read()
            handler = MeshHandler(mesh)
            handler.process()
            meshes[mesh.m_Name] = handler
        elif obj.type.name == "Transform":
            t = obj.read()
            p = t.m_LocalPosition
            positions[t.m_GameObject.read().m_Name].append((p.x,p.y,p.z))
        elif obj.type.name == "MonoBehaviour":
            d = obj.read_typetree(wrap=True)
            components[d.m_Script.read().m_ClassName].append(d)
    return meshes,positions,components


def surfaces(mesh):
    # Unity can reorder vertices and triangles. Keep winding and multiplicity.
    v = np.asarray(mesh.m_Vertices,dtype='<f4')[:,:3]
    def key(t):
        a,b,c = (v[i].tobytes() for i in t)
        return min(a+b+c,b+c+a,c+a+b)
    return [Counter(map(key,section)) for section in mesh.get_triangles()]


def materials(c):
    return Counter(r.ReplacementName for grab in c['MaterialGrabberRenderer'] for r in grab.Replacements)


def verify(stock, fork):
    names = [o.read().m_AssetBundleName for o in UnityPy.load(str(fork)).objects if o.type.name=='AssetBundle']
    assert names==['rearrangeds060_shorttender']
    old,ref,base = unpack(stock)
    meshes,pos,c = unpack(fork)
    assert base['CustomCarPack'][0].Version=='1.0.7'
    pack, = c['CustomCarPack']
    assert pack.ExporterVersion=='3.1.9'
    car, = c['CustomCarType']
    variant, = c['CustomCarVariant']
    assert pack.PackId==car.id==variant.id==ID and pack.Version=='1.0.0' and pack.PackName=='S060 Tender'
    assert car.mass==22000 and np.isclose(car.wheelRadius,.45) and variant.HideFrontCoupler
    assert {r.ID:(r.capacity,r.defaultValue) for r in c['ResourceContainerProxy']}==dict(water=(30000,30000),coal=(5000,5000))
    for key in ['BogieF','BogieR','[axle]','[coupler_rig_front]','[coupler_rig_rear]','Rear lamp']:
        assert pos[key] and sorted(pos[key])==sorted(ref[key]), key
    assert len(pos['[axle]'])==2 and np.isclose(pos['BogieF'][0][2]-pos['BogieR'][0][2],3.9)
    assert c['HeadlightsMainControllerProxy'][0].headlightControlRearId=='headlightsControlRear.EXT_IN'
    # PitStop only sees a collider tagged MainTriggerCollider; CCL applies it from this.
    service, = c['ServiceCollider']
    box = service.m_GameObject.read()
    assert box.m_Name=='collision' and box.m_IsActive
    assert {int(r.resourceType) for r in c['LocoResourceReceiverProxy']}=={20,21}
    expected = materials(base)
    expected['LocoS060Green_Body'] = expected.pop('LocoS282B_Body')
    assert materials(c)==expected and expected['LocoS060Green_Body']==10
    assert old.keys()==meshes.keys()
    for name,m in meshes.items():
        assert surfaces(m)==surfaces(old[name]), name
    for i in [0,2,3,4,6,7,8,9,29,30]:
        m = meshes[f'part-{i}.bin']
        uv = np.array(m.m_UV0,dtype=np.float32)[:,:2]
        assert np.all((uv>=0)&(uv<=1))
        assert len(m.m_Tangents)==len(uv) and np.isfinite(m.m_Tangents).all()
        for section in m.get_triangles():
            q = uv[section].astype(float)
            e = np.diff(q,axis=1)
            assert (np.linalg.det(e)!=0).all()
            assert np.logical_or.reduce([((q>=np.float32([a,c0])) & (q<=np.float32([b,d]))).all((1,2))
                                         for a,b,c0,d in regions.values()]).all(), i
    print(pack.PackId,pack.Version,len(meshes),'mesh surfaces match 1.0.7',materials(c))


if __name__=='__main__':
    verify(*map(Path,sys.argv[1:]))
