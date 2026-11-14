"""Local exact S060 presentation reference. No extracted game assets are shipped."""
import argparse, hashlib, json
from pathlib import Path
import numpy as np
import UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler

p=argparse.ArgumentParser();p.add_argument('--game',required=True);p.add_argument('--output',required=True);a=p.parse_args()
source=Path(a.game)/'DerailValley_Data/resources.assets';env=UnityPy.load(str(source))
def matrix(t):
 q=t.m_LocalRotation;x,y,z,w=(getattr(q,k) for k in 'xyzw')
 r=np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)], [2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)], [2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
 m=np.eye(4);m[:3,:3]=r@np.diag([getattr(t.m_LocalScale,k) for k in 'xyz']);m[:3,3]=[getattr(t.m_LocalPosition,k) for k in 'xyz'];return m
def location(go):
 t=next(c.component.read() for c in go.m_Component if c.component.deref().type.name=='Transform');path=[go.m_Name];m=matrix(t);active=bool(go.m_IsActive)
 while t.m_Father.path_id:
  t=t.m_Father.read();path.append(t.m_GameObject.read().m_Name)
  if t.m_Father.path_id:m=matrix(t)@m;active=active and bool(t.m_GameObject.read().m_IsActive)
 return '/'.join(reversed(path)),m,active
entries=[]
for obj in env.objects:
 if obj.type.name!='MeshFilter':continue
 f=obj.read();go=f.m_GameObject.read()
 try:path,m,active=location(go)
 except StopIteration:continue
 if not (path.startswith('LocoS060/LocoS060_Body/') or path.startswith('LocoS060/LocoS060_Headlights/') or path.startswith('LocoS060_ExternalInteractables/') or path.startswith('LocoS060_Interior/')):continue
 if 'DrivingMechanism' in path or not f.m_Mesh.path_id:continue
 # Native zero-scale indicator states have no visible triangles at this pose.
 if abs(np.linalg.det(m[:3,:3]))<1e-12:continue
 mesh=f.m_Mesh.read();h=MeshHandler(mesh);h.process()
 positions=(m@np.c_[h.m_Vertices,np.ones(len(h.m_Vertices))].T).T[:,:3]
 normals=np.asarray(h.m_Normals)[:,:3]@np.linalg.inv(m[:3,:3]) if len(h.m_Normals) else np.zeros_like(positions)
 if len(normals):normals/=np.maximum(np.linalg.norm(normals,axis=1)[:,None],1e-12)
 renderer=next((c.component.read() for c in go.m_Component if c.component.deref().type.name=='MeshRenderer'),None)
 materials=[p.read().m_Name for p in renderer.m_Materials if p.path_id] if renderer else []
 # Control attachment/collider markers may have a MeshFilter but no visible
 # renderer or assigned material. They are not part of the native cab model.
 if renderer is None or not renderer.m_Enabled or not materials:continue
 triangles=[list(tri) for sub in h.get_triangles() for tri in sub]
 if np.linalg.det(m[:3,:3])<0:triangles=[tri[::-1] for tri in triangles]
 entries.append(dict(path=path,name=go.m_Name,mesh=mesh.m_Name,materials=materials,active=active,
  vertices=[dict(zip('xyz',map(float,v))) for v in positions],normals=[dict(zip('xyz',map(float,v))) for v in normals],
  uv=[dict(zip('xy',map(float,v))) for v in h.m_UV0],triangles=[i for tri in triangles for i in tri]))
for obj in env.objects:
 if obj.type.name!='Mesh' or obj.peek_name() not in ('s060_Wheels_01','s060_Wheels_02','s060_mech_wheels_connect','s060_mech_push_rod_to_connect','s060_mech_push_rod','s060_mech_connect_to_cutoff_rod'):continue
 mesh=obj.read();assert mesh.m_IsReadable,mesh.m_Name
 h=MeshHandler(mesh);h.process()
 entries.append(dict(path='@raw/'+mesh.m_Name,name=mesh.m_Name,mesh=mesh.m_Name,raw=True,active=False,materials=['LocoS060Green_Body'],
  vertices=[dict(zip('xyz',map(float,v))) for v in h.m_Vertices],normals=[dict(zip('xyz',map(float,v))) for v in h.m_Normals],
  uv=[dict(zip('xy',map(float,v))) for v in h.m_UV0],triangles=[i for sub in h.get_triangles() for tri in sub for i in tri]))
out=Path(a.output);out.parent.mkdir(parents=True,exist_ok=True)
for obj in env.objects:
 if obj.type.name=='Material' and obj.peek_name()=='Coal':
  for key,value in obj.read().m_SavedProperties.m_TexEnvs:
   if key=='_MainTex' and value.m_Texture.path_id:value.m_Texture.read().image.save(out.with_name('native-coal-albedo.png'))
with source.open('rb') as f:digest=hashlib.file_digest(f,'sha256').hexdigest().upper()
out.write_text(json.dumps(dict(source=str(source),sha256=digest,meshes=entries),separators=(',',':')))
for e in entries:
 v=np.array([[p[k] for k in 'xyz'] for p in e['vertices']]);print(e['path'],e['mesh'],e['materials'],np.round(v.min(axis=0),3).tolist(),np.round(v.max(axis=0),3).tolist())
