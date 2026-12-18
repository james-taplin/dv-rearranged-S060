"""Locate the five atlas windows on native S060 body triangles."""
from pathlib import Path
import sys
import numpy as np
from atlas import read_mesh, regions


def check(reference):
    body = read_mesh(reference)[0].astype(float)
    uv = body[:,:,6:]
    for tag,(u,U,v,V) in regions.items():
        indices = (uv[:,:,0].max(1)>u) & (uv[:,:,0].min(1)<U) & (uv[:,:,1].max(1)>v) & (uv[:,:,1].min(1)<V)
        tris = body[indices]
        low,high = tris[:,:,:3].min((0,1)),tris[:,:,:3].max((0,1))
        print(tag,len(tris),'native triangles, bounds',low.round(3),high.round(3))
        # Sample at least once per texel including all four borders.
        points = np.stack(np.meshgrid(np.linspace(u,U,1+int(np.ceil((U-u)*2048))),
                                      np.linspace(v,V,1+int(np.ceil((V-v)*2048)))),axis=-1).reshape(-1,2)
        for triangle in tris:
            a,b,c = triangle[:,6:]
            basis = np.array([b-a,c-a])
            if abs(np.linalg.det(basis))<1e-12:
                continue
            weights = (points-a) @ np.linalg.inv(basis)
            points = points[(weights.min(1)<-1e-7) | (weights.sum(1)>1.0000001)]
            if not len(points):
                break
        assert not len(points), (tag,len(points),points[:3])
        if tag in ('left','right'):
            density = 2048*np.linalg.norm(np.diff(tris[0,:2,6:],axis=0))/np.linalg.norm(np.diff(tris[0,:2,:3],axis=0))
            print('native px/m',round(density,1))
            assert 165<density<169


if __name__=='__main__':
    check(Path(sys.argv[1]))
