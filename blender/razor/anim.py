import numpy as np
from scipy.interpolate import PchipInterpolator, CubicSpline
from scipy.ndimage import maximum_filter1d, gaussian_filter1d
from export import build, write
M=build(); names=list(M); par={n:M[n]['parent'] for n in names}; PV={n:M[n]['pivot'] for n in names}
LV={}
for n in names:
    m=M[n]; v=[m['V']]+([m['OV']] if m['OV'] is not None else []); v=np.unique(np.round(np.concatenate(v),4),axis=0); LV[n]=v
from scipy.spatial import ConvexHull
HV={n:LV[n][ConvexHull(LV[n]).vertices] for n in names}   # hull points are enough for floor tests
r=np.radians
def Rx(a): c,s=np.cos(r(a)),np.sin(r(a)); return np.array([[1,0,0],[0,c,-s],[0,s,c]])
def Ry(a): c,s=np.cos(r(a)),np.sin(r(a)); return np.array([[c,0,s],[0,1,0],[-s,0,c]])
def Rz(a): c,s=np.cos(r(a)),np.sin(r(a)); return np.array([[c,-s,0],[s,c,0],[0,0,1]])
unit=lambda v:v/np.linalg.norm(v)
def quat(R):
    K=np.array([[R[0,0]-R[1,1]-R[2,2],0,0,0],[R[0,1]+R[1,0],R[1,1]-R[0,0]-R[2,2],0,0],[R[0,2]+R[2,0],R[1,2]+R[2,1],R[2,2]-R[0,0]-R[1,1],0],[R[2,1]-R[1,2],R[0,2]-R[2,0],R[1,0]-R[0,1],R.trace()]])/3
    w,v=np.linalg.eigh(K); return v[:,-1]
def slerpR(A,B,w):
    if w<=0: return A
    if w>=1: return B
    a,b=quat(A),quat(B); b=b if a@b>0 else -b; q=unit(a*(1-w)+b*w); x,y,z,s=q
    return np.array([[1-2*(y*y+z*z),2*(x*y-z*s),2*(x*z+y*s)],[2*(x*y+z*s),1-2*(x*x+z*z),2*(y*z-x*s)],[2*(x*z-y*s),2*(y*z+x*s),1-2*(x*x+y*y)]])
TAIL=['Tail']+['TailSegment%d'%i for i in range(2,9)]
class P(dict):
    def __missing__(s,k): return 1.0 if k=='ik' else 0.0
def solve(p):
    """pose parameters -> local rotation per node + hips translation offset"""
    L={}; g=p.__getitem__ if isinstance(p,P) else P(p).__getitem__
    L['Hips']=Ry(g('hyaw'))@Rx(g('hp'))@Rz(g('hr')); off=np.array([g('hx'),g('hy'),g('hz')])
    L['Torso']=Ry(g('ty'))@Rx(g('tp'))@Rz(g('tr')); L['Head']=Ry(g('ny'))@Rx(g('np'))@Rz(g('nr')); L['Jaw']=Rx(g('jaw'))
    for S,m in (('L',1),('R',-1)):
        L['Eyelid'+S]=Rx(-g('lid')); L['Brow'+S]=Rx(-g('brow')*.35)@Rz(m*g('brow')*.5); L['Eye'+S]=Ry(g('ey'))
        L['Ear'+S]=Ry(m*g('ear'+S))@Rx(-.6*g('ear'+S)-g('earb'))
        a='a'+S; L['UpperArm'+S]=Ry(g(a+'y'))@Rx(-g(a+'f'))@Rz(m*g(a+'o'))@Ry(-m*g(a+'t')); L['LowerArm'+S]=Ry(-m*g(a+'i'))@Rx(-g(a+'e')); L['Hand'+S]=Rx(g(a+'w'))@Rz(m*g(a+'v'))
    HP=PV['Hips']+off; HR=L['Hips']; w=np.clip(g('ik'),0,1)
    for S,m in (('L',1),('R',-1)):
        l='l'+S; f='f'+S
        U=Rx(-g(l+'f'))@Rz(m*g(l+'o'))@Ry(m*g(l+'t')); K=Rx(g(l+'k')); A=Rx(g(l+'a'))
        if w>0:
            h0,k0,a0=PV['UpperLeg'+S],PV['LowerLeg'+S],PV['Foot'+S]; FW=Ry(g(f+'y')+g('hyaw'))@Rx(g(f+'p'))
            low=(HV['Foot'+S]@FW.T)[:,1].min(); T=np.array([a0[0]+g(f+'x'),-low+.004+max(0,g(f+'l'))+g(f+'e'),a0[2]+g(f+'z')])
            h=HP+HR@(h0-PV['Hips']); d=T-h; L1,L2=np.linalg.norm(k0-h0),np.linalg.norm(a0-k0); D=np.linalg.norm(d); mx=.992*(L1+L2)
            if D>mx: d=d*mx/D; D=mx
            if D<.35*(L1+L2): d=d*(.35*(L1+L2))/D; D=.35*(L1+L2)
            e=d/D; b0=unit(a0-h0); pole0=(k0-h0)-b0*((k0-h0)@b0); pole=Ry(g('hyaw'))@unit(unit(pole0)+[0,0,.8]); pole=pole+HR@np.array([0,0,.6]); pole=unit(pole-e*(pole@e))
            ca=(L1*L1+D*D-L2*L2)/(2*L1*D); kn=e*L1*ca+pole*L1*np.sqrt(max(0,1-ca*ca))
            fr=lambda a,n:np.stack([unit(a),n,np.cross(unit(a),n)],1); n0=unit(np.cross(a0-h0,k0-h0)); n1=unit(np.cross(d,kn))
            UW=fr(kn,n1)@fr(k0-h0,n0).T; LW=fr(d-kn,n1)@fr(a0-k0,n0).T
            U=slerpR(U,HR.T@UW,w); K=slerpR(K,UW.T@LW,w); A=slerpR(A,LW.T@FW,w)
        L['UpperLeg'+S],L['LowerLeg'+S],L['Foot'+S]=U,K,A
    for i,n in enumerate(TAIL):
        ph=2*np.pi*g('twph')-i*.62; k=.35+.65*i/7
        yaw=(g('tyb') if i==0 else g('tys'))+g('twa')*k*np.sin(ph); pit=(g('tb')+g('tfix') if i==0 else g('tc'))+g('twp')*k*np.cos(ph)
        L[n]=Ry(yaw)@Rx(pit)
    return L,off
def fk(L,off):
    W={}
    for n in names:
        R=L.get(n); q=par[n]
        if q is None: W[n]=(R,PV[n]+off)
        else: A,t=W[q]; W[n]=(A if R is None else A@R,t+A@(PV[n]-PV[q]))
    return W
def lows(W,sel): return min((W[n][0][1]@HV[n].T).min()+W[n][1][1] for n in sel)
TL=set(TAIL); WR={'Wrench','WrenchJaw','WrenchScrew'}; BODY=[n for n in names if n not in TL and n not in WR]
def keys(T,ks,extra=None):
    ch=set(k for _,p in ks for k in p); t=np.array([a for a,_ in ks],float); tt=np.r_[t[0]-1,t,t[-1]+1]; I={}
    for c in ch: v=np.array([P(p)[c] for _,p in ks],float); I[c]=PchipInterpolator(tt,np.r_[v[0],v,v[-1]])
    def f(s):
        p=P({c:float(I[c](s)) for c in ch})
        if extra:
            for k,v in extra(s).items(): p[k]=p[k]+v
        return p
    return f
def bake(name,T,f,loop=False,extras=None):
    n=int(round(T*30))+1; pp=[f(i/30) if not(loop and i==n-1) else f(0.) for i in range(n)]
    hy=np.zeros(n); tf=np.zeros(n)
    def sm(x,s): 
        md='wrap' if loop else 'nearest'; y=x[:-1] if loop else x; z=gaussian_filter1d(maximum_filter1d(y,5,mode=md),s,mode=md); return np.r_[z,z[0]] if loop else z
    for it in range(8):
        need=np.zeros(n); tn=np.zeros(n)
        for i,p in enumerate(pp):
            q=P(p); q['hy']+=hy[i]; q['tfix']=tf[i]; L,o=solve(q); W=fk(L,o); need[i]=max(0,(.012 if P(p)["ik"]<1 else .004)-lows(W,BODY)); lo=lows(W,TAIL); tn[i]=max(0,.05-lo)
        if need.max()<=.004 and tn.max()<=.045: break
        if need.max()>.004: hy+=sm(need,.8)
        tf+=sm(np.minimum(tn*14,9),1.0)
    fe={'L':np.zeros(n),'R':np.zeros(n)}
    def full(i): q=P(pp[i]); q['hy']+=hy[i]; q['tfix']=tf[i]; q['fLe']=fe['L'][i]; q['fRe']=fe['R'][i]; return solve(q)
    def lerpL(a,b,u): return {k:slerpR(a[0][k],b[0][k],u) for k in a[0]},a[1]*(1-u)+b[1]*u
    for it in range(9):   # the game interpolates between 30 fps keys: test in between as well
        LL=[full(i) for i in range(n)]; bad=0; add={'L':np.zeros(n),'R':np.zeros(n)}; ah=np.zeros(n)
        for i in range(n-1):
            for u in (.2,.4,.6,.8):
                W=fk(*lerpL(LL[i],LL[i+1],u))
                for S_ in 'LR':
                    d=.0015-lows(W,['Foot'+S_])
                    if d>0:
                        bad=max(bad,d)
                        for j in (i,i+1):
                            if pp[j]['ik']>.6: add[S_][j]=max(add[S_][j],d*1.15)
                            else: ah[j]=max(ah[j],d*1.15)
        if bad<.0008: break
        for S_ in 'LR':
            if loop: add[S_][0]=add[S_][-1]=max(add[S_][0],add[S_][-1])
            fe[S_]+=add[S_]
        hy+=ah
    rot={n_:[] for n_ in names}; H=[]; Ws=[]
    for i,p in enumerate(pp):
        L,o=full(i); Ws.append(fk(L,o)); H.append(PV['Hips']+o)
        for k in L: rot[k].append(quat(L[k]))
    R={}
    for k,v in rot.items():
        if not v: continue
        v=np.array(v)
        for i in range(1,n):
            if v[i]@v[i-1]<0: v[i]=-v[i]
        R[k]=v
    H=np.array(H)-0*PV['Hips']; mb=min(lows(W,BODY) for W in Ws); mf=min(lows(W,['FootL','FootR']) for W in Ws); mt=min(lows(W,TAIL) for W in Ws); mw=min(lows(W,WR) for W in Ws)
    dy=np.abs(np.diff(H[:,1])); jerk=np.abs(np.diff(H[:,1],2)).max()
    seam=max(1-abs(R[k][0]@R[k][-1]) for k in R) if loop else None
    print(f"{name:17s} n={n:3d} feet {mf:+.3f} body {mb:+.3f} tail {mt:+.3f} wrench {mw:+.3f} | hip dy/frame {dy.max():.3f} jerk {jerk:.3f} lift {hy.max():.2f} footfix {max(fe['L'].max(),fe['R'].max()):.3f} tailfix {tf.max():.0f}"+(f" seam {seam:.1e}" if loop else ''))
    return dict(n=n,rot=R,hips=H,W=Ws,extras=dict(loop=loop,seconds=T,suggestedBlendIn=0.1,**(extras or {})))
C={}; pi2=2*np.pi; S=lambda x:np.sin(pi2*x); 
def D(*a,**k):
    o={}
    for x in a: o.update(x)
    o.update(k); return o
# ------------------------------------------------ Idle
STAND=dict(hy=-.03,tp=2,aLe=6,aRe=4,aRo=2,twa=2.0,lid=0)
def idle_x(t):
    u=t/2; return dict(hx=.13*S(u),hr=-2.5*S(u),tr=3.2*S(u-.04),hy=-.035*(1-np.cos(2*pi2*u))/2,tp=1.6*S(2*u-.1),hyaw=2*S(u+.1),
      aLf=4*S(u-.12),aRf=-3*S(u-.1),aLo=2*S(u),aRo=2*S(u+.5),aLe=4*S(2*u),aLw=6*S(2*u-.2),aLv=5*S(u),aRw=2.5*S(2*u-.15),twph=u,twa=3.5,twp=1.2)
IDK=[(0,D(STAND)),(.22,D(STAND,ny=16,np=-3,ey=8,earL=6)),(.40,D(STAND,ny=14,np=2,ey=8,earL=-4,earR=8)),(.56,D(STAND,ny=-6,np=-2,ey=-6,lid=6)),(.74,D(STAND,ny=-20,np=1,nr=4,ey=-8,earR=-5,aRe=9)),(1.02,D(STAND,ny=-17,np=4,nr=3,ey=-8,jaw=0)),
 (1.12,D(STAND,ny=-15,np=1,jaw=9,ey=-4)),(1.22,D(STAND,ny=-9,np=3,jaw=1)),(1.32,D(STAND,ny=2,np=-1,jaw=8,earL=9,earR=9)),(1.46,D(STAND,ny=5,np=5,jaw=0,lid=5)),(1.62,D(STAND,ny=-4,np=-4,ey=5)),(1.82,D(STAND,ny=6,np=1,earL=-5)),(2.0,D(STAND))]
C['Idle']=bake('Idle',2.0,keys(2,IDK,idle_x),True)
IDLE0=D(STAND); 
for k,v in idle_x(0).items(): IDLE0[k]=IDLE0.get(k,0)+v
# ------------------------------------------------ run cycles
def per(ks):
    ks=ks+[(1,ks[0][1])]; x,y=zip(*ks); s=CubicSpline(x,y,bc_type='periodic'); return lambda p:float(s(p%1))
def legc(St,h,back=1.0):
    z=per([(0,St),(.17,0),(.34,-St*back),(.46,-St*1.12*back),(.62,-St*.35),(.80,St*.85),(.92,St*1.12)])
    l=per([(0,.0),(.17,-.02),(.34,.0),(.46,h*.62),(.60,h),(.78,h*.62),(.92,h*.16)])
    p=per([(0,-10),(.10,0),(.22,8),(.34,42),(.46,66),(.60,52),(.78,8),(.92,-14)])
    return lambda q:(z(q),max(0,l(q)),p(q))
RN=legc(1.08,1.12); SP=legc(1.34,1.35)
def runpose(ph,leg,bob,lean,tl,head,arm,arme,hy,tw,tail,z0=0):
    a=leg(ph); b=leg(ph+.5); s=S(ph+.06); w2=np.cos(2*pi2*(ph-.03))
    p=dict(fLz=a[0]+z0,fLl=a[1],fLp=a[2],fRz=b[0]+z0,fRl=b[1],fRp=b[2],fLx=-.42,fRx=.42,fLy=-14,fRy=14,
     hy=hy-bob*np.cos(2*pi2*(ph-.14)),hp=lean+2*w2,hyaw=-tw*np.cos(pi2*(ph-.02)),hr=3*S(ph-.05),tp=tl-3*w2,ty=2.1*tw*np.cos(pi2*(ph-.02)),tr=-3*S(ph-.05),
     np=head+4*np.cos(2*pi2*(ph-.16)),ny=-1.1*tw*np.cos(pi2*(ph-.02)),nr=2*S(ph),
     aLf=-arm*np.cos(pi2*(ph-.02))+6,aRf=arm*.9*np.cos(pi2*(ph-.02))+4,aLo=9+3*s,aRo=11-3*s,aLe=arme-24*np.cos(pi2*(ph-.10)),aRe=arme*.8+18*np.cos(pi2*(ph-.10)),aLw=8*S(ph),aRw=8+4*S(2*ph),
     twph=ph,jaw=3+2*w2,earb=-6-3*w2)
    p.update(tail); return p
nrun=lambda ph:runpose(ph,RN,.10,13,11,-16,48,46,-.20,8,dict(tb=30,tc=-3,twa=7,twp=3))
sprint=lambda ph:runpose(ph,SP,.11,25,17,-30,66,62,-.30,9,dict(tb=33,tc=-7,twa=4.5,twp=2.5,lid=4,jaw=7))
C['NormalRun']=bake('NormalRun',.6,lambda t:P(nrun(t/.6)),True,dict(inPlace=True))
C['MaxSpeedSprint']=bake('MaxSpeedSprint',.4,lambda t:P(sprint(t/.4)),True,dict(inPlace=True))
SPR0=sprint(0.)
# ------------------------------------------------ SuddenBoost
comp=dict(hy=-.95,hz=-.12,hp=26,tp=24,np=-34,aLf=-78,aRf=-62,aLo=16,aRo=18,aLe=4,aRe=0,aRw=18,fLz=.35,fRz=-.45,fRp=22,fLx=-.2,fRx=.2,tb=22,tc=2,jaw=4,lid=-3,earb=-14)
push=dict(hy=.0,hz=.30,hp=38,tp=14,np=-40,aLf=55,aRf=-55,aLo=14,aRo=22,aLe=30,aRe=10,aRw=22,fLz=.95,fLl=.85,fLp=5,fRz=-1.05,fRp=52,fLx=-.35,fRx=.35,tb=30,tc=-7,jaw=14,lid=8,earb=-18)
fly=dict(hy=.04,hz=.26,hp=36,tp=16,np=-38,aLf=70,aRf=-66,aLo=14,aRo=20,aLe=42,aRe=18,aRw=20,fLz=1.25,fLl=.42,fLp=-6,fRz=-1.35,fRl=.75,fRp=62,fLx=-.4,fRx=.4,tb=30,tc=-8,jaw=12,lid=8,earb=-16)
C['SuddenBoost']=bake('SuddenBoost',.8,keys(.8,[(0,IDLE0),(.12,D(comp,hy=-.6,hp=16,aLf=-40,aRf=-30)),(.25,comp),(.31,D(comp,hy=-.98)),(.42,push),(.54,fly),(.8,SPR0)],lambda t:dict(twph=t*1.6)),False,dict(inPlace=True,launchAt=.36))
# ------------------------------------------------ air family
AIR=dict(ik=0,hy=.30,hp=8,tp=8,np=-10,lLf=48,lLk=52,lLo=4,lLa=22,lRf=6,lRk=48,lRo=4,lRa=30,aLf=52,aLo=62,aLe=22,aRf=34,aRo=56,aRe=20,aRw=10,tb=26,tc=-2,twa=5,twp=3,jaw=6,lid=8,earb=-6)
C['Jump']=bake('Jump',.5,keys(.5,[(0,IDLE0),(.13,dict(hy=-.74,hp=20,tp=20,np=-22,aLf=-50,aRf=-42,aLo=14,aRo=16,aLe=12,aRe=8,tb=14)),(.17,dict(hy=-.74,hp=20,tp=19,np=-24,aLf=-46,aRf=-38,aLo=16,aRo=18,aLe=14,aRe=8,tb=16)),
 (.29,dict(hy=.20,hp=6,tp=-4,np=-16,aLf=120,aRf=95,aLo=22,aRo=26,aLe=22,aRe=16,fLp=46,fRp=46,fLz=-.1,fRz=-.1,tb=-6,tc=-3,lid=8,lLf=-8,lRf=-12,lLk=-8,lRk=-8,lLa=40,lRa=40,jaw=8)),
 (.38,D(AIR,ik=.0,hy=.36,aLf=112,aRf=88,aLo=36,aRo=36,lLf=36,lLk=60,lRf=-4,lRk=36,tb=4,tc=-5)),(.5,AIR)],lambda t:dict(twph=t*1.4)),False,dict(takeoffAt=.24))
def tuck(**k): return D(dict(ik=0,hy=.42,hp=22,tp=26,np=-14,lLf=104,lLk=98,lLa=24,lRf=96,lRk=104,lRa=24,lLo=8,lRo=8,aLf=48,aLo=26,aLe=70,aRf=30,aRo=34,aRe=48,tb=34,tc=6,tys=9,lid=9,jaw=12,earb=-10),**k)
C['DoubleJump']=bake('DoubleJump',.6,keys(.6,[(0,AIR),(.10,D(AIR,hyaw=-26,ty=-18,aLf=20,aLo=78,aRf=10,aRo=72,lLf=60,lRf=30,lLk=70,lRk=66,hy=.34)),(.26,tuck(hyaw=130,ty=16,aLo=60,aRo=62,aLe=36,aRe=26)),(.38,tuck(hyaw=262,ty=14,tys=11)),(.49,D(AIR,hyaw=346,ty=6,aLo=84,aRo=80,aLf=30,aRf=20,tys=5,hy=.36)),(.6,D(AIR,hyaw=360))],lambda t:dict(twph=t*2)),False)
LANDP=dict(ik=0,hy=.42,hp=4,tp=6,np=2,lLf=26,lLk=6,lLo=8,lLa=-8,lRf=14,lRk=6,lRo=8,lRa=-4,aLf=46,aLo=70,aLe=16,aRf=36,aRo=62,aRe=14,aRw=10,tb=34,tc=2,lid=10,jaw=8,earb=-4)
sq=dict(hy=-1.18,hz=-.18,hp=24,tp=27,np=-30,aLf=34,aLo=72,aLe=18,aRf=28,aRo=62,aRe=16,aRw=4,fLx=.16,fRx=-.16,fLz=.12,fRz=-.06,tb=30,tc=5,jaw=12,lid=-4,earb=12)
C['Landing']=bake('Landing',.7,keys(.7,[(0,LANDP),(.07,D(LANDP,ik=1,hy=.10,fLx=.16,fRx=-.16,fLz=.12,fRz=-.06,tb=36)),(.21,sq),(.27,D(sq,hy=-1.2,tb=8,tc=1)),(.42,dict(hy=-.45,hp=10,tp=17,np=-16,aLf=26,aLo=38,aLe=22,aRf=16,aRo=34,aRe=16,fLx=.1,fRx=-.1,fLz=.08,fRz=-.04,tb=-2,tc=-2)),(.56,dict(hy=.0,hp=-2,tp=0,np=2,aLf=4,aLo=12,aLe=10,aRf=2,aRo=12,aRe=8,fLx=.03,fRx=-.03,tb=6)),(.7,IDLE0)],lambda t:dict(twph=t*1.4)),False,dict(contactAt=.07))
# ------------------------------------------------ Slide
sl=dict(ik=0,hy=-1.5,hz=-.10,hp=-34,tp=-6,np=34,ty=-10,lLf=24,lLk=-36,lLo=4,lLa=-14,lRf=30,lRk=72,lRo=34,lRt=-80,lRa=30,aLf=34,aLo=84,aLe=2,aRf=-4,aRo=86,aRe=16,aRw=-10,tb=62,tc=-3,lid=9,jaw=9,earb=-14,twa=4)
C['Slide']=bake('Slide',1.0,keys(1,[(0,nrun(0.)),(.10,dict(ik=.4,hy=.24,hp=8,tp=10,np=-10,lLf=40,lLk=30,lRf=30,lRk=60,fLl=.5,fRl=.7,fLz=.7,fRz=-.2,aLf=50,aLo=44,aRf=10,aRo=50,aLe=30,aRe=24,tb=20,lid=6)),(.21,D(sl,hy=-.72,hp=-22,lLf=34,lRf=38,lRk=70,lRt=-30)),(.34,sl),(.42,D(sl,hp=-38,tp=-9,np=38,aLf=48,aLo=92)),(.7,D(sl,hp=-33,aLf=30,aLo=76,aRo=94,tp=-4)),(1,D(sl,hp=-35))],
 lambda t:dict(twph=t*2.2,tr=2.2*S(t*3)*min(1,t*3),aLo=5*S(t*3.1)*min(1,t*3),aRo=4*S(t*2.7+.2)*min(1,t*3))),False,dict(contactAt=.32))
# ------------------------------------------------ LosingBalance -> Falling
TIP=dict(hy=.0,hz=.42,hx=.05,hp=34,tp=22,np=-28,nr=-6,aLf=-330,aLo=36,aLe=8,aRf=-318,aRo=34,aRe=8,aRw=12,fLp=42,fRp=30,fLz=-.05,fRz=-.7,fRl=.55,tb=24,tc=4,tys=5,jaw=20,lid=22,brow=22,earb=-16)
C['LosingBalance']=bake('LosingBalance',1.0,keys(1,[(0,IDLE0),(.16,dict(hx=.30,hr=-11,tr=-13,nr=12,hy=-.05,aLf=-50,aLo=62,aRf=40,aRo=70,aLe=6,aRe=8,fRl=.25,fRp=12,fRx=.15,tb=12,tys=-9,lid=16,brow=15,jaw=10,ty=8)),
 (.36,dict(hx=.42,hr=-15,tr=-17,nr=18,ny=10,hy=-.12,aLf=-140,aLo=58,aRf=-60,aRo=78,aLe=4,aRe=14,fRl=.55,fRx=1.25,fRz=.42,fRp=6,fLp=6,tb=18,tys=11,lid=22,brow=20,jaw=16,ty=-8)),
 (.56,dict(hx=.02,hr=9,tr=15,nr=-14,ny=-8,hy=-.22,aLf=-230,aLo=66,aRf=-150,aRo=60,aLe=10,aRe=4,fRl=.0,fRx=1.0,fRz=.42,fLp=14,tb=14,tys=-12,lid=22,brow=20,jaw=18,ty=10,tp=-10)),
 (.78,dict(hx=-.02,hr=3,tr=-5,hy=-.10,hz=.12,hp=6,tp=2,np=-6,nr=6,aLf=-290,aLo=48,aRf=-240,aRo=54,aLe=8,aRe=6,fRl=.42,fRx=.5,fRz=-.05,fRp=22,fLp=16,tb=22,tys=9,lid=24,brow=22,jaw=20)),(1,TIP)],lambda t:dict(twph=t*3,twa=7*min(1,t*4))),False)
FL=dict(ik=0,hy=.35,hp=58,tp=12,np=-46,aLf=146,aLo=26,aLe=4,aRf=128,aRo=30,aRe=6,aRw=30,lLf=12,lLk=24,lRf=2,lRk=34,lLa=34,lRa=34,lLo=8,lRo=8,tb=10,tc=2,jaw=26,lid=26,brow=24,earb=-20)
TIPn=D(TIP,aLf=30,aRf=42)
def fall_x(t):
    u=(t-.4)/.4; e=min(1,max(0,t/.3)); e=e*e*(3-2*e); return dict(lLf=e*24*S(u),lRf=-e*26*S(u),lLk=e*20*S(u+.2),lRk=-e*18*S(u+.25),aLf=e*16*S(u+.1),aRf=-e*15*S(u+.1),aLo=e*14*S(u+.35),aRo=e*13*S(u-.1),hr=e*5*S(u),tr=e*4*S(u+.2),nr=e*4*S(u+.5),jaw=e*3*S(2*u),twph=(t-.4)/.4+1,twa=13*e,twp=6*e,hy=.04*e*S(u+.3))
C['Falling']=bake('Falling',.8,keys(.8,[(0,TIPn),(.14,D(FL,ik=.25,hp=46,hy=.2,aLf=92,aRf=88)),(.32,FL),(.8,FL)],fall_x),False,dict(loopFrom=.4,loopTo=.8))
# ------------------------------------------------ PanickedLookBack
def pan(t):
    u=t/1.2; p=P(runpose((t/.4)%1,RN,.09,12,8,-12,50,60,-.2,8,dict(tb=52,tc=-7.5,twa=0,twp=0)))
    lk=(1-np.cos(pi2*u))/2; lk=lk**.6; sh=S(6*u)
    add=dict(ny=80*lk,ty=34*lk,np=8*lk+3*sh,nr=8*lk,ey=18*lk,jaw=20+7*S(6*u+.1),lid=24,brow=24,earL=12*S(9*u),earR=12*S(9*u+.4),aLo=18+12*S(3*u),aRo=16+10*S(3*u+.3),aLf=14*S(6*u),aRf=10*S(6*u+.4),tyb=9*S(5*u)+4*S(12*u),tys=1.6*S(12*u+.2),aLv=18*S(6*u))
    for k,v in add.items(): p[k]=p[k]+v
    return p
C['PanickedLookBack']=bake('PanickedLookBack',1.2,pan,True,dict(inPlace=True))
# ------------------------------------------------ Grapple (left hand throws, the wrench stays in the right)
hang=lambda **k:D(dict(ik=0,hy=.5,aRo=18,aRe=14,aRw=8,lid=8,earb=-10),**k)
C['Grapple']=bake('Grapple',1.6,keys(1.6,[(0,IDLE0),(.16,dict(hy=-.18,ty=22,tp=8,np=-4,ny=-16,aLf=-26,aLo=14,aLe=62,aLi=30,aRf=12,aRo=10,aRe=10,fLz=-.25,fRz=.2)),(.32,dict(hy=-.24,ty=30,tp=-8,np=-14,ny=-26,aLf=118,aLo=34,aLe=92,aRf=24,aRo=22,aRe=16,fLz=-.4,fRz=.3,fLp=14,tb=6)),
 (.44,dict(hy=-.02,hp=8,ty=-24,tp=14,np=-34,ny=18,aLf=158,aLo=4,aLe=4,aRf=-34,aRo=22,aRe=14,fLz=-.4,fRz=.45,fLp=36,tb=12,jaw=10)),
 (.62,hang(hp=48,tp=10,np=-44,ty=-12,ny=8,aLf=196,aLo=-4,aLe=-14,aRf=-40,aRo=30,lLf=-14,lLk=6,lLa=38,lRf=-20,lRk=16,lRa=38,tb=-8,tc=-5,hy=.62)),(.80,hang(hp=36,tp=8,np=-34,ty=-10,aLf=198,aLo=-4,aLe=-16,aRf=-24,aRo=34,lLf=12,lLk=34,lLa=34,lRf=2,lRk=44,lRa=34,tb=-2,tc=-3,hy=.6)),
 (1.0,hang(hp=2,tp=22,np=-18,ty=-8,aLf=192,aLo=-4,aLe=-12,aRf=26,aRo=26,aRe=40,lLf=98,lLk=88,lLa=20,lRf=90,lRk=94,lRa=20,tb=30,tc=5,hy=.5)),
 (1.2,hang(hp=-42,tp=10,np=22,ty=-8,aLf=168,aLo=-2,aLe=-10,aRf=48,aRo=36,lLf=62,lLk=-18,lLa=6,lRf=50,lRk=-10,lRa=6,tb=54,tc=3,hy=.55,jaw=12)),
 (1.38,hang(hp=-22,tp=8,np=8,aLf=128,aLo=36,aLe=8,aRf=44,aRo=52,lLf=44,lLk=0,lRf=30,lRk=4,tb=50,tc=2,hy=.52)),(1.6,LANDP)],lambda t:dict(twph=t*1.5,twa=5)),False,dict(inPlace=True,throwAt=.44,attachAt=.55,releaseAt=1.3,throwHand='HandL'))
# ------------------------------------------------ DirtyDash
low1=dict(hy=-.62,hp=16,tp=22,np=-26,aLf=26,aLo=2,aLe=78,aRf=10,aRo=2,aRe=62,aRw=10,fLx=.05,fRx=-.05,tb=16,tc=0,lid=-6,earb=-12,jaw=0)
low2=dict(hy=-.74,hz=-.12,hp=26,tp=26,np=-38,ty=-16,ny=12,aLf=34,aLo=10,aLe=70,aRf=-26,aRo=16,aRe=56,aRw=12,fLz=.28,fRz=-.95,fRp=34,fLx=-.05,fRx=.1,tb=24,tc=-2,lid=-6,earb=-18)
DR=legc(1.12,.85)
def dashleg(t):
    ph=.62+(t-.45)/.40*1.0; a=DR(ph); b=DR(ph+.5); return dict(fLz=a[0],fLl=a[1],fLp=a[2],fRz=b[0],fRl=b[1],fRp=b[2])
dash=dict(hy=-.62,hz=.12,hp=32,tp=22,np=-42,ty=-24,ny=20,aLf=-52,aLo=20,aLe=16,aRf=28,aRy=-28,aRo=8,aRe=66,aRw=30,fLx=-.35,fRx=.35,tb=30,tc=-8,lid=-2,earb=-20,jaw=8)
strike0=dict(hy=-.52,hz=.10,hp=18,tp=18,np=-28,ty=-46,ny=40,aLf=-20,aLo=34,aLe=30,aRf=112,aRy=-66,aRe=30,aRw=62,fLz=.95,fRz=-.75,fRp=26,fLx=-.05,fRx=0,tb=30,tc=-4,tys=5,lid=2,jaw=10)
strike1=dict(hy=-.56,hz=.26,hp=20,tp=17,np=-26,ty=8,ny=-6,aLf=-46,aLo=40,aLe=24,aRf=122,aRy=-10,aRe=-14,aRw=72,fLz=.95,fRz=-.8,fRp=36,fLx=-.05,fRx=0,tb=32,tc=-6,tys=-3,lid=6,jaw=18)
strike2=dict(hy=-.56,hz=.24,hp=18,tp=18,np=-24,ty=40,ny=-34,aLf=-56,aLo=34,aLe=30,aRf=116,aRy=42,aRe=4,aRw=62,fLz=.95,fRz=-.75,fRp=34,fLx=-.05,fRx=0,tb=30,tc=-5,tys=-8,lid=4,jaw=14)
dk=keys(1.3,[(0,IDLE0),(.17,low1),(.25,D(low1,hy=-.66)),(.40,low2),(.45,D(low2,hy=-.76)),(.53,dash),(.76,D(dash,ty=-34,aRy=-44)),(.86,strike0),(.95,strike1),(1.03,strike2),(1.14,dict(hy=-.34,hz=-.06,hp=4,tp=8,np=-8,ty=20,ny=-16,aLf=20,aLo=26,aLe=50,aRf=38,aRy=14,aRe=52,aRw=30,fLz=.5,fLl=.22,fRz=-.75,fRp=10,tb=16,tys=-3,lid=8)),(1.3,D(IDLE0,hy=-.16,tp=9,np=-8,aLf=14,aLe=34,aRf=8,aRe=30,aRw=6,fLz=.12,fRz=-.22))])
def dd(t):
    p=dk(t); w=np.clip((t-.44)/.07,0,1)*np.clip((.90-t)/.08,0,1); w=w*w*(3-2*w)
    if w>0:
        for k,v in dashleg(t).items(): p[k]=p[k]*(1-w)+v*w
    p['twph']=t*2; p['twa']=p['twa']+3; return p
C['DirtyDash']=bake('DirtyDash',1.3,dd,False,dict(inPlace=True,dashFrom=.45,dashTo=.85,hitAt=.95))
# ------------------------------------------------ WrenchSlam: hop, overhead blow, wrench rings off the floor
ws_a=dict(hy=-.42,hz=-.14,hp=8,tp=12,np=-14,ty=-16,ny=14,aLf=30,aLo=14,aLe=50,aRf=-34,aRo=18,aRe=34,aRw=10,fLz=.22,fRz=-.45,fRp=16,tb=14,lid=-5,earb=-10)
ws_b=dict(hy=-.10,hz=-.16,hp=-9,tp=-15,np=16,ty=-20,ny=16,aLf=88,aLo=22,aLe=14,aRf=176,aRo=12,aRe=48,aRw=6,fLz=.45,fRz=-.5,fRp=22,tb=4,tc=-2,lid=6,jaw=10,earb=-8)
ws_c=dict(hy=.42,hz=.02,hp=-6,tp=-19,np=18,ty=-14,ny=12,aLf=104,aLo=34,aLe=10,aRf=194,aRo=10,aRe=56,aRw=2,fLz=.62,fLl=.62,fLp=8,fRz=-.42,fRl=.72,fRp=46,tb=-4,tc=-4,lid=12,jaw=20,earb=-4)
ws_d=dict(hy=-.92,hz=.16,hp=33,tp=31,np=-46,ty=10,ny=-8,aLf=-58,aLo=36,aLe=18,aRo=4,aRy=6,aRe=-10,aRw=58,fLz=.85,fRz=-.72,fRp=32,tb=42,tc=-2,lid=-6,jaw=16,earb=-22)
def wlow(p): return lows(fk(*solve(P(p))),WR)
def reach(p,h):   # arm angle that puts the wrench head exactly h above the floor
    a=np.arange(50,150,.5); v=np.array([wlow(D(p,aRf=x)) for x in a]); i=np.where(v>=h)[0]; i=i[i>=v.argmin()]; return D(p,aRf=float(a[i[0]])) if len(i) else D(p,aRf=float(a[v.argmin()]))
ws_hit=reach(ws_d,.03); ws_bnc=reach(D(ws_d,hy=-.86,aRw=52,np=-42,jaw=8,tb=30),.34); ws_rest=reach(D(ws_d,hy=-.84,np=-38,jaw=4,tb=24,ty=6,ny=16,lid=4),.05)
print('slam arm',ws_hit['aRf'],wlow(ws_hit),wlow(ws_bnc),wlow(ws_rest))
def slam_x(t):
    e=np.exp(-max(0,t-.60)*11)*(t>=.60); k=np.sin((t-.60)*2*np.pi*11)*e; return dict(twph=t*1.6,twa=5,nr=7*k,tr=2.5*k,aLv=16*k,earL=14*k,earR=-14*k)
C['WrenchSlam']=bake('WrenchSlam',1.2,keys(1.2,[(0,IDLE0),(.15,ws_a),(.33,ws_b),(.47,ws_c),(.54,D(ws_c,hy=-.20,aRf=172,aRe=30,aRw=30,hp=6,tp=-2,np=-4,fLl=.3,fRl=.4)),(.60,ws_hit),(.68,ws_bnc),(.76,ws_rest),(.88,D(ws_rest,ny=-14)),(1.04,dict(hy=-.38,hz=-.02,hp=8,tp=12,np=-12,ny=6,aLf=10,aLo=18,aLe=36,aRf=36,aRo=8,aRe=30,aRw=16,fLz=.4,fLl=.18,fRz=-.4,fRp=8,tb=12)),(1.2,D(IDLE0,hy=-.16,tp=9,np=-8,aLf=14,aLe=34,aRf=8,aRe=30,aRw=6,fLz=.12,fRz=-.22))],slam_x),False,dict(inPlace=True,hitAt=.60))
ORDER=['Idle','NormalRun','MaxSpeedSprint','SuddenBoost','Jump','DoubleJump','Landing','Slide','LosingBalance','Falling','PanickedLookBack','Grapple','DirtyDash','WrenchSlam']
if __name__=='__main__':
    import pickle; pickle.dump({k:{a:b for a,b in v.items()} for k,v in C.items()},open('clips.pkl','wb')); write('RAZOR.glb',C,order=ORDER,extras=dict(units='1 unit = 1 stud',forward='+Z'))
