"""Exact installed S060 boiler/firebox inputs; local fixture, never distributed."""
import argparse, hashlib, json, struct
from pathlib import Path
import UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler

p=argparse.ArgumentParser();p.add_argument('--game',required=True);p.add_argument('--output',required=True);a=p.parse_args()
source=Path(a.game)/'DerailValley_Data/resources.assets'
fields={
 'BoilerDefinition':['diameter','length','capacityMultiplier','thermalInsulance','maxInjectorRate','defaultFeedwaterTemperature','waterConsumptionMultiplier','maxBlowdownRate','safetyValveOpeningPressure','safetyValveClosingPressure','safetyValveSlop','maxSafetyValveVentRate','spawnPressure','spawnWaterLevel','crownSheetNormalizedWaterLevel','crownSheetTempSmoothTime','crownSheetOverheatTemp','minimumExplosionPressure'],
 'FireboxDefinition':['maxCoalCapacity','coalDumpRate','burnTime','efficiencyAtMaxCombustion','combustionRateSmoothTime','temperatureSmoothTime','startupMaxPressure']}
def string(raw,at):
 n,=struct.unpack_from('<i',raw,at)
 if not 0<=n<=len(raw)-at-4:raise ValueError('Native serialized string changed')
 return raw[at+4:at+4+n].decode(),(at+4+n+3)&~3
def hierarchy(go):
 t=next(c.component.read() for c in go.m_Component if c.component.deref().type.name=='Transform');names=[go.m_Name]
 while t.m_Father.path_id:t=t.m_Father.read();names.append(t.m_GameObject.read().m_Name)
 return '/'.join(reversed(names))
results=[]
env=UnityPy.load(str(source))
for obj in env.objects:
 if obj.type.name!='MonoBehaviour':continue
 b=obj.read(check_read=False)
 if not b.m_Script.path_id:continue
 kind=b.m_Script.read().m_ClassName
 if kind not in fields:continue
 path=hierarchy(b.m_GameObject.read())
 if not path.startswith('LocoS060/[sim]/'):continue
 raw=obj.get_raw_data();name,at=string(raw,28);identity,at=string(raw,at)
 if name!=b.m_Name or len(raw)-at<4*len(fields[kind]):raise ValueError('Native plant layout changed')
 values=dict(zip(fields[kind],struct.unpack_from('<'+'f'*len(fields[kind]),raw,at)))
 if kind=='BoilerDefinition' and not (1<values['diameter']<3 and 1<values['length']<12 and .1<values['capacityMultiplier']<1 and 10<values['safetyValveOpeningPressure']<25):raise ValueError('Native boiler field mapping failed')
 if kind=='FireboxDefinition' and not (10<values['maxCoalCapacity']<1000 and 20<values['burnTime']<1000):raise ValueError('Native firebox field mapping failed')
 results.append(dict(kind=kind,path=path,identity=identity,pathId=obj.path_id,values=values,fields=[dict(name=k,value=v) for k,v in values.items()]))
if len(results)!=2:raise ValueError(f'Expected exact S060 boiler and firebox, got {len(results)}')
buffers=[]
for obj in env.objects:
 if obj.type.name!='GameObject':continue
 go=obj.read()
 if not go.m_Name.startswith('Buffer_'):continue
 if not hierarchy(go).startswith('LocoS060/[buffers]/Buffer_'):continue
 tr=next(c.component.read() for c in go.m_Component if c.component.deref().type.name=='Transform')
 mf=next(c.component.read() for c in go.m_Component if c.component.deref().type.name=='MeshFilter')
 mesh=MeshHandler(mf.m_Mesh.read());mesh.process();v=mesh.m_Vertices
 buffers.append(dict(name=go.m_Name,position={k:float(getattr(tr.m_LocalPosition,k)) for k in 'xyz'},rotation={k:float(getattr(tr.m_LocalRotation,k)) for k in 'xyzw'},minimum=dict(zip('xyz',[min(p[i] for p in v) for i in range(3)])),maximum=dict(zip('xyz',[max(p[i] for p in v) for i in range(3)])),
  vertices=[dict(zip('xyz',map(float,p))) for p in v],normals=[dict(zip('xyz',map(float,p))) for p in mesh.m_Normals],uv=[dict(zip('xy',map(float,p))) for p in mesh.m_UV0],triangles=[i for sub in mesh.get_triangles() for tri in sub for i in tri]))
if len(buffers)!=4:raise ValueError('Expected four exact native buffer face bounds')
with source.open('rb') as f:digest=hashlib.file_digest(f,'sha256').hexdigest().upper()
out=Path(a.output);out.parent.mkdir(parents=True,exist_ok=True);out.write_text(json.dumps(dict(source=str(source),sha256=digest,components=results,buffers=buffers),indent=2)+'\n')
print(json.dumps(results))
