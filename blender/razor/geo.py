import numpy as np
from shapely.geometry import Polygon, LineString, MultiPolygon, GeometryCollection
from shapely.ops import unary_union
import mapbox_earcut as earcut
# modelling space = pixels of the 2.2x sheet crops: x = character's left, y = down, s = back
K=0.0048; Y0=1490.; S0=630.
def W(p):
    p=np.asarray(p,float); return np.stack([p[...,0]*K,(Y0-p[...,1])*K,(S0-p[...,2])*K],-1)
def hexc(h): h=h.lstrip('#'); return tuple(int(h[i:i+2],16)/255 for i in (0,2,4))
def nrm(v): v=np.asarray(v,float); return v/np.linalg.norm(v)
class Comp:
    def __init__(s,V,F,C,ow=1.0,closed=True):
        s.V=np.asarray(V,float); s.F=np.asarray(F,int).reshape(-1,3); s.C=list(C); s.ow=ow
        a,b,c=(s.V[s.F[:,i]] for i in range(3))
        ar=np.linalg.norm(np.cross(b-a,c-a),axis=1); k=ar>1e-6
        s.F=s.F[k]; s.C=[q for q,z in zip(s.C,k) if z]
        if closed:
            a,b,c=(s.V[s.F[:,i]] for i in range(3)); m=s.V.mean(0)
            if np.einsum('ij,ij->i',a-m,np.cross(b-m,c-m)).sum()<0: s.F=s.F[:,::-1]
    def tris(s): return s.V[s.F]
def loft(rings,col,capcol=None,ow=1.0,close=True):
    """rings: list of (N,3). col: colour, or f(i,j)"""
    R=[np.asarray(r,float) for r in rings]; N=len(R[0]); V=np.concatenate(R); F=[];C=[]
    cf=col if callable(col) else (lambda i,j:col)
    for i in range(len(R)-1):
        for j in range(N):
            a=i*N+j;b=i*N+(j+1)%N;c=a+N;d=b+N
            # split along the shorter diagonal
            if np.linalg.norm(V[a]-V[d])<=np.linalg.norm(V[b]-V[c]): F+=[[a,b,d],[a,d,c]]
            else: F+=[[a,b,c],[b,d,c]]
            C+=[cf(i,j)]*2
    V=list(V)
    for ri,base in ((0,0),(len(R)-1,(len(R)-1)*N)):
        ce=len(V); V.append(R[ri].mean(0)); cc=capcol or cf(min(ri,len(R)-2),0)
        for j in range(N):
            f=[base+j,base+(j+1)%N,ce]; F.append(f if ri else f[::-1]); C.append(cc)
    return Comp(V,F,C,ow)
def ell(c,u,v,a,b,n=12,p=2.0,ph=0.0):
    t=np.arange(n)*2*np.pi/n+ph; cx,cy=np.cos(t),np.sin(t)
    f=lambda q:np.sign(q)*np.abs(q)**(2/p)
    return np.asarray(c)+np.outer(f(cx)*a,u)+np.outer(f(cy)*b,v)
def tube(pts,col,n=10,ref=(1,0,0),p=2.0,round0=True,round1=True,ow=1.0,capcol=None,ph=None):
    """pts: list of (x,y,s,ra[,rb]) - ra along ref, rb perpendicular"""
    P=np.array([q[:3] for q in pts],float); ra=[q[3] for q in pts]; rb=[q[4] if len(q)>4 else q[3] for q in pts]
    T=np.gradient(P,axis=0); rings=[]
    def fr(t):
        t=nrm(t); u=np.asarray(ref,float); u=nrm(u-t*u.dot(t)); return t,u,np.cross(t,u)
    ph=np.pi/n if ph is None else ph
    for i in range(len(P)):
        t,u,v=fr(T[i])
        if i==0 and round0: 
            for k,q in ((.95,.45),(.6,.82)): rings.append(ell(P[0]-t*k*min(ra[0],rb[0]),u,v,ra[0]*q,rb[0]*q,n,p,ph))
        rings.append(ell(P[i],u,v,ra[i],rb[i],n,p,ph))
        if i==len(P)-1 and round1:
            for k,q in ((.6,.82),(.95,.45)): rings.append(ell(P[i]+t*k*min(ra[i],rb[i]),u,v,ra[i]*q,rb[i]*q,n,p,ph))
    return loft(rings,col,capcol,ow)
def ball(c,r,col,axis=(0,1,0),nu=12,nv=8,ow=1.0,a0=0,a1=180,colf=None,angs=None):
    r=np.broadcast_to(np.asarray(r,float),3); ax=nrm(axis); h=np.array([1,0,0]) if abs(ax[0])<.9 else np.array([0,0,1])
    u=nrm(np.cross(ax,h)); v=np.cross(ax,u); A=np.radians(angs if angs is not None else np.linspace(a0,a1,nv+1)); A=np.clip(A,1e-3,np.pi-1e-3)
    rings=[np.asarray(c)+r*(np.outer(np.full(nu,np.cos(a)),ax)+np.sin(a)*(np.outer(np.cos(t:=np.arange(nu)*2*np.pi/nu),u)+np.outer(np.sin(t),v))) for a in A]
    return loft(rings,(lambda i,j:colf(i)) if colf else col,ow=ow)
def spike(b,t,w,th,col,ref=(1,0,0),ow=.7,bend=0):
    """pointed tuft: base centre b, tip t, half width w along ref, half thickness th"""
    b=np.asarray(b,float);t=np.asarray(t,float);d=nrm(t-b);u=np.asarray(ref,float);u=nrm(u-d*u.dot(d));v=np.cross(d,u)
    V=[b+u*w,b+v*th,b-u*w,b-v*th,t,b-d*th]
    return Comp(V,[[0,1,4],[1,2,4],[2,3,4],[3,0,4],[1,0,5],[2,1,5],[3,2,5],[0,3,5]],[col]*8,ow)
VIEW={'front':((1,0,0),(0,1,0),(0,0,-1)),'back':((1,0,0),(0,1,0),(0,0,1)),'left':((0,0,1),(0,1,0),(1,0,0)),'right':((0,0,1),(0,1,0),(-1,0,0)),'top':((1,0,0),(0,0,1),(0,-1,0))}
def view(w,up=(0,1,0)):
    w=nrm(w); e2=np.asarray(up,float); e2=nrm(e2-w*e2.dot(w)); e1=np.cross(e2,w); return (e1,e2,w)
def polys(g):
    if g.is_empty: return []
    if g.geom_type=='Polygon': return [g]
    if hasattr(g,'geoms'): return [q for h in g.geoms for q in polys(h)]
    return []
def tri2d(P):
    rs=[np.array(P.exterior.coords)[:-1]]+[np.array(r.coords)[:-1] for r in P.interiors]
    V=np.concatenate(rs); idx=earcut.triangulate_float64(V,np.cumsum([len(r) for r in rs]).astype(np.uint32)); return V,idx.reshape(-1,3)
def decal(target,poly,vw,col,off=2.5,ink=None,inkw=2.6,wall=True,hmin=None,inkcol=(0.045,0.04,0.04),depth=6,ow=0):
    """Exact overlay: clips the polygon against each surface triangle under it, then lifts it by off"""
    e1,e2,w=[np.asarray(q,float) for q in (VIEW[vw] if isinstance(vw,str) else vw)]
    if not hasattr(poly,'geom_type'): poly=Polygon(poly)
    poly=poly.buffer(0); out=[]
    if ink: out+=decal(target,poly.buffer(inkw,join_style=2),(e1,e2,w),inkcol,off-1.2 if ink is True else ink,wall=wall,hmin=hmin,depth=depth)
    T=np.concatenate([c.tris() for c in (target if isinstance(target,list) else [target])])
    N=np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]); N/=np.linalg.norm(N,axis=1)[:,None]+1e-12
    V=[];F=[]; bd=poly.boundary; bb=poly.bounds
    for t,n in zip(T,N):
        d=n.dot(w)
        if d<.06: continue
        a=np.stack([t@e1,t@e2],1); h=t@w
        if a[:,0].max()<bb[0] or a[:,0].min()>bb[2] or a[:,1].max()<bb[1] or a[:,1].min()>bb[3]: continue
        if hmin is not None and h.mean()<hmin: continue
        tp=Polygon(a)
        if not tp.is_valid or tp.area<1e-3: continue
        A=np.linalg.lstsq(np.c_[a,np.ones(3)],h,rcond=None)[0]
        for q in polys(tp.intersection(poly)):
            if q.area<.4: continue
            v2,ix=tri2d(q)
            up=lambda v,o:np.outer(v[:,0],e1)+np.outer(v[:,1],e2)+np.outer(v@A[:2]+A[2]+o,w)
            b0=len(V); V+=list(up(v2,off))
            for f in ix:
                p=[V[b0+k] for k in f]
                F.append([b0+k for k in (f if np.dot(np.cross(p[1]-p[0],p[2]-p[0]),w)>0 else f[::-1])])
            if wall:
                ex=np.array(q.exterior.coords)
                from shapely.geometry import Point
                for i in range(len(ex)-1):
                    m=Point((ex[i]+ex[i+1])/2)
                    if bd.distance(m)<.05:
                        s2=up(ex[i:i+2],off); s1=up(ex[i:i+2],-depth); b1=len(V); V+=[s2[0],s2[1],s1[1],s1[0]]
                        e=ex[i+1]-ex[i]; o2=np.array([e[1],-e[0]]); 
                        if poly.contains(Point((ex[i]+ex[i+1])/2+o2/np.linalg.norm(o2)*.3)): o2=-o2
                        O=o2[0]*e1+o2[1]*e2
                        fs=[[b1,b1+1,b1+2],[b1,b1+2,b1+3]]
                        if np.dot(np.cross(s2[1]-s2[0],s1[1]-s2[0]),O)<0: fs=[g[::-1] for g in fs]
                        F+=fs
    if F: out.append(Comp(V,F,[col]*len(F),0,closed=False))
    return out
def strip(pts,w): return LineString(pts).buffer(w/2,cap_style=2,join_style=2)
def slab(poly,T,n,th,col,ow=1.0,sidecol=None,bev=0):
    """extrude a 2D polygon: T maps (a,b)->3D, n unit normal, th half thickness; bev pulls the faces in"""
    P=Polygon(poly).buffer(0); 
    if P.exterior.is_ccw is False: P=Polygon(list(P.exterior.coords)[::-1])
    o=np.array(P.exterior.coords)[:-1]; N=len(o); n=np.asarray(n,float)
    if bev:
        pr=np.roll(o,1,0); nx=np.roll(o,-1,0); e0=o-pr; e1=nx-o; f=lambda e:np.stack([-e[:,1],e[:,0]],1)/np.linalg.norm(e,axis=1)[:,None]
        m=f(e0)+f(e1); m/=np.maximum((m*f(e1)).sum(1),.5)[:,None]; inn=o+m*bev
    else: inn=o
    rows=[(inn,th),(o,th-bev),(o,-th+bev),(inn,-th)] if bev else [(o,th),(o,-th)]
    V=np.concatenate([T(q)+n*h for q,h in rows]); F=[];C=[]
    for r in range(len(rows)-1):
        for i in range(N):
            a=r*N+i;b=r*N+(i+1)%N; F+=[[a,b,b+N],[a,b+N,a+N]]; C+=[sidecol or col]*2
    ix=earcut.triangulate_float64(inn,np.array([N],np.uint32)).reshape(-1,3); L=(len(rows)-1)*N
    a=ix[0]; p_,q_=inn[a[1]]-inn[a[0]],inn[a[2]]-inn[a[0]]; ccw=p_[0]*q_[1]-p_[1]*q_[0]>0
    for f in ix:
        f=f if ccw else f[::-1]; F+=[[f[2],f[1],f[0]],[f[0]+L,f[1]+L,f[2]+L]]; C+=[col]*2
    return Comp(V,F,C,ow)
def torus(c,u,v,a,b,r,col,n=12,m=6,ow=.5,arc=(0,360)):
    t=np.radians(np.linspace(arc[0],arc[1],n+1)); full=arc[1]-arc[0]>=360; u=np.asarray(u,float);v=np.asarray(v,float);w=np.cross(u,v); rings=[]
    for q in t:
        p=np.asarray(c)+u*a*np.cos(q)+v*b*np.sin(q); d=nrm(u*b*np.cos(q)+v*a*np.sin(q)); rings.append(ell(p,d,w,r,r,m))
    return loft(rings,col,ow=ow)
def outline(comp,width):
    """inverted hull in px space: welded normals, pushed out, winding flipped"""
    V=comp.V; key=np.round(V,2); U,inv=np.unique(key,axis=0,return_inverse=True); inv=inv.reshape(-1)
    F=inv[comp.F]; ok=(F[:,0]!=F[:,1])&(F[:,1]!=F[:,2])&(F[:,0]!=F[:,2]); F=F[ok]
    a,b,c=(U[F[:,i]] for i in range(3)); n=np.cross(b-a,c-a); n/=np.linalg.norm(n,axis=1)[:,None]+1e-12
    vn=np.zeros_like(U); mn=[[] for _ in U]
    for k in range(3):
        p,q,r=U[F[:,k]],U[F[:,(k+1)%3]],U[F[:,(k+2)%3]]; e=q-p;g=r-p
        an=np.arccos(np.clip((e*g).sum(1)/(np.linalg.norm(e,axis=1)*np.linalg.norm(g,axis=1)+1e-12),-1,1)); np.add.at(vn,F[:,k],n*an[:,None])
        for i,f in enumerate(F[:,k]): mn[f].append(n[i])
    vn/=np.linalg.norm(vn,axis=1)[:,None]+1e-12
    ms=np.array([1/np.clip(np.mean([max(vn[i].dot(m),0) for m in mm]) if mm else 1,.62,1) for i,mm in enumerate(mn)])
    k=np.ones(len(U))
    for p,q in getattr(comp,'pin',[]): k[np.linalg.norm(U-p,axis=1)<.05]=q
    return U+vn*(width*ms*k)[:,None],F[:,::-1]
