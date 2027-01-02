import bpy
import numpy as np
from skimage import measure
import fast_simplification as fs
from mathutils.geometry import delaunay_2d_cdt
from mathutils.bvhtree import BVHTree
from mathutils import Vector
A=lambda *a:np.array(a,float)
def ell(c,r,R=None):
    c=A(*c);r=A(*r)
    def f(p):
        q=p-c
        if R is not None:q=q@R
        k0=np.linalg.norm(q/r,axis=-1);k1=np.linalg.norm(q/(r*r),axis=-1)+1e-9
        return k0*(k0-1)/k1
    return f
def cone(a,b,r1,r2):
    a=A(*a);b=A(*b);d=b-a;L=d@d
    def f(p):
        t=np.clip((p-a)@d/L,0,1)
        return np.linalg.norm(p-(a+t[...,None]*d),axis=-1)-(r1+(r2-r1)*t)
    return f
def chain(pts,rs,k=.02):
    return su(k,*[cone(pts[i],pts[i+1],rs[i],rs[i+1]) for i in range(len(pts)-1)])
def box(c,h,r=.02,R=None):
    c=A(*c);h=A(*h)-r
    def f(p):
        q=p-c
        if R is not None:q=q@R
        q=np.abs(q)-h
        return np.linalg.norm(np.maximum(q,0),axis=-1)+np.minimum(q.max(-1),0)-r
    return f
def su(k,*fs_):
    def f(p):
        d=fs_[0](p)
        for g in fs_[1:]:
            e=g(p);h=np.clip(.5+.5*(e-d)/k,0,1)
            d=e+(d-e)*h-k*h*(1-h)
        return d
    return f
def sub(a,b,k=.02):
    def f(p):
        d=a(p);e=-b(p);h=np.clip(.5-.5*(d-e)/k,0,1)
        return d+(e-d)*h+k*h*(1-h)
    return f
def half(n,d):
    n=A(*n);n/=np.linalg.norm(n)
    return lambda p:p@n-d
def off(f,o):return lambda p:f(p)-o
def mirror(f):
    return lambda p:f(p*A(-1,1,1))
def mesh(f,lo,hi,h=.04,faces=600):
    ax=[np.arange(lo[i],hi[i]+h,h) for i in range(3)]
    G=np.stack(np.meshgrid(*ax,indexing='ij'),-1)
    D=f(G.reshape(-1,3)).reshape(G.shape[:3])
    v,t,_,_=measure.marching_cubes(D,0.)
    v=v*h+A(*lo)
    if len(t)>faces:
        v,t=fs.simplify(v.astype(np.float32),t.astype(np.int64),target_count=faces,agg=4)
    v=np.asarray(v,float);t=np.asarray(t,int)
    a=v[t];vol=np.einsum('ij,ij->i',a[:,0],np.cross(a[:,1],a[:,2])).sum()
    if vol<0:t=t[:,::-1]
    return v,t
def fn(v,t):
    a=v[t];n=np.cross(a[:,1]-a[:,0],a[:,2]-a[:,0]);l=np.linalg.norm(n,axis=1,keepdims=True)
    return n/np.maximum(l,1e-12)
def inpoly(P,poly):
    x,y=P[:,0],P[:,1];c=np.zeros(len(P),bool);n=len(poly)
    for i in range(n):
        x1,y1=poly[i];x2,y2=poly[i-1]
        m=(y1>y)!=(y2>y)
        with np.errstate(all='ignore'):
            c^=m&(x<(x2-x1)*(y-y1)/(y2-y1+1e-15)+x1)
    return c
def tri2d(poly,holes=(),step=.12,sy=None):
    """CDT of a polygon with holes + interior grid points"""
    sy=sy or step
    def dens(pl):
        o=[]
        for i in range(len(pl)):
            a=A(*pl[i]);b=A(*pl[(i+1)%len(pl)])
            n=max(1,int(np.ceil(max(abs(b-a)[0]/step,abs(b-a)[1]/sy))))
            o+= [a+(b-a)*j/n for j in range(n)]
        return np.array(o)
    loops=[dens(poly)]+[dens(h) for h in holes]
    allp=np.concatenate(loops);lo=allp.min(0);hi=allp.max(0)
    g=[]
    for j,yy in enumerate(np.arange(lo[1]+sy/2,hi[1],sy)):
        for xx in np.arange(lo[0]+(step/2 if j%2 else 0),hi[0],step):g.append((xx,yy))
    if g:
        g=np.array(g);m=inpoly(g,loops[0])
        for h in loops[1:]:m&=~inpoly(g,h)
        s=A(step,sy);g=g[m]
        if len(g):
            d=np.linalg.norm((g[:,None]-allp[None])/s,axis=2).min(1);g=g[d>.42]
    else:g=np.zeros((0,2))
    E=[];o=0
    for l in loops:
        E+=[(o+i,o+(i+1)%len(l)) for i in range(len(l))];o+=len(l)
    P=np.concatenate([allp,g])
    r=delaunay_2d_cdt([Vector(p) for p in P],E,[],0,1e-6)
    V=np.array([tuple(p) for p in r[0]]);F=np.array([f for f in r[2] if len(f)==3])
    c=V[F].mean(1);m=inpoly(c,loops[0])
    for h in loops[1:]:m&=~inpoly(c,h)
    F=F[m]
    a=V[F];ar=np.cross(a[:,1]-a[:,0],a[:,2]-a[:,0]) if False else (a[:,1,0]-a[:,0,0])*(a[:,2,1]-a[:,0,1])-(a[:,1,1]-a[:,0,1])*(a[:,2,0]-a[:,0,0])
    F[ar<0]=F[ar<0][:,::-1]
    return V,F
def solid(Vo,Vi,F):
    """outer verts, inner verts, triangles (outward for outer)."""
    from collections import Counter
    n=len(Vo);E=Counter()
    for f in F:
        for i in range(3):E[(f[i],f[(i+1)%3])]+=1
    W=[]
    for (a,b) in E:
        if (b,a) not in E:W+=[(a,n+a,b),(b,n+a,n+b)]
    return np.concatenate([Vo,Vi]),np.concatenate([F,F[:,::-1]+n,np.array(W)])
def bvh(v,t):return BVHTree.FromPolygons([Vector(x) for x in v],[tuple(int(i) for i in x) for x in t])
def tube(pts,rs,n=8,cap=True,up=None):
    pts=np.array(pts,float);V=[];F=[]
    for i,p in enumerate(pts):
        d=pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)];d/=np.linalg.norm(d)
        u=A(*(up or (1,0,0)));u=u-d*(u@d)
        if np.linalg.norm(u)<1e-3:u=A(0,1,0)-d*d[1]
        u/=np.linalg.norm(u);w=np.cross(d,u)
        for j in range(n):
            a=2*np.pi*(j+.5)/n;V.append(p+rs[i]*(np.cos(a)*u+np.sin(a)*w))
    for i in range(len(pts)-1):
        for j in range(n):
            a=i*n+j;b=i*n+(j+1)%n;F+=[(a,b,a+n),(b,b+n,a+n)]
    if cap:
        m=len(V);V+=[pts[0],pts[-1]];L=(len(pts)-1)*n
        for j in range(n):F+=[(m,(j+1)%n,j),(m+1,L+j,L+(j+1)%n)]
    return np.array(V),np.array(F)
def torus(c,ax,R,r,n=14,m=6,arc=(0,2*np.pi)):
    ax=A(*ax);ax/=np.linalg.norm(ax);u=np.cross(ax,A(.3,.2,.9));u/=np.linalg.norm(u);w=np.cross(ax,u)
    V=[];F=[]
    for i in range(n):
        a=2*np.pi*i/n;d=np.cos(a)*u+np.sin(a)*w
        for j in range(m):
            b=2*np.pi*j/m;V.append(A(*c)+d*(R+r*np.cos(b))+ax*r*np.sin(b))
    for i in range(n):
        for j in range(m):
            a=i*m+j;b=i*m+(j+1)%m;a2=(i+1)%n*m+j;b2=(i+1)%n*m+(j+1)%m
            F+=[(a,a2,b),(b,a2,b2)]
    return np.array(V),np.array(F)
def spike(base,tip,w,flat=.45,nrm=(0,-1,0)):
    """flat fur tuft: 4-sided pyramid"""
    base=A(*base);tip=A(*tip);d=tip-base;d/=np.linalg.norm(d);n=A(*nrm);n=n-d*(n@d);n/=np.linalg.norm(n)+1e-9;s=np.cross(d,n)
    b=base-d*.02
    V=np.array([b+s*w,b+n*w*flat,b-s*w,b-n*w*flat,tip])
    F=np.array([(0,1,4),(1,2,4),(2,3,4),(3,0,4),(0,2,1),(0,3,2)]);q=V-V.mean(0);a=q[F]
    return V,F if np.einsum('ij,ij->i',a[:,0],np.cross(a[:,1],a[:,2])).sum()>0 else F[:,::-1]
