import numpy as np, sys, pickle
from sdf import *
from mathutils import Vector
PIPE=sys.argv[1] if len(sys.argv)>1 else 'R'
H=5.0; OUT=.006*H
hx=lambda s:np.array([int(s[i:i+2],16) for i in (0,2,4)],float)
C=dict(fur='91806F',furL='A89886',furD='786858',furX='64564A',dirt='7E6B59',patch='5E4636',ink='1E1A18',
 leather='41423F',leatherL='53544F',leatherD='30312F',stain='4B3B2D',tear='83715F',trim='7C7E7B',
 pink='BE8880',pinkD='9A655E',pinkL='D09C93',nose='D5827F',noseD='7A4645',tooth='EBCD8C',toothD='C9A766',claw='94726A',
 mouth='5A2F2E',metal='8C8F8E',metalL='B4B6B4',metalD='5C5E5D',belt='6A4831',beltL='83654C',beltD='4A3122',
 steel='85888A',steelL='9FA2A2',rust='8A5038',rustD='6A4235',coupl='75503F',black='000000',eye='17100D',iris='4E3318',white='FFFFFF')
C={k:hx(v) for k,v in C.items()}
P={}
class Part:
    def __init__(s,name,parent,pivot):s.name,s.parent,s.pivot,s.sh=name,parent,A(*pivot),[];P[name]=s
    def add(s,vt,col,outline=True,fix=True):
        v,t=vt;v=np.asarray(v,float);t=np.asarray(t,int)
        if fix:
            a=v[t]
            if np.einsum('ij,ij->i',a[:,0]-v.mean(0),np.cross(a[:,1]-v.mean(0),a[:,2]-v.mean(0))).sum()<0:t=t[:,::-1]
        if callable(col):c=col(v[t].mean(1),fn(v,t))
        else:c=np.tile(C[col] if isinstance(col,str) else col,(len(t),1))
        s.sh.append((v,t,np.asarray(c,float),outline));return s
    def geo(s,first=None):
        V=[];F=[];o=0
        for v,t,_,_ in s.sh[:first]:V.append(v);F.append(t+o);o+=len(v)
        return np.concatenate(V),np.concatenate(F)
def mir(vt):return vt[0]*A(-1,1,1),vt[1][:,::-1]
# ---------- pixel -> stud helpers (front, back, side crops of the sheet)
F_=lambda px,py:((px-672)/279,(1432-py)/279)
B_=lambda px,py:(-(px-692)/279,(1432-py)/279)
S_=lambda px,py:((px-640)/279,(1432-py)/279)
VIEW={'f':(lambda a,b:(a,-5,b),(0,1,0)),'b':(lambda a,b:(a,5,b),(0,-1,0)),'l':(lambda a,b:(5,a,b),(-1,0,0)),'r':(lambda a,b:(-5,a,b),(1,0,0)),'t':(lambda a,b:(a,b,9),(0,0,-1))}
def proj(target,poly,view,lift=.014,th=0.,step=.09,holes=()):
    """drape a 2D polygon, seen from a view, onto a mesh"""
    tr=target if hasattr(target,'ray_cast') else bvh(*target)
    pos,d=VIEW[view];d=Vector(d)
    v2,f=tri2d([tuple(p) for p in poly],holes,step)
    o=[];nn=[];miss=[]
    for i,(a,b) in enumerate(v2):
        h=tr.ray_cast(Vector(pos(a,b)),d)
        if h[0] is None:
            h=tr.find_nearest(Vector(pos(a,b))+d*4.4);
        n=h[1]
        if n.dot(d)>0:n=-n
        o.append(tuple(h[0]));nn.append(tuple((n-d*.6).normalized()))
    o=np.array(o);nn=np.array(nn)
    # smooth normals a little
    top=o+nn*lift
    c=top[f].mean(1);nr=fn(top,f)
    if (nr@A(*d)).sum()>0:f=f[:,::-1]
    if th<=0:return top,f
    return solid(top,o+nn*(lift-th),f)
def strip(pts,w,taper=False):
    pts=np.array(pts,float);L=[];R=[]
    for i,p in enumerate(pts):
        d=pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)];d/=np.linalg.norm(d)+1e-9;n=A(-d[1],d[0])
        k=w/2*(.25 if taper and i in(0,len(pts)-1) else 1);L.append(p+n*k);R.append(p-n*k)
    return L+R[::-1]
px=lambda f,l:[f(*q) for q in l]
fmir=lambda l:[(1344-x,y) for x,y in l]
# ---------- body volumes
chest=ell((0,.12,2.95),(1.10,.84,.86));waist=ell((0,.12,2.1),(1.15,.86,1.0));hump=ell((0,.30,3.22),(.98,.68,.70))
neck=cone((0,.12,3.3),(0,-.28,3.92),.74,.54);trap=cone((-1.0,.2,3.25),(1.0,.2,3.25),.40,.40)
pec=su(.05,ell((.40,-.50,2.98),(.46,.30,.32)),ell((-.40,-.50,2.98),(.46,.30,.32)))
torso=su(.12,su(.16,chest,waist,hump,trap),neck,pec)
belly=ell((0,-.42,2.06),(1.03,.93,.98))
hips=su(.15,ell((0,-.06,1.27),(1.18,1.02,.60)),ell((0,-.25,1.15),(.8,.85,.45)))
body=su(.10,torso,belly,hips)
def furtone(light=None,dark=None):
    def f(c,n):
        o=np.tile(C['fur'],(len(c),1))
        if dark is not None:o[dark(c,n)]=C['furD']
        if light is not None:o[light(c,n)]=C['furL']
        return o
    return f
Part('Hips',None,(0,.05,1.3))
P['Hips'].add(mesh(hips,(-1.5,-1.4,.4),(1.5,1.3,2.1),.05,400),furtone(dark=lambda c,n:c[:,2]<1.0))
Part('Torso','Hips',(0,.10,1.6))
P['Torso'].add(mesh(sub(torso,half((0,0,1),1.35)) ,(-1.6,-1.2,1.2),(1.6,1.4,4.6),.055,640),furtone(light=lambda c,n:(c[:,1]<-.45)&(c[:,2]<3.38)&(abs(c[:,0])<.75)))
Part('Belly','Torso',(0,-.25,2.1))
P['Belly'].add(mesh(belly,(-1.3,-1.6,.9),(1.3,.7,3.3),.05,300),lambda c,n:np.tile(C['furL'],(len(c),1)))

def join(*ps):
    V=[];F=[];o=0
    for q in ps:
        v,t=q if isinstance(q,tuple) else P[q].geo();V.append(v);F.append(t+o);o+=len(v)
    return np.concatenate(V),np.concatenate(F)
trunk=bvh(*join('Hips','Torso','Belly'));bB=bvh(*P['Belly'].geo());hB=bvh(*P['Hips'].geo());tB=bvh(*P['Torso'].geo())
# belly ink + dirt
be=P['Belly']
def dec(part,t,poly,view,col,lift=.014,step=.09):part.add(proj(t,poly,view,lift,0,step),col,False,False)
dec(be,bB,px(F_,[(735,905),(745,850),(800,840),(812,850),(800,875),(806,893),(770,900),(745,922)]),'f','dirt')
dec(be,bB,px(F_,[(765,985),(775,945),(815,930),(822,945),(808,962),(818,975),(790,990)]),'f','dirt')
dec(be,bB,px(F_,[(508,915),(530,893),(552,905),(538,922),(546,940),(520,935)]),'f','dirt')
dec(be,bB,px(F_,[(645,942),(668,920),(664,930),(695,928),(668,946),(672,935)]),'f','furX',.018,.03)
dec(be,bB,strip(px(F_,[(640,708),(672,704),(708,708)]),.022,True),'f','furX',.016)
# ---------- shirt: torn neckline from the sheet, same tones
Part('Shirt','Torso',(0,-.2,3.0))
neckl=px(F_,[(500,470),(520,512),(545,540),(572,558),(588,560),(597,575),(640,580),(672,590),(728,574),(738,592),(752,570),(790,540),(822,505),(842,470)])
bot=px(F_,[(850,690),(760,730),(672,735),(585,730),(495,690)])
P['Shirt'].add(proj(tB,neckl+bot,'f',.035,.03,.10),'furL')
shB=bvh(*join('Torso','Shirt','Belly'))
for s in (lambda l:l,fmir):
    dec(P['Shirt'],shB,strip(px(F_,s([(520,692),(560,688),(610,676),(650,655)])),.022,True),'f','furX',.016)
dec(P['Shirt'],shB,px(F_,[(568,592),(592,585),(625,590),(618,604),(600,600),(590,618),(580,604)]),'f','dirt')
dec(P['Shirt'],shB,px(F_,[(735,596),(765,584),(775,592),(758,598),(752,618),(742,606)]),'f','dirt')
# ---------- wrap surface (theta from front, v up the body, then over the shoulder)
ZC=2.95;AXY=A(0,.12);KV=.9
def surf(f,th,v,o=0.):
    th=np.atleast_1d(np.asarray(th,float));v=np.broadcast_to(np.asarray(v,float),th.shape)
    ph=np.maximum(v-ZC,0)/KV;z0=np.minimum(v,ZC)
    d=np.stack([np.sin(th)*np.cos(ph),-np.cos(th)*np.cos(ph),np.sin(ph)],-1)
    c=np.stack([np.zeros_like(th),np.full_like(th,.12),z0],-1)
    t=np.full(th.shape,2.6);g=off(f,o) if np.isscalar(o) else (lambda p:f(p)-o)
    for _ in range(60):t=np.maximum(t-g(c+d*t[:,None])*.75,.05)
    return c+d*t[:,None]
def thx(f,x,v,o=0.):
    a,b=.03,1.4
    for _ in range(30):
        m=(a+b)/2
        if surf(f,m,v,o)[0,0]<x:a=m
        else:b=m
    return (a+b)/2
D=np.radians
vb=su(.18,torso,belly,su(.1,ell((0,.05,1.5),(1.17,1.0,.62)),waist))
hem=lambda th:1.80-.19*np.clip((np.cos(th)+.15)/1.0,0,1)
VO=.085
edge=[(thx(vb,x,z,VO),z) for x,z in [(.79,1.62),(.70,1.9),(.63,2.25),(.57,2.62),(.58,2.95),(.60,3.2)]]
neckc=[(D(52),3.45),(D(72),3.68),(D(105),3.80),(D(140),3.92),(np.pi,3.97)]
half_=edge+neckc
bh=[(t,hem(t)) for t in np.linspace(edge[0][0],np.pi,12)]
full=bh[::-1][1:-1][::-1]
R_=lambda l:[(2*np.pi-t,v) for t,v in l[::-1]]
poly=[(np.pi,hem(np.pi))]+bh[1:-1][::-1]+half_+R_(half_[:-1])+R_(bh[1:-1])
poly=[tuple(p) for p in poly]
rng=np.random.RandomState(4)
def arm(c,n=13):
    o=[]
    for i in range(2*n):
        a=2*np.pi*i/(2*n);k=(1.05 if i%2 else .84+.05*rng.rand())
        o.append((c+D(23.5)*k*np.cos(a)*(1 if c<np.pi else -1),3.24+.44*k*np.sin(a)))
    return o
aL=arm(D(96));aR=[(2*np.pi-t,v) for t,v in aL]
v2,f2=tri2d(poly,[aL,aR],.17,.17)
tips={tuple(np.round(p,6)) for i,p in enumerate(aL+aR) if i%2==0}
flare=np.array([.07 if tuple(np.round(p,6)) in tips else 0 for p in v2])
outer=surf(vb,v2[:,0],v2[:,1],VO+flare);inner=surf(vb,v2[:,0],v2[:,1],VO-.05+flare)
Part('Vest','Torso',(0,.10,2.9));ve=P['Vest']
def leath(c,n):
    o=np.tile(C['leather'],(len(c),1));o[c[:,2]>3.42]=C['leatherL'];return o
ve.add(solid(outer,inner,f2[:,::-1]),leath)
vB=bvh(*ve.geo());vestB=vB
def band(f,t0,t1,zf,h,o,th,n,part,col,outline=True,closed=False,ends=None):
    T=np.linspace(t0,t1,n,endpoint=not closed);V=[];F=[]
    for k,t in enumerate(T):
        z=zf(t)
        for dz,oo in ((-h,o),(h,o),(h,o-th),(-h,o-th)):
            q=surf(f,t,z+dz*.0,oo)[0].copy();q2=surf(f,t,z+dz,oo)[0];V.append(q2)
    m=len(T)
    for i in range(m if closed else m-1):
        a=4*i;b=4*((i+1)%m)
        for j in range(4):
            k=(j+1)%4;F+=[(a+j,b+j,a+k),(a+k,b+j,b+k)]
    if not closed:
        F+=[(0,1,2),(0,2,3)];e=4*(m-1);F+=[(e,e+2,e+1),(e,e+3,e+2)]
    part.add((np.array(V),np.array(F)),col,outline)
te=edge[0][0]
band(vb,te-.01,2*np.pi-te+.01,lambda t:hem(t)+.10,.10,VO+.045,.07,30,ve,'leatherL')
vB=bvh(*join('Vest'))
# lapels + collar
lap=[(844,700),(846,600),(843,500),(870,467),(962,533),(905,600),(872,655)]
for s in (lambda l:l,fmir):
    ve.add(proj(vestB,px(F_,s(lap)),'f',.05,.05,.12),'leatherL')
def collar():
    top=[(0,.40,4.32),(.36,.30,4.28),(.60,.02,4.12),(.68,-.28,3.88),(.69,-.50,3.66),(.68,-.64,3.44)]
    top=[(x*1.0 if abs(y)>9 else x,y,z) for x,y,z in top];botm=[(0,.72,4.02),(.50,.62,3.99),(.88,.26,3.88),(1.02,-.12,3.74),(1.08,-.38,3.60),(1.07,-.52,3.47)]
    top=top[:0:-1] and [(-x,y,z) for x,y,z in top[:0:-1]]+top;botm=[(-x,y,z) for x,y,z in botm[:0:-1]]+botm
    V=[];m=len(top)
    for a,b in zip(top,botm):
        a=A(*a);b=A(*b)
        n=A(b[0],b[1]+.1,.0);n=n/np.linalg.norm(n)*.6+A(0,0,.8);n/=np.linalg.norm(n)
        mid=(a+b)/2+n*.05
        for q in (a,mid,b,b-n*.06,a-n*.06):V.append(q)
    F=[]
    for i in range(m-1):
        for j in range(5):
            a,b=5*i+j,5*i+(j+1)%5;F+=[(a,a+5,b),(b,a+5,b+5)]
    e=5*(m-1);F+=[(0,1,2),(0,2,3),(0,3,4),(e,e+2,e+1),(e,e+3,e+2),(e,e+4,e+3)]
    return np.array(V),np.array(F)
ve.add(collar(),'leatherL')
allv=bvh(*join('Vest'))
# studs
def dome(c,n,r,h,k=8):
    n=A(*n);n/=np.linalg.norm(n);u=np.cross(n,A(.2,.3,.9));u/=np.linalg.norm(u);w=np.cross(n,u);c=A(*c)
    V=[c+r*(np.cos(a)*u+np.sin(a)*w) for a in np.arange(k)*2*np.pi/k]+[c+n*h*.7+.6*r*(np.cos(a)*u+np.sin(a)*w) for a in np.arange(k)*2*np.pi/k]+[c+n*h]
    F=[]
    for i in range(k):
        j=(i+1)%k;F+=[(i,j,k+i),(j,k+j,k+i),(k+i,k+j,2*k)]
    return np.array(V),np.array(F)
def hit(b,x,z,view='f'):
    pos,d=VIEW[view];h=b.ray_cast(Vector(pos(x,z)),Vector(d));return A(*h[0]),A(*h[1])
for sx in (1,-1):
    for x,z in ((938,428),(922,541)):
        a,b=F_(x,z);c,n=hit(allv,a*sx,b);n=n*(-1 if n[1]>0 else 1)
        ve.add(dome(c-n*.005,n,.05,.035),'ink',False);ve.add(dome(c+n*.002,n,.038,.04),'metalL',False)
def tab(poly,view,col,lift=.03,th=.04,outline=False,step=.12,tg=None):ve.add(proj(tg or allv,poly,view,lift,th,step),col,outline)
def pocket(a,b,w=.055):
    tab(strip(px(F_,[a,b]),w+.045),'f','ink',.016,.03);tab(strip(px(F_,[a,b]),w),'f','trim',.03,.03)
pocket((885,700),(962,628));pocket((945,768),(1005,845));pocket((336,853),(400,768))
for s in (lambda l:l,fmir):   # zip edging
    tab(strip(px(F_,s([(905,965),(888,860),(862,760),(853,690)])),.035),'f','trim',.022,.04)
    tab(strip(px(F_,s([(940,462),(905,470),(872,486)])),.014),'f','ink',.014,.0)
# tears, stains, seams
def vd(poly,view,col,lift=.012,step=.10):ve.add(proj(allv,poly,view,lift,0,step),col,False,False)
vd(px(F_,[(902,822),(945,862),(948,880),(930,884),(908,880),(915,858)]),'f','tear')
B=B_
vd(px(B,[(790,405),(828,372),(850,398),(884,405),(872,440),(855,470),(866,515),(842,480),(812,450),(806,425)]),'b','tear')
vd(px(B,[(832,540),(868,545),(852,575),(842,600),(830,592),(840,570)]),'b','tear')
vd(px(B,[(430,640),(478,575),(525,560),(600,605),(560,660),(515,695),(440,690)]),'b','stain')
vd(px(B,[(785,790),(830,752),(882,745),(884,808),(800,815)]),'b','stain')
vd(px(B,[(375,400),(388,380),(470,366),(440,396)]),'b','stain')
vd(px(B,[(905,372),(940,362),(1000,400),(940,403)]),'b','stain')
sm=.02
for l in ([(392,508),(570,486),(692,505),(820,486),(995,508)],[(478,498),(480,600),(498,740),(488,820)],[(914,498),(905,600),(884,710),(896,820)]):
    vd(strip(px(B,l),sm),'b','ink',.012,.12)
vd(px(B,[(570,765),(700,715),(832,687),(780,722),(660,757)]),'b','leatherD')
# side seams of worn dark leather
# waist straps and side buckle
vv=bvh(*join('Vest','Belly','Hips','Torso'))
def straps():
    U=su(.12,vb,bs)
    def wr(poly,o,th,col,ol=True,holes=(),sg=1):
        P2=[(D(t),z) for t,z in poly];H2=[[(D(t),z) for t,z in h] for h in holes]
        v,f=tri2d(P2,H2,.12,.12);t=v[:,0]*sg
        if sg<0:f=f[:,::-1]
        ve.add(solid(surf(U,t,v[:,1],o),surf(U,t,v[:,1],o-th),f[:,::-1]),col,ol)
    for sg in (1,-1):
        wr([(46.5,1.70),(47.5,1.95),(55.5,1.95),(56.5,1.70),(57,1.42),(55,1.20),(51.5,1.06),(48.5,1.20),(46.5,1.42)],.19,.05,'leather',True,(),sg)
        wr([(44.5,1.74),(44.5,1.84),(58.5,1.84),(58.5,1.74)],.225,.06,'leatherL',False,(),sg)
    wr([(43,1.13),(43,1.44),(59.5,1.44),(59.5,1.13)],.225,.045,'metal',True,[[(46,1.18),(46,1.39),(56.5,1.39),(56.5,1.18)]])
def frame(cx,cz,w,h,b):
    return [(cx-w,cz-h),(cx+w,cz-h),(cx+w,cz+h),(cx-w,cz+h)],[(cx-w+b,cz-h+b),(cx+w-b,cz-h+b),(cx+w-b,cz+h-b),(cx-w+b,cz+h-b)]
# shoulder flare points
for sx in (1,-1):
    for b_,t_,w,n_ in (((1.02,-.04,3.64),(1.40,-.10,3.76),.19,(0,-.75,.65)),((1.02,.46,3.64),(1.40,.52,3.74),.20,(0,.75,.65)),((1.05,.20,3.70),(1.36,.21,3.76),.24,(0,0,1))):
        q=spike(A(*b_)*A(sx,1,1),A(*t_)*A(sx,1,1),w,.18,n_);ve.add(q,'leatherL')
# ---------- belt
Part('Belt','Torso',(0,.05,1.42));bl=P['Belt']
bs=su(.08,hips,sub(belly,half((0,0,-1),-1.55)),waist)
bz=lambda t:1.66-.33*(np.cos(t)+1)/2
band(bs,0,2*np.pi,bz,.10,.05,.08,44,bl,'belt',closed=True)
straps()
_T=np.radians(np.linspace(-85,85,60));_f=surf(bs,_T,np.array([bz(t) for t in _T]),.05);_b=surf(bs,_T+np.pi,np.array([bz(t+np.pi) for t in _T]),.05)[::-1]
def plate(part,poly,view,col,lift,th,ol,holes=()):
    v,f=tri2d(poly,holes,.10);T=_f if view=='f' else _b;T=T[np.argsort(T[:,0])];y=np.interp(v[:,0],T[:,0],T[:,1])
    e=.02;dy=(np.interp(v[:,0]+e,T[:,0],T[:,1])-np.interp(v[:,0]-e,T[:,0],T[:,1]))/(2*e);sg=-1 if view=='f' else 1
    n=np.stack([-dy*sg,np.full(len(v),1.)*sg,0*dy],1);n/=np.linalg.norm(n,axis=1,keepdims=True)
    p=np.stack([v[:,0],y,v[:,1]],1);top=p+n*lift
    if (fn(top,f)[:,1]*sg).sum()<0:f=f[:,::-1]
    if th<=0:part.add((top,f),col,False,False)
    else:part.add(solid(top,p+n*(lift-th),f),col,ol,False)
def bp(poly,view,col,lift,th,ol):plate(bl,poly,view,col,lift,th,ol)
bp(px(F_,[(735,1022),(822,1018),(858,1052),(836,1098),(735,1104)]),'f','belt',.03,.05,True)
for x_ in (482,):
    for s in (lambda l:l,fmir):bp(px(F_,s([(x_-12,1003),(x_+12,1006),(x_+14,1086),(x_-10,1082)])),'f','beltL',.035,.05,False)
for x_ in (412,550,694,842,975):
    q_=B_(x_,0)[0];zb=np.interp(q_,_b[np.argsort(_b[:,0])][:,0],_b[np.argsort(_b[:,0])][:,2]);bp([(q_-.047,zb-.14),(q_+.047,zb-.14),(q_+.047,zb+.14),(q_-.047,zb+.14)],'b','beltL',.035,.06,False)
def disc(c,n,r,k=8):
    n=A(*n);n/=np.linalg.norm(n);u=np.cross(n,A(.2,.3,.9));u/=np.linalg.norm(u);w=np.cross(n,u);c=A(*c)
    V=[c]+[c+r*(np.cos(a)*u+np.sin(a)*w) for a in np.arange(k)*2*np.pi/k]
    return np.array(V),np.array([(0,1+i,1+(i+1)%k) for i in range(k)])
for x_,y_ in ((556,1056),(770,1062),(575,1060)):
    q,w_=F_(x_,y_);plate(bl,[(q+.022*np.cos(a),w_+.026*np.sin(a)) for a in np.arange(6)*np.pi/3],'f','ink',.045 if x_>735 else .012,0,False)
Part('BeltBuckle','Belt',(0,-1.2,1.33));bk=P['BeltBuckle']
o_,i_=frame(0,F_(0,1066)[1],.25,.185,.062);plate(bk,o_,'f','metal',.085,.075,True,[i_])
plate(bk,px(F_,[(612,1056),(652,1056),(660,1067),(652,1078),(612,1078)]),'f','metalL',.105,.05,False)
# seam lines below buckle
for l in ([(650,1120),(662,1165),(690,1172),(708,1120)],):
    P['Hips'].add(proj(hB,strip(px(F_,l),.018),'f',.014,0,.1),'furX',False,False)
# ---------- head
Part('Head','Torso',(0,-.12,3.95));hd=P['Head']
cr=ell((0,-.50,4.20),(.62,.62,.56));ck=ell((0,-.42,3.98),(.70,.55,.46));bk_=ell((0,-.05,4.05),(.60,.52,.52))
mz=cone((0,-.80,4.07),(0,-1.52,3.95),.42,.21)
pads=su(.05,ell((.13,-1.40,3.86),(.20,.24,.19)),ell((-.13,-1.40,3.86),(.20,.24,.19)))
brow=su(.02,cone((.11,-1.20,4.265),(.45,-.95,4.475),.095,.085),cone((-.11,-1.20,4.265),(-.45,-.95,4.475),.095,.085))
mline=lambda p:(p[...,2]-(3.735+(p[...,1]+1.5)*.17))
cut=lambda p:np.maximum(mline(p),p[...,1]+.82)
head=su(.05,su(.12,cr,ck,bk_,mz),pads);head=su(.035,head,brow)
sock=su(.01,ell((.31,-1.12,4.235),(.14,.15,.085)),ell((-.31,-1.12,4.235),(.14,.15,.085)))
head=sub(sub(head,sock,.03),cut,.02)
def hcol(c,n):
    o=np.tile(C['fur'],(len(c),1));o[(c[:,1]>.0)]=C['fur']
    o[(n[:,2]<-.6)&(c[:,1]<-.82)&(np.abs(mline(c))<.06)]=C['mouth'];return o
hd.add(mesh(head,(-.95,-1.95,3.3),(.95,.7,5.0),.034,1300),hcol)
hB_=bvh(*hd.geo())
def hp(poly,view,col,lift=.012,step=.05):hd.add(proj(hB_,poly,view,lift,0,step),col,False,False)
G_=lambda x,y:F_(270*0+x,y)
fc=lambda x,y:((x/5+190*0+270-80)*2,(y/5+80-80)*2)   # face crop -> front crop px
FC=lambda l:[F_(*fc(*q)) for q in l]
for s in (1,-1):   # dark bags + brow ink
    m=(lambda l:[(1459-x,y) for x,y in l]) if s==1 else (lambda l:l)
    hp(FC(m([(425,560),(440,620),(500,660),(560,650),(612,600),(560,585),(500,600)])),'f','furD')
hp(FC([(912,378),(930,395),(990,430),(1015,470),(1008,480),(965,476),(930,438),(935,420)]),'f','pinkL',.028)
hp(FC([(722,880),(736,880),(736,945),(722,945)]),'f','furX',.012)
# teeth
def tooth(x0,x1,x0b,x1b,y,z0,z1,th=.07):
    V=np.array([(x0,y,z0),(x1,y,z0),(x1b,y+.03,z1),(x0b,y+.03,z1),(x0,y+th,z0),(x1,y+th,z0),(x1b,y+.085,z1),(x0b,y+.085,z1)])
    return V,np.array([(0,2,1),(0,3,2),(4,5,6),(4,6,7),(0,1,5),(0,5,4),(3,6,2),(3,7,6),(1,2,6),(1,6,5),(0,4,7),(0,7,3)])
hd.add(tooth(.006,.142,.010,.112,-1.565,3.86,3.50,.10),'tooth');hd.add(tooth(-.142,-.006,-.112,-.010,-1.565,3.86,3.50,.10),'tooth')
hd.add(tooth(-.006,.006,-.010,.010,-1.545,3.86,3.51,.05),'ink',False)
for s in (1,-1):
    for i in range(4):
        y=-1.40+i*.115;xx=.205+i*.030+.006*i;z=3.735+(y+1.5)*.17
        hd.add(mesh(box((s*xx,y,z-.005),(.035,.052,.052),.012),(s*xx-.09,y-.1,z-.1),(s*xx+.09,y+.1,z+.1),.02,40),'tooth',False)
# whiskers
for s in (1,-1):
    for (a,b,c) in (((925,775),(1080,730),(1305,718)),((918,822),(1090,825),(1262,890)),((908,862),(1040,910),(1190,1020))):
        p=[F_(*fc(*q)) for q in (a,b,c)]
        h,_=hit(hB_,p[0][0],p[0][1]);pts=[(s*h[0],h[1]+.03,h[2]),(s*(p[1][0]+.06),h[1]-.02+.06,p[1][1]),(s*(p[2][0]+.10),h[1]+.30,p[2][1])]
        hd.add(tube(pts,[.011,.009,.003],4),'ink',False)
# tufts
for b_,t_,w in (((-.02,-.62,4.70),(.03,-.50,4.92),.085),((.10,-.58,4.70),(.17,-.44,4.87),.07),((-.12,-.56,4.70),(-.13,-.40,4.83),.07)):hd.add(spike(b_,t_,w,.6),'fur')
for s in (1,-1):
    for b_,t_,w in (((.62,-.36,4.12),(.76,-.18,4.06),.08),((.65,-.34,3.98),(.80,-.14,3.90),.08),((.62,-.36,3.85),(.75,-.16,3.74),.08),((.52,-.40,3.72),(.63,-.24,3.60),.07)):
        hd.add(spike((b_[0]*s,)+b_[1:],(t_[0]*s,)+t_[1:],w,.5,(s,0,0)),'fur')
Part('Jaw','Head',(0,-.62,3.80))
jaw=su(.08,cone((0,-.45,3.70),(0,-1.18,3.645),.34,.17),ell((0,-.75,3.66),(.34,.45,.21)))
jaw=sub(jaw,lambda p:-(mline(p)+.035),.02)
P['Jaw'].add(mesh(jaw,(-.6,-1.6,3.2),(.6,.1,4.1),.03,420),lambda c,n:np.where((n[:,2:]>.6),C['mouth'],C['fur']))
Part('Nose','Head',(0,-1.62,3.98))
nz=sub(su(.05,ell((0,-1.70,4.02),(.165,.12,.075)),ell((0,-1.71,3.95),(.11,.11,.085))),su(.01,ell((.085,-1.80,3.95),(.035,.06,.035)),ell((-.085,-1.80,3.95),(.035,.06,.035))),.015)
P['Nose'].add(mesh(nz,(-.25,-1.95,3.8),(.25,-1.45,4.2),.018,200),lambda c,n:np.where((np.hypot(np.abs(c[:,0])-.085,c[:,2]-3.95)<.037)[:,None]&(c[:,1:2]<-1.7),C['noseD'],C['nose']))
def cap(c,d,r,ang,k=10,rings=2):
    d=A(*d);d/=np.linalg.norm(d);u=np.cross(d,A(0,.1,1));u/=np.linalg.norm(u);w=np.cross(d,u);c=A(*c);V=[c+d*r];F=[]
    for q in range(1,rings+1):
        a=ang*q/rings
        for j in range(k):b=2*np.pi*j/k;V.append(c+r*(np.cos(a)*d+np.sin(a)*(np.cos(b)*u+np.sin(b)*w)))
    for j in range(k):F.append((0,1+j,1+(j+1)%k))
    for q in range(rings-1):
        for j in range(k):a=1+q*k+j;b=1+q*k+(j+1)%k;F+=[(a,a+k,b),(b,a+k,b+k)]
    return np.array(V),np.array(F)
for n_,s in (('EyeL',1),('EyeR',-1)):
    c=(s*.305,-.985,4.25);Part(n_,'Head',c);e=P[n_];d=(s*.22,-1,.02)
    e.add(mesh(ell(c,(.105,)*3),A(*c)-.14,A(*c)+.14,.02,120),'eye',False)
    def cp(d,r,a,col):
        v,t=cap(c,d,r,a);nn=fn(v,t)
        if (nn@A(*d)).sum()<0:t=t[:,::-1]
        e.add((v,t),col,False,False)
    cp(d,.112,D(40),'iris');cp(d,.115,D(25),'eye');cp((s*.22-.16,-1,.24),.119,D(9),'white')
# ears
def ear(notch):
    ax=A(.60,-.78,.05);ax/=np.linalg.norm(ax);up=A(.30,.10,1);up-=ax*(up@ax);up/=np.linalg.norm(up);sd=np.cross(up,ax)
    Rm=np.stack([sd,ax,up],1);c=A(.66,-.20,4.62)
    o=ell(c,(.30,.12,.355),Rm);i=ell(c+ax*.085,(.245,.115,.295),Rm)
    f=su(.05,sub(o,i,.015),cone((.42,-.28,4.36),(.55,-.23,4.48),.15,.10))
    f=sub(f,ell(c+ax*.16+up*.02,(.20,.13,.25),Rm),.02)
    if notch:
        s=1 if sd[0]>0 else -1
        f=sub(f,cone(c+sd*s*.31+up*.07-ax*.4,c+sd*s*.31+up*.07+ax*.4,.095,.095),.004)
    col=lambda cc,n:np.where(((n@ax)>.05)[:,None],np.where((((cc-c-ax*-.02)@ax)<.0)[:,None],C['pinkD'],C['pink']),C['pinkD']*.6+C['fur']*.4)
    return mesh(f,(.2,-.7,4.1),(1.15,.25,5.15),.025,560),col,c,sd,up,ax
for n_,s in (('EarL',1),('EarR',-1)):
    (vt,col,c,sd,up,ax)=ear(s==1);Part(n_,'Head',(s*.44,-.26,4.42))
    v,t=vt;cc=col(v[t].mean(1),fn(v,t));q=(v,t) if s==1 else mir(vt)
    P[n_].add(q,lambda a,b:cc)
    if s==1:
        q=torus((.79,-.27,4.29),(.75,-.62,.15),.085,.028,12,6);P[n_].add(q,'metal')
# ---------- arms (built on +x side, mirrored)
SH=A(1.30,.22,3.25);EL=A(1.72,.30,2.45);WR=A(1.92,.08,1.93)
uarm=su(.06,ell((1.36,.22,3.20),(.45,.47,.48)),cone((1.42,.22,3.0),EL,.40,.335),ell((1.50,.10,2.80),(.34,.36,.34)))
farm=su(.06,cone(EL,(1.80,.24,2.25),.335,.35),cone((1.80,.22,2.25),WR,.35,.225))
def side(L,parent,pivot):
    return [(1,Part(L+'L',parent.replace('*','L'),pivot)),(-1,Part(L+'R',parent.replace('*','R'),A(*pivot)*A(-1,1,1)))]
def both(prs,vt,col,ol=True,fix=True):
    for s,p in prs:
        if callable(col) and s==-1:
            v,t=vt;cc=col(v[t].mean(1),fn(v,t));p.add(mir(vt),lambda a,b:cc,ol,False)
        else:p.add(vt if s==1 else mir(vt),col,ol,False)
UA=side('UpperArm','Torso',SH);LA=side('LowerArm','UpperArm*',EL)
ua=mesh(uarm,(.7,-.4,2.0),(2.2,.9,3.8),.045,300);la=mesh(farm,(1.2,-.4,1.6),(2.3,.8,2.9),.04,260)
both(UA,ua,'fur');both(LA,la,'fur')
ub=bvh(*ua);lb=bvh(*la)
S=S_
both(UA,proj(ub,px(S,[(705,498),(738,502),(752,470),(763,488),(775,468),(778,498),(757,505),(748,545),(730,520)]),'l',.014,0,.07),'patch',False)
both(LA,proj(lb,px(S,[(685,836),(722,790),(765,778),(790,745),(782,790),(745,822),(728,842),(722,822)]),'l',.014,0,.07),'patch',False)
both(LA,proj(lb,px(F_,[(1218,802),(1230,760),(1240,745),(1250,800),(1232,815)]),'f',.014,0,.07),'patch',False)
E1=px(B,[(1130,675),(1165,668),(1225,735),(1222,752),(1172,765),(1150,722)]);E2=px(B,[(1172,768),(1224,750),(1235,775),(1228,825),(1212,808)])
E1=[(-a,b) for a,b in E1];E2=[(-a,b) for a,b in E2]
ab=bvh(*join(ua,la))
both(LA,proj(ab,E1,'b',.016,0,.07),'pink',False);both(LA,proj(ab,E2,'b',.016,0,.07),'patch',False)
def tf(prs,l,col='fur',n=(1,0,0),fl=.5):
    for b_,t_,w in l:both(prs,spike(b_,t_,w,fl,n),col)
tf(UA,[((1.62,.20,3.50),(1.86,.20,3.42),.10),((1.72,.20,3.31),(1.92,.20,3.17),.10),((1.52,.50,3.42),(1.62,.70,3.33),.09)],n=(0,1,0))
tf(LA,[((1.98,.30,2.56),(2.15,.34,2.44),.09),((2.02,.32,2.42),(2.18,.36,2.27),.09)],n=(0,1,0))
# hands
ax_=A(-.41,-.89,-.18);ax_/=np.linalg.norm(ax_)
GR=A(1.86,-.04,1.31)
oo=A(1,0,0)-ax_*ax_[0];oo/=np.linalg.norm(oo);uu=np.cross(ax_,oo);uu*=np.sign(uu[2])
arcp=lambda s,ang,R:GR+ax_*s+R*(np.cos(D(ang))*oo+np.sin(D(ang))*uu)
Hb=A(1.4,-.75,.6);Ht=A(2.5,.7,2.3)
def fist():
    palm=su(.08,cone(WR,WR*.4+arcp(0,55,.23)*.6,.225,.20),chain([arcp(-.20,58,.22),arcp(.20,58,.22)],[.17,.17]),chain([arcp(-.17,85,.21),arcp(.17,85,.21)],[.13,.13]))
    fg=[chain([arcp(s,a,.215) for a in (50,5,-40,-85,-130,-165)],[.085,.085,.08,.075,.07,.06]) for s in (-.22,-.075,.075,.22)]
    stub=[chain([arcp(s,a,.215) for a in (50,5,-28)],[.10,.10,.095]) for s in (-.22,-.075,.075,.22)]
    th=chain([arcp(.24,95,.22),arcp(.30,135,.23),arcp(.26,175,.21),arcp(.20,-155,.20)],[.11,.10,.085,.07]);ths=chain([arcp(.24,95,.22),arcp(.30,130,.23)],[.13,.125])
    hand=su(.012,off(palm,-.02),*fg,th)
    glove=su(.02,off(palm,.012),*stub,ths)
    bore=cone(GR-ax_*2,GR+ax_*2,.122,.122)
    kn=[(arcp(s,28,.31),np.cos(D(28))*oo+np.sin(D(28))*uu) for s in (-.22,-.075,.075,.22)]
    return sub(hand,bore,.01),sub(glove,bore,.01),kn,[]
def openh():
    pc=A(1.95,.0,1.58)
    palm=su(.08,ell(pc,(.19,.30,.27)),cone(WR,pc,.225,.2))
    fg=[];st=[];cl=[];kn=[]
    for y,l in ((-.21,.93),(-.07,1.0),(.075,.97),(.215,.86)):
        a=A(1.98,y,1.42);b=A(2.03,y*1.12,1.42-.24*l);c=A(1.99,y*1.15-.01,1.42-.42*l);d=A(1.88,y*1.1-.03,1.42-.54*l)
        fg.append(chain([a,b,c,d],[.088,.08,.072,.055]));st.append(chain([a,a*.35+b*.65],[.105,.10]));cl.append((d,d+(d-c)*.85));kn.append((A(2.085,y,1.41),A(1,0,.1)))
    a,b,c,d=A(1.86,-.24,1.58),A(1.72,-.36,1.42),A(1.66,-.38,1.27),A(1.68,-.35,1.15)
    th=chain([a,b,c,d],[.11,.095,.08,.055]);ths=chain([a,b],[.135,.12]);cl.append((d,d+(d-c)*.8+A(.02,.01,-.02)))
    return su(.012,off(palm,-.02),*fg,th),su(.02,off(palm,.012),*st,ths),kn,cl
HA=side('Hand','LowerArm*',WR);GL=side('Glove','Hand*',WR)
HA=dict(L=HA[0],R=HA[1]);GL=dict(L=GL[0],R=GL[1])
for k in 'LR':
    hnd,glv,kn,cl=(fist if k==PIPE else openh)()
    both([HA[k]],mesh(hnd,Hb,Ht,.026,760),'pink')
    for a,b in cl:both([HA[k]],tube([a-(b-a)*.25,b],[.05,.008],5),'claw',False)
    gm=mesh(glv,Hb,Ht,.028,620);both([GL[k]],gm,'leather')
    # cuff
    d=(WR-EL);d/=np.linalg.norm(d);cc=WR-d*.02
    both([GL[k]],tube([cc-d*.12,cc-d*.115,cc+d*.09,cc+d*.095],[.22,.285,.275,.20],10),'leatherL')
    gb=bvh(*gm)
    y0,z0=(.0,1.60)
    w=[(y0-.15,z0+.10),(y0+.15,z0+.115),(y0+.145,z0-.095),(y0-.155,z0-.10)]
    wb=[(y0+(a-y0)*1.18,z0+(b-z0)*1.25) for a,b in w]
    both([GL[k]],proj(gb,wb,'l',.012,0,.07),'ink',False);both([GL[k]],proj(gb,w,'l',.024,0,.07),'pink',False)
    for c,n in kn:both([GL[k]],dome(c-n*.02,n,.055,.10,5),'leatherL',False)
# ---------- pipe
psgn=1 if PIPE=='L' else -1
Part('Pipe','Hand'+PIPE,GR*A(psgn,1,1));pi=P['Pipe']
def pa(vt,col,ol=True):both([(psgn,pi)],vt,col,ol)
def posn(vt):
    v,t=vt;a=v[t]-v.mean(0)
    return (v,t) if np.einsum('ij,ij->i',a[:,0],np.cross(a[:,1],a[:,2])).sum()>0 else (v,t[:,::-1])
dn=A(0,0,-1);dn=dn-ax_*(dn@ax_);dn/=np.linalg.norm(dn)
at=lambda s:GR+ax_*s
Rb=.20;cc=at(1.72)+dn*Rb
arc=[at(-.80),at(-.35),at(.1),at(.55),at(1.0),at(1.4)]+[cc-dn*Rb*np.cos(a)+ax_*Rb*np.sin(a) for a in np.linspace(0,np.pi/2,5)]+[cc+ax_*Rb+dn*.26]
up_=tuple(np.cross(ax_,dn))
def pcol(c,n):
    o=np.tile(C['steel'],(len(c),1));o[n@(-dn)>.55]=C['steelL'];return o
pa(posn(tube(arc,[.13]*6+[.14]*6,10,True,up_)),pcol)
def ringc(a,b,r):
    d=(b-a);L=np.linalg.norm(d);d/=L;pa(posn(tube([a,a+d*.02,b-d*.02,b],[r-.02,r,r,r-.02],10,True,up_)),'coupl')
ringc(at(-.86),at(-.70),.17);ringc(at(1.47),at(1.62),.175)
e=cc+ax_*Rb;ringc(e+dn*.17,e+dn*.31,.178)
pa((lambda q:(q[0],q[1] if (fn(*q)@dn).sum()>0 else q[1][:,::-1]))(disc(e+dn*.314,dn,.115,10)),'ink',False)
def rust(s0,a0,pts,col):   # patch in (along, angle) wrapped on the tube
    v,f=tri2d([(s0+a,D(a0+b)/8) for a,b in pts],(),.05)
    w=np.cross(ax_,dn);r=.13*1.0+.009
    ang=v[:,1]*8;V=GR+ax_*v[:,:1]+r*(np.cos(ang)[:,None]*-dn+np.sin(ang)[:,None]*w)
    n=fn(V,f);m=V[f].mean(1)-GR;m-=np.outer(m@ax_,ax_)
    if (n*m).sum()<0:f=f[:,::-1]
    pa((V,f),col,False)
blob=[(-.16,-10),(-.09,-38),(-.02,-22),(.06,-45),(.12,-12),(.18,5),(.08,18),(.04,42),(-.05,20),(-.12,34)]
for s0,a0,k,col in ((.95,70,1,'rust'),(1.27,150,1,'rust'),(.62,-60,.9,'rust'),(1.15,-95,1.1,'rust'),(.8,190,.9,'rustD'),(-.5,80,.7,'rust'),(-.52,-100,.8,'rust'),(1.22,5,.7,'rustD'),(.45,120,.6,'rustD')):
    rust(s0,a0,[(a*k,b*k) for a,b in blob],col)
pb=bvh(*pi.geo(1))
ez=(e+dn*.02)*A(psgn,1,1)
for vw,s in (('l',1),('r',-1),('f',0)):
    a0=(ez[1] if vw!='f' else ez[0]);pts=[(a0-.09,ez[2]-.06),(a0-.02,ez[2]+.02),(a0+.03,ez[2]-.02),(a0+.09,ez[2]+.07),(a0+.08,ez[2]-.1),(a0,ez[2]-.13)]
    pi.add(proj(pb,pts,vw,.010,0,.06),'rust',False,False)
# scratches
for s0,a0 in ((.35,40),(.78,20),(1.05,-30),(.55,150)):rust(s0,a0,[(-.09,-3),(.09,4),(.085,9),(-.085,3)],'metalD')
# ---------- legs
HP=A(.70,.05,1.20);KN=A(.82,-.14,.80);AN=A(.80,.12,.33)
UL=side('UpperLeg','Hips',HP);LL=side('LowerLeg','UpperLeg*',KN);FT=side('Foot','LowerLeg*',AN)
ul=mesh(su(.08,cone((.70,.10,1.18),KN,.52,.40),ell((.80,-.08,1.0),(.47,.52,.40))),(.0,-.9,.2),(1.6,.9,2.0),.045,260)
ll=mesh(su(.06,cone(KN,AN+A(0,0,.08),.385,.225),ell((.80,.12,.55),(.29,.30,.24))),(.2,-.8,.0),(1.5,.7,1.4),.04,220)
both(UL,ul,'furD');both(LL,ll,'furD')
tf(UL,[((1.18,.0,1.02),(1.36,.02,.88),.10),((1.13,.22,.86),(1.28,.28,.70),.10)],'furD',(0,1,0))
for i in range(11):   # ragged fur hem at the ankle
    a=2*np.pi*i/11;r=.255;c=AN+A(0,0,.10);d=A(np.cos(a),np.sin(a),0)
    both(LL,spike(c+d*(r-.01)+A(0,0,.10),c+d*(r+.075)+A(0,0,-.12-.04*(i%2)),.10,.45,tuple(d)),'furD')
floor=half((0,0,-1),-.0)
fy=[((.72,-.30),(.76,-.66)),((.86,-.34),(.98,-.74)),((1.0,-.30),(1.20,-.66)),((1.05,-.20),(1.38,-.44))]
foot=su(.07,cone(AN,(.81,.14,.17),.19,.20),cone((.81,.17,.14),(.90,-.28,.14),.19,.20),ell((.92,-.22,.13),(.29,.26,.14)))
toes=[chain([(*a,.13),((a[0]+b[0])/2,(a[1]+b[1])/2,.145),(*b,.08)],[.105,.105,.07]) for a,b in fy]
foot=sub(su(.025,foot,*toes),lambda p:p[...,2],.01)
ft=mesh(foot,(.3,-1.0,-.05),(1.7,.6,.7),.03,760);both(FT,ft,'pink')
for a,b in fy:
    a=A(*a,.1);b=A(*b,.085);d=(b-a);d[2]=0;d/=np.linalg.norm(d)
    both(FT,tube([b+d*.01+A(0,0,.015),b+d*.08+A(0,0,.02),b+d*.20+A(0,0,-.055)],[.055,.048,.006],6),'claw')
# ---------- tail
tp=[(0,.84,1.10),(.03,1.12,.76),(.10,1.38,.50),(.22,1.66,.33),(.38,1.96,.25),(.56,2.25,.215),(.74,2.52,.20),(.90,2.76,.20),(1.02,2.98,.17)]
tr=[.215,.19,.165,.14,.118,.098,.076,.052,.012];tp=[A(*p) for p in tp];names=['Tail']+['TailSegment%d'%i for i in range(1,8)]
for i,n_ in enumerate(names):
    Part(n_,'Hips' if i==0 else names[i-1],tp[i]);a,b=tp[i],tp[i+1];d=(b-a);L=np.linalg.norm(d);d/=L
    if i==0:a=a-d*.12
    k=.9 if i else 1
    pts=[a-d*tr[i]*.45,a,b-d*.0,b+d*tr[i+1]*.35] if i<7 else [a-d*tr[i]*.45,a,b]
    rs=[tr[i]*.55,tr[i],tr[i+1]*1.07,tr[i+1]*.55] if i<7 else [tr[i]*.55,tr[i],tr[i+1]]
    P[n_].add(posn(tube(pts,rs,8)),lambda c,n:np.where((n[:,2:]<-.35),C['pinkD'],C['pink']))
    if i:   # joint crease
        P[n_].add(posn(tube([a-d*.008,a+d*.012],[tr[i]*1.03]*2,8,False)),'noseD',False)
for i in range(7):   # fur tuft round tail root
    a=np.pi*(-.08+1.16*i/6);c=A(np.cos(a)*.21,.90,1.12+np.sin(a)*.17)
    P['Hips'].add(spike(c+A(0,-.05,.05),c+A(np.cos(a)*.05,.17,-.13),.085,.4,(np.cos(a),.4,np.sin(a))),'furD')
# ---------- outlines
def hull(p,k=OUT):
    V=[];F=[];o=0
    for v,t,_,ol in p.sh:
        if not ol:continue
        q=np.round(v,4);u,ix=np.unique(q,axis=0,return_inverse=True);ix=ix.ravel();t2=ix[t]
        t2=t2[(t2[:,0]!=t2[:,1])&(t2[:,1]!=t2[:,2])&(t2[:,0]!=t2[:,2])]
        a=u[t2];N=np.zeros_like(u);fnn=fn(u,t2)
        for i in range(3):
            e1=a[:,(i+1)%3]-a[:,i];e2=a[:,(i+2)%3]-a[:,i]
            w=np.arccos(np.clip((e1*e2).sum(1)/(np.linalg.norm(e1,axis=1)*np.linalg.norm(e2,axis=1)+1e-12),-1,1))
            np.add.at(N,t2[:,i],fnn*w[:,None])
        N/=np.linalg.norm(N,axis=1,keepdims=True)+1e-9
        # keep a constant wall thickness on hard corners (capped)
        dm=np.ones(len(u));
        for i in range(3):np.minimum.at(dm,t2[:,i],(N[t2[:,i]]*fnn).sum(1))
        kk=k/np.clip(dm,.6,1)
        V.append(u+N*kk[:,None]);F.append(t2[:,::-1]+o);o+=len(u)
    return (np.concatenate(V),np.concatenate(F)) if V else None
out={}
for n_,p in P.items():
    V=[];F=[];K=[];o=0
    for v,t,c,_ in p.sh:V.append(v);F.append(t+o);K.append(c);o+=len(v)
    out[n_]=dict(parent=p.parent,pivot=p.pivot,V=np.concatenate(V),F=np.concatenate(F),C=np.concatenate(K),hull=hull(p))
pickle.dump(out,open('parts.pkl','wb'))
allV=np.concatenate([o['V'] for o in out.values()]);print('bounds',allV.min(0).round(2),allV.max(0).round(2))
print('tris',sum(len(o['F']) for o in out.values()),'hull',sum(len(o['hull'][1]) for o in out.values() if o['hull']))
print({k:len(o['F']) for k,o in out.items()})
