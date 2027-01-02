import numpy as np, json, struct, pickle
def conv(v):v=np.asarray(v,float);return np.stack([v[...,0],v[...,2],-v[...,1]],-1)
def cq(q):q=np.asarray(q,float);return np.stack([q[...,0],q[...,2],-q[...,1],q[...,3]],-1)
FPS=30
def write(path,parts,clips,skinned=False):
    J=dict(asset=dict(version='2.0',generator='Bruiser builder'),scene=0,scenes=[dict(name='Bruiser',nodes=[0])],nodes=[],meshes=[],accessors=[],bufferViews=[],
      materials=[dict(name='VertexColor',pbrMetallicRoughness=dict(baseColorFactor=[1,1,1,1],metallicFactor=0,roughnessFactor=1),doubleSided=False),
                 dict(name='Outline',pbrMetallicRoughness=dict(baseColorFactor=[0,0,0,1],metallicFactor=0,roughnessFactor=1),doubleSided=False)])
    B=bytearray()
    def acc(a,ct,ty,target=None,norm=False,mm=False):
        a=np.ascontiguousarray(a)
        while len(B)%4:B.append(0)
        o=len(B);B.extend(a.tobytes());bv=dict(buffer=0,byteOffset=o,byteLength=a.nbytes)
        if target:bv['target']=target
        J['bufferViews'].append(bv);d=dict(bufferView=len(J['bufferViews'])-1,componentType=ct,count=len(a),type=ty)
        if norm:d['normalized']=True
        if mm:d['min']=np.atleast_1d(a.min(0)).astype(float).tolist();d['max']=np.atleast_1d(a.max(0)).astype(float).tolist()
        J['accessors'].append(d);return len(J['accessors'])-1
    names=list(parts);jix={n:i for i,n in enumerate(names)}
    def flat(V,F,Cc):
        p=conv(V)[F];n=np.cross(p[:,1]-p[:,0],p[:,2]-p[:,0]);l=np.linalg.norm(n,axis=1);ok=l>1e-10
        p,n,l,Cc=p[ok],n[ok],l[ok],Cc[ok];n=n/l[:,None]
        P=p.reshape(-1,3).astype('<f4');N=np.repeat(n,3,0).astype('<f4');K=np.repeat(np.c_[Cc,np.full(len(Cc),255)],3,0).round().astype('u1')
        k=np.concatenate([P.view('u1').reshape(len(P),-1),N.view('u1').reshape(len(P),-1),K],1)
        u,ix,inv=np.unique(k.view([('',k.dtype)]*k.shape[1]).ravel(),return_index=True,return_inverse=True)
        return P[ix],N[ix],K[ix],inv.ravel()
    def addmesh(name,V,F,Cc,mat,joint):
        P,N,K,I=flat(V,F,Cc)
        at=dict(POSITION=acc(P,5126,'VEC3',34962,mm=True),NORMAL=acc(N,5126,'VEC3',34962),COLOR_0=acc(K,5121,'VEC4',34962,True))
        if skinned:
            j=np.zeros((len(P),4),'u1');j[:,0]=joint;w=np.zeros((len(P),4),'<f4');w[:,0]=1
            at['JOINTS_0']=acc(j,5121,'VEC4',34962);at['WEIGHTS_0']=acc(w,5126,'VEC4',34962)
        J['meshes'].append(dict(name=name,primitives=[dict(attributes=at,indices=acc(I.astype('<u2') if len(P)<65535 else I.astype('<u4'),5123 if len(P)<65535 else 5125,'SCALAR',34963),material=mat)]))
        return len(J['meshes'])-1
    J['nodes'].append(dict(name='Bruiser',children=[]));node={}
    for n in names:
        p=parts[n];pv=p['pivot'];pp=parts[p['parent']]['pivot'] if p['parent'] else np.zeros(3)
        i=len(J['nodes']);node[n]=i;J['nodes'].append(dict(name=n,translation=conv(pv-pp).round(6).tolist()))
        par=J['nodes'][node[p['parent']] if p['parent'] else 0];par.setdefault('children',[]).append(i)
    if skinned:
        ib=np.tile(np.eye(4,dtype='<f4'),(len(names),1,1))
        for n in names:ib[jix[n],3,:3]=-conv(parts[n]['pivot'])
        J['skins']=[dict(name='BruiserRig',joints=[node[n] for n in names],skeleton=node['Hips'],inverseBindMatrices=acc(ib.reshape(-1,16),5126,'MAT4'))]
    for n in names:
        p=parts[n];o=np.zeros(3) if skinned else p['pivot']
        L=[(n,p['V'],p['F'],p['C'],0)]
        if p['hull'] is not None:h=p['hull'];L.append((n+'_Outline',h[0],h[1],np.zeros((len(h[1]),3)),1))
        for nm,V,F,Cc,mat in L:
            m=addmesh(nm,V-o,F,Cc,mat,jix[n])
            if skinned:
                J['nodes'].append(dict(name=nm+'_Mesh',mesh=m,skin=0));J['nodes'][0]['children'].append(len(J['nodes'])-1)
            elif mat==0:J['nodes'][node[n]]['mesh']=m
            else:
                J['nodes'].append(dict(name=nm,mesh=m));J['nodes'][node[n]].setdefault('children',[]).append(len(J['nodes'])-1)
    if clips:
        J['animations']=[]
        for cn,(nf,tr) in clips.items():
            t=acc((np.arange(nf+1)/FPS).astype('<f4'),5126,'SCALAR',mm=True);a=dict(name=cn,samplers=[],channels=[])
            for n,ch in tr.items():
                p=parts[n];pp=parts[p['parent']]['pivot'] if p['parent'] else np.zeros(3)
                for path_,arr,ty in (('rotation',cq(ch['q']),'VEC4'),('translation',conv(p['pivot']-pp+ch['t']) if ch.get('t') is not None else None,'VEC3')):
                    if arr is None:continue
                    a['samplers'].append(dict(input=t,output=acc(arr.astype('<f4'),5126,ty),interpolation='LINEAR'))
                    a['channels'].append(dict(sampler=len(a['samplers'])-1,target=dict(node=node[n],path=path_)))
            J['animations'].append(a)
    while len(B)%4:B.append(0)
    J['buffers']=[dict(byteLength=len(B))]
    js=json.dumps(J,separators=(',',':')).encode();js+=b' '*(-len(js)%4)
    open(path,'wb').write(struct.pack('<III',0x46546C67,2,12+8+len(js)+8+len(B))+struct.pack('<II',len(js),0x4E4F534A)+js+struct.pack('<II',len(B),0x004E4942)+bytes(B))
if __name__=='__main__':
    write('rest.glb',pickle.load(open('parts.pkl','rb')),{})
