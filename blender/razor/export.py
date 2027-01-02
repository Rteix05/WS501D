import numpy as np, json, struct, geo
from model import N, W, H
import model
OW=0.0060*7.0/geo.K   # 0.6 % of 7 studs, in px
lin=lambda c:np.where((c:=np.asarray(c,float))<=.04045,c/12.92,((c+.055)/1.055)**2.4)
def build():
    out={}
    for n,d in N.items():
        P=W(d['pivot']); V=[];NO=[];C=[]
        for c in d['comps']+d['decals']:
            t=W(c.tris())-P; nn=np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0]); L=np.linalg.norm(nn,axis=1); k=L>1e-10; t=t[k]; nn=nn[k]/L[k][:,None]
            V.append(t.reshape(-1,3)); NO.append(np.repeat(nn,3,0)); C.append(np.repeat(np.array(c.C)[k],3,0))
        OV=[];OI=[];b=0
        for c in d['comps']:
            if c.ow>0:
                v,f=geo.outline(c,OW*c.ow); OV.append(W(v)-P); OI.append(f+b); b+=len(v)
        out[n]=dict(parent=d['parent'],pivot=P,V=np.concatenate(V),N=np.concatenate(NO),C=np.concatenate(C),OV=np.concatenate(OV) if OV else None,OI=np.concatenate(OI) if OI else None)
    return out
def weld(V,Nn,C):
    k=np.round(np.c_[V,Nn,C],5); u,i=np.unique(k,axis=0,return_inverse=True); return u[:,:3],u[:,3:6],u[:,6:],i.reshape(-1)
class GLB:
    def __init__(s): s.b=bytearray(); s.j=dict(asset=dict(version='2.0',generator='RAZOR builder'),scene=0,scenes=[],nodes=[],meshes=[],accessors=[],bufferViews=[],materials=[],animations=[])
    def acc(s,a,typ,ct,target=None,mm=False,norm=False):
        a=np.ascontiguousarray(a,{5126:'<f4',5125:'<u4',5123:'<u2',5121:'u1'}[ct])
        while len(s.b)%4: s.b.append(0)
        v=dict(buffer=0,byteOffset=len(s.b),byteLength=a.nbytes); 
        if target: v['target']=target
        s.b+=a.tobytes(); s.j['bufferViews'].append(v); q=dict(bufferView=len(s.j['bufferViews'])-1,componentType=ct,count=len(a),type=typ)
        if norm: q['normalized']=True
        if mm: q['min']=np.atleast_1d(a.min(0)).tolist(); q['max']=np.atleast_1d(a.max(0)).tolist()
        s.j['accessors'].append(q); return len(s.j['accessors'])-1
    def save(s,p):
        while len(s.b)%4: s.b.append(0)
        s.j['buffers']=[dict(byteLength=len(s.b))]; j={k:v for k,v in s.j.items() if v!=[]}; t=json.dumps(j,separators=(',',':')).encode(); t+=b' '*(-len(t)%4)
        open(p,'wb').write(struct.pack('<III',0x46546C67,2,28+len(t)+len(s.b))+struct.pack('<II',len(t),0x4E4F534A)+t+struct.pack('<II',len(s.b),0x4E4942)+bytes(s.b))
MATS=[dict(name='Razor_VertexColor',pbrMetallicRoughness=dict(baseColorFactor=[1,1,1,1],metallicFactor=0,roughnessFactor=1)),dict(name='Razor_Outline',pbrMetallicRoughness=dict(baseColorFactor=[0,0,0,1],metallicFactor=0,roughnessFactor=1))]
def col8(C): 
    c=np.clip(np.round(lin(C)*65535),0,65535).astype(np.uint16); return np.c_[c,np.full(len(c),65535,np.uint16)]
def write(path,clips=None,skinned=False,order=None,extras=None):
    M=build(); g=GLB(); J=g.j; J['materials']=MATS; g.j['scenes']=[dict(name='RAZOR',nodes=[0])]; J['nodes'].append(dict(name='RAZOR',children=[],**({'extras':extras} if extras else {}))); idx={}
    names=list(M)
    for n in names:
        m=M[n]; p=m['pivot']-(M[m['parent']]['pivot'] if m['parent'] else 0); idx[n]=len(J['nodes']); J['nodes'].append(dict(name=n+('_Bone' if skinned else ''),translation=[float(q) for q in p],children=[]))
        J['nodes'][idx[m['parent']] if m['parent'] else 0]['children'].append(idx[n])
    if skinned: skin=0; J['skins']=[dict(name='RazorRig',skeleton=idx['Hips'],joints=[idx[n] for n in names],inverseBindMatrices=g.acc(np.stack([np.concatenate([np.eye(4)[:3].T.reshape(4,3),np.array([[0],[0],[0],[1.]])],1).reshape(-1)*1.0 if 0 else np.array([1,0,0,0,0,1,0,0,0,0,1,0,*(-M[n]['pivot']),1.]) for n in names]),'MAT4',5126))]
    for q,n in enumerate(names):
        m=M[n]; off=m['pivot'] if skinned else 0
        def mesh(nm,V,Nn,C,I,mat):
            a=dict(POSITION=g.acc(V+off,'VEC3',5126,34962,True),NORMAL=g.acc(Nn,'VEC3',5126,34962),COLOR_0=g.acc(C,'VEC4',5123,34962,norm=True))
            if skinned:
                jt=np.zeros((len(V),4),np.uint16); jt[:,0]=q; w=np.zeros((len(V),4),np.float32); w[:,0]=1; a['JOINTS_0']=g.acc(jt,'VEC4',5123,34962); a['WEIGHTS_0']=g.acc(w,'VEC4',5126,34962)
            J['meshes'].append(dict(name=nm,primitives=[dict(attributes=a,indices=g.acc(I.reshape(-1).astype(np.uint32),'SCALAR',5125,34963),material=mat)])); return len(J['meshes'])-1
        v,nn,c,i=weld(m['V'],m['N'],m['C']); k=mesh(n,v,nn,col8(c),i,0); o=None
        if m['OV'] is not None:
            f=m['OI']; ov=m['OV']; fn=np.cross(ov[f[:,1]]-ov[f[:,0]],ov[f[:,2]]-ov[f[:,0]]); vn=np.zeros_like(ov); [np.add.at(vn,f[:,z],fn) for z in range(3)]; vn/=np.linalg.norm(vn,axis=1)[:,None]+1e-12; vn[np.linalg.norm(vn,axis=1)<.5]=[0,1,0]
            o=mesh(n+'_Outline',ov,vn,col8(np.zeros_like(ov)),f,1)
        if skinned:
            for nm,k2 in ((n,k),(n+'_Outline',o)):
                if k2 is not None: J['nodes'].append(dict(name=nm,mesh=k2,skin=0)); J['nodes'][0]['children'].append(len(J['nodes'])-1)
        else:
            J['nodes'][idx[n]]['mesh']=k
            if o is not None: J['nodes'].append(dict(name=n+'_Outline',mesh=o)); J['nodes'][idx[n]]['children'].append(len(J['nodes'])-1)
    for nd in J['nodes']:
        if nd.get('children')==[]: del nd['children']
    if clips:
        for cn in (order or clips):
            c=clips[cn]; t=g.acc((np.arange(c['n'])/30).astype(np.float32)[:,None],'SCALAR',5126,mm=True); an=dict(name=cn,channels=[],samplers=[],extras=c.get('extras',{}))
            for n in names:
                R=c['rot'].get(n)
                if R is not None: an['samplers'].append(dict(input=t,output=g.acc(R,'VEC4',5126),interpolation='LINEAR')); an['channels'].append(dict(sampler=len(an['samplers'])-1,target=dict(node=idx[n],path='rotation')))
            an['samplers'].append(dict(input=t,output=g.acc(c['hips'],'VEC3',5126),interpolation='LINEAR')); an['channels'].append(dict(sampler=len(an['samplers'])-1,target=dict(node=idx['Hips'],path='translation'))); J['animations'].append(an)
    g.save(path); return M
if __name__=='__main__':
    M=write('rest.glb'); A=np.concatenate([m['V']+m['pivot'] for m in M.values()]); O=np.concatenate([m['OV']+m['pivot'] for m in M.values() if m['OV'] is not None]); print(A.min(0),A.max(0),O[:,1].min(), 'tris',sum(len(m['V'])//3 for m in M.values()),sum(len(m['OI']) for m in M.values() if m['OI'] is not None), 'max',max((len(m['V'])//3,n) for n,m in M.items()))
