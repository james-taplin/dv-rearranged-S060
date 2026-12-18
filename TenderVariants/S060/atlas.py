"""Re-atlas the private 1.0.7 --shortened inputs, retaining triangle order."""
from pathlib import Path
import json
import sys
import shutil
import numpy as np
import UnityPy
from prepare import native_mesh, write_mesh

# Rectangles inside B99 s060_body UV islands, excluding attachment shadows.
# u0, u1, v0, v1. U increases upward on +X and downward on -X.
regions = dict(right=(.703,.743,.005,.295), left=(.846,.886,.151,.441),
               top=(.379,.452,.005,.041), frame=(.818,.826,.606,.648),
               beam=(.659,.686,.345,.537))


def read_mesh(path):
    with path.open('rb') as f:
        count, sections = np.fromfile(f, '<i4', 2)
        v = np.fromfile(f, '<f4', 8*count).reshape(-1, 8)
        return [v[np.fromfile(f, '<i4', np.fromfile(f, '<i4', 1)[0])].reshape(-1, 3, 8)
                for _ in range(sections)]


def remap(tris, part):
    p = tris[:, :, :3].astype(float)
    n = np.cross(p[:,1]-p[:,0], p[:,2]-p[:,0])
    axis = abs(n).argmax(1)
    x,y,z = p.mean(1).T
    # Dominant-plane projection for small fittings. Preserve scale within each
    # face and inset all three corners into one convex frame patch.
    uv = tris[:,:,6:]
    tags = np.full(len(tris), 'frame', dtype='U6')
    shell = part['name'].split('_LOD')[0] == 's282_tender'
    if shell:
        side = (axis==0) & (abs(x)>1.485) & (abs(x)<1.51) & (y>1.075) & (z<-.21) & (z>-5.6)
        back = (axis==2) & (abs(z+5.668)<.025) & (y>1.32)
        tags[side & (x<0)] = 'left'
        tags[(side & (x>0)) | back] = 'right'
        # LOD3 merges the frame and tank into single sheets. Avoid alternating
        # green/dark triangles or a diagonal seam across a merged panel.
        if part['lod']==3:
            tags[(axis==0) & (abs(x)>1.48)] = 'left'
            tags[(axis==0) & (x>1.48)] = 'right'
            tags[(axis==2) & (z<-5.67)] = 'right'
            tags[(axis==1) & (abs(y-3.058)<.015)] = 'top'
        else:
            tags[(axis==1) & ((abs(y-2.948)<.015) | ((abs(y-1.371)<.005) & (z<-5.68)))] = 'top'
        tags[(axis==2) & (abs(z+5.668)<.025) & (y>=1.07) & (y<=1.32) & (p[:,:,1].max(1)<1.4) & (p[:,:,1].min(1)>.85)] = 'beam'
    elif part['group']=='hatch':
        tags[:] = 'top'
    for tag, (u0,u1,v0,v1) in regions.items():
        mask = tags==tag
        if not mask.any():
            continue
        points = p[mask]
        a = axis[mask]
        if tag in ('left','right','beam'):
            # Existing horizontal sheet joins. Use one consistent projection
            # across each row, including the interpolated cut vertices.
            h = points[:,:,1]
            bands = [[1.07,1.843,2.77,3.53], [1.07,1.32,2.77,3.53],
                     [1.07,3.053,3.53,4], [.45,3.53,4,5]][part['lod']]
            row = np.clip(np.searchsorted(bands,h.mean(1))-1,0,2)
            low = np.minimum(np.array(bands)[row],h.min(1))[:,None]
            high = np.maximum(np.array(bands)[row+1],h.max(1))[:,None]
            t = (h-low)/(high-low)
            if tag=='left':
                t = 1-t
            length = np.where(a[:,None]==0, (-points[:,:,2]-np.where(points[:,:,2].max(1)[:,None]<-2.925,2.92,.10))/2.85,
                              (points[:,:,0]+1.51)/3.02)
            if tag=='beam':
                t = (1.40-h)/.55
            coords = np.stack([t,length],axis=2)
        else:
            flat = np.stack([np.where(a[:,None]==1,points[:,:,0],points[:,:,1]),
                             np.where(a[:,None]==2,points[:,:,0],points[:,:,2])],axis=2)
            span = np.maximum(np.ptp(flat,axis=1),1e-9)
            scale = np.minimum(.0815, np.min([u1-u0,v1-v0]/span,axis=1))
            coords = .5+(flat-(flat.max(1)+flat.min(1))[:,None,:]*.5)*scale[:,None,None]/[u1-u0,v1-v0]
            if tag=='top' and shell:
                # One continuous projection across the hatch surround and deck.
                coords = np.stack([(-points[:,:,2]-2.8)/3.4,(points[:,:,0]+1.6)/3.2],axis=2)
        uv[mask] = [u0,v0]+coords*[u1-u0,v1-v0]
        assert (coords>=-1e-6).all() and (coords<=1.000001).all(), (tag,coords.min(),coords.max())
    # Tiny slivers at stock cut planes can round to coincident float UVs.
    def area():
        e = np.diff(uv.astype(float),axis=1)
        return abs(e[:,0,0]*e[:,1,1]-e[:,0,1]*e[:,1,0])
    tiny = area()<1e-12
    uv[tiny] = [[.819,.62],[.820,.62],[.819,.621]]
    tags[tiny] = 'frame'
    assert (area()>0).all()
    for tag,(u0,u1,v0,v1) in regions.items():
        q = uv[tags==tag]
        assert ((q >= np.float32([u0,v0])) & (q <= np.float32([u1,v1]))).all()
    side = (axis==0) & np.isin(tags,['left','right'])
    if side.any():
        print(part['name'], 'side px/m (area weighted)', round(2048*np.sqrt(area()[side].sum()/np.linalg.norm(n[side],axis=1).sum())), 'slivers', tiny.sum())


def main(resources, baseline, out):
    shutil.copytree(baseline,out,dirs_exist_ok=True)
    meta = json.loads((baseline/'geometry.json').read_text())
    assert meta['shortened']
    for part in meta['meshes']:
        if 389 not in part['materials']:
            continue
        assert part['materials']==[389]
        file = part['file']
        sections = read_mesh(baseline/file)
        for tris in sections:
            remap(tris,part)
        v = np.concatenate(sections).reshape(-1,8)
        ends = np.cumsum([3*len(t) for t in sections])
        write_mesh(out/file,v,np.split(np.arange(len(v)),ends[:-1]))
        for before,after in zip(read_mesh(baseline/file),read_mesh(out/file)):
            np.testing.assert_array_equal(before[:,:,:6],after[:,:,:6])
    src = next(iter(UnityPy.load(str(resources)).files.values()))
    body = src.objects[3441].read()
    assert body.m_Name=='s060_body'
    write_mesh(out/'reference.bin',*native_mesh(body,np.eye(4),None))
    for key,name in [(359,'Green'),(355,'DVRT'),(364,'Primer')]:
        mat = src.objects[key].read()
        assert mat.m_Name.startswith('LocoS060')
        for prop,tex in mat.m_SavedProperties.m_TexEnvs:
            if prop in ('_MainTex','_MetallicGlossMap'):
                tex.m_Texture.read().image.save(out/(name+prop+'.png'))
    next(m for m in meta['materials'] if m['id']==389).update(main='Green_MainTex.png',metal='Green_MetallicGlossMap.png')
    (out/'geometry.json').write_text(json.dumps(meta,indent=2))


if __name__=='__main__':
    main(*map(Path,sys.argv[1:]))
