import numpy as np, pickle, sys
from scipy.interpolate import PchipInterpolator
from glb import write
parts=pickle.load(open('parts.pkl','rb'));PV={k:np.array(p['pivot'],float) for k,p in parts.items()}
PIPE='R' if parts['Pipe']['parent']=='HandR' else 'L';FREE='L' if PIPE=='R' else 'R';SD={'L':1,'R':-1}
r=np.radians;pi2=2*np.pi
def qa(ax,d):
    d=np.atleast_1d(np.asarray(d,float));a=r(d)/2;q=np.zeros((len(d),4));q[:,ax]=np.sin(a);q[:,3]=np.cos(a);return q
qx=lambda d:qa(0,d);qy=lambda d:qa(1,d);qz=lambda d:qa(2,d)
def mul(*qs):
    a=qs[0]
    for b in qs[1:]:
        x1,y1,z1,w1=a.T;x2,y2,z2,w2=np.broadcast_to(b,np.broadcast_shapes(a.shape,b.shape)).T
        a=np.stack([w1*x2+x1*w2+y1*z2-z1*y2,w1*y2-x1*z2+y1*w2+z1*x2,w1*z2+x1*y2-y1*x2+z1*w2,w1*w2-x1*x2-y1*y2-z1*z2],-1)
    return a
def R(q):
    x,y,z,w=q.T
    return np.stack([1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w),2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w),2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)],-1).reshape(-1,3,3)
def Q(M):
    from scipy.spatial.transform import Rotation as Ro
    return Ro.from_matrix(M).as_quat()
def frame(d,n):
    d=d/np.linalg.norm(d,axis=-1,keepdims=True);n=n-d*(n*d).sum(-1,keepdims=True);n/=np.linalg.norm(n,axis=-1,keepdims=True)
    return np.stack([d,n,np.cross(d,n)],-1)
from scipy.spatial import ConvexHull
def hullpts(n):
    v=np.unique(np.round(parts[n]['V']-parts[n]['pivot'],3),axis=0);return v[ConvexHull(v).vertices]
HULL={n:hullpts(n) for n in ['FootL','FootR','Pipe','Tail']+['TailSegment%d'%i for i in range(1,8)]}
def fk(tr,n):
    ch=[];k=n
    while k:ch.append(k);k=parts[k]['parent']
    N=len(tr['Hips']['q']);Rw=np.tile(np.eye(3),(N,1,1));Tw=np.zeros((N,3));pp=np.zeros(3)
    for k in ch[::-1]:
        o=PV[k]-pp;pp=PV[k];t=o if k not in tr or tr[k]['t'] is None else o+tr[k]['t']
        Tw=Tw+np.einsum('nij,nj->ni',Rw,np.broadcast_to(t,(N,3)))
        if k in tr:Rw=Rw@R(tr[k]['q'])
    return Rw,Tw
def lowest(tr,n):
    Rw,Tw=fk(tr,n);return (np.einsum('nj,mj->nm',Rw[:,2],HULL[n])+Tw[:,2:]).min(1)
class Clip:
    air=0.;pipefloor=.08
    def __init__(s,name,dur,loop=False):
        s.name,s.loop=name,loop;s.n=int(round(dur*30));s.t=np.arange(s.n+1)/30;s.p=s.t/dur;s.dur=dur;s.v={}
        z=np.zeros(s.n+1)
        for k in 'hx hy hz hp hr hw tp tr tw bz by bp hdp hdr hdw jaw ear'.split():s.v[k]=z.copy()
        for k in 'PF':
            for j in ('sw','ab','tw','el','wp','wy','wr'):s.v[k+j]=z.copy()
        for k in 'LR':
            for j in ('x','y','z','p','w'):s.v['f'+k+j]=z.copy()
        s.v['tlp']=np.zeros((8,s.n+1));s.v['tlw']=np.zeros((8,s.n+1))
    def K(s,*kv):
        kv=sorted(kv);return PchipInterpolator([a for a,_ in kv],[b for _,b in kv],extrapolate=False)(np.clip(s.t,kv[0][0],kv[-1][0]))
    def set(s,**k):
        for a,b in k.items():
            if isinstance(b,(list,tuple)):b=s.K(*b)
            s.v[a]=s.v[a]+b
        return s
    def tail(s,p=0.,w=0.,ampw=0.,ampp=0.,cyc=1.,lag=.09,ph=0.,env=1.):
        """p,w: base curl per joint (deg, + = up / to his left), amp: travelling wave"""
        for i in range(8):
            g=.55 if i==0 else 1
            s.v['tlp'][i]+=np.asarray(p)*g+env*ampp*(.5+i/8)*np.sin(pi2*(cyc*s.p-lag*i+ph))
            s.v['tlw'][i]+=np.asarray(w)*g+env*ampw*(.5+i/8)*np.cos(pi2*(cyc*s.p-lag*i+ph))
        return s
    def solve(s):
        v=s.v;N=s.n+1;tr={}
        def put(n,q,t=None):tr[n]=dict(q=np.asarray(q),t=t)
        hq=mul(qz(v['hw']),qy(v['hr']),qx(v['hp']));ht=np.stack([v['hx'],v['hy'],v['hz']],-1);put('Hips',hq,ht)
        put('Torso',mul(qz(v['tw']),qy(v['tr']),qx(v['tp'])))
        put('Belly',qx(v['bp']),np.stack([0*v['by'],v['by'],v['bz']],-1))
        put('Head',mul(qz(v['hdw']),qy(v['hdr']),qx(v['hdp'])));put('Jaw',qx(v['jaw']))
        for k in 'LR':put('Ear'+k,mul(qz(-SD[k]*v['ear']),qx(-.6*v['ear'])))
        for c,k in (('P',PIPE),('F',FREE)):
            sd=SD[k]
            put('UpperArm'+k,mul(qz(-sd*v[c+'tw']),qx(-v[c+'sw']),qy(-sd*v[c+'ab'])))
            put('LowerArm'+k,qx(-v[c+'el']));put('Hand'+k,mul(qx(v[c+'wp']),qz(-sd*v[c+'wy']),qy(-sd*v[c+'wr'])))
        Rh=R(hq)
        for k in 'LR':
            H,Kn,An=(PV[n+k] for n in ('UpperLeg','LowerLeg','Foot'));sd=SD[k]
            hip=PV['Hips']+ht+np.einsum('nij,j->ni',Rh,H-PV['Hips'])
            fq=mul(qz(-sd*v['f%sw'%k]),qx(v['f%sp'%k]));Rf=R(fq)
            tg=An+np.stack([sd*v['f%sx'%k],v['f%sy'%k],v['f%sz'%k]],-1)
            pts=HULL['Foot'+k]
            low=np.einsum('nij,mj->nmi',Rf,pts)[:,:,2].min(1);tg[:,2]=np.maximum(tg[:,2],-low+.0)
            L1=np.linalg.norm(Kn-H);L2=np.linalg.norm(An-Kn);d=tg-hip;D=np.linalg.norm(d,axis=1,keepdims=True)
            s.stretch=max(getattr(s,'stretch',0),float((D-(L1+L2)*.995).max()))
            Dc=np.clip(D,.32,(L1+L2)*.995);u=d/D;tg=hip+u*Dc
            pole=np.array([.30*sd,-1,.1]);pole=np.einsum('nij,j->ni',Rh,pole);w=pole-u*(pole*u).sum(1,keepdims=True);w/=np.linalg.norm(w,axis=1,keepdims=True)
            ca=np.clip((L1**2+Dc**2-L2**2)/(2*L1*Dc),-1,1);kn=hip+u*L1*ca+w*L1*np.sqrt(1-ca**2)
            n0=np.cross(Kn-H,An-Kn);n1=np.cross(kn-hip,tg-kn)
            R1=frame(kn-hip,n1)@frame(Kn-H,n0).T;R2=frame(tg-kn,n1)@frame(An-Kn,n0).T
            put('UpperLeg'+k,Q(np.swapaxes(Rh,1,2)@R1));put('LowerLeg'+k,Q(np.swapaxes(R1,1,2)@R2));put('Foot'+k,Q(np.swapaxes(R2,1,2)@Rf))
        for i,nm in enumerate(['Tail']+['TailSegment%d'%j for j in range(1,8)]):put(nm,mul(qz(v['tlw'][i]),qx(v['tlp'][i])))
        g=1-np.asarray(s.air)*np.ones(N)      # 1 = on the ground: keep pipe and tail off the floor
        for _ in range(14):
            d=np.maximum(0,s.pipefloor-lowest(tr,'Pipe'))*g
            if d.max()<.004:break
            v['Pwp']=v['Pwp']-np.degrees(d/1.7);put('Hand'+PIPE,mul(qx(v['Pwp']),qz(-SD[PIPE]*v['Pwy']),qy(-SD[PIPE]*v['Pwr'])))
        tn=['Tail']+['TailSegment%d'%j for j in range(1,8)]
        for i,nm in enumerate(tn):
            L=np.linalg.norm(PV[tn[i+1]]-PV[nm]) if i<7 else .3
            for _ in range(8):
                d=np.maximum(0,.02-lowest(tr,nm))*g
                if d.max()<.003:break
                j=i;v['tlp'][j]+=np.degrees(np.minimum(d/L,.4));put(nm,mul(qz(v['tlw'][j]),qx(v['tlp'][j])))
                if i<7:   # hand the extra bend back so the tail lies along the floor
                    v['tlp'][i+1]-=.8*np.degrees(np.minimum(d/L,.4));put(tn[i+1],mul(qz(v['tlw'][i+1]),qx(v['tlp'][i+1])))
        for n,c in tr.items():
            q=c['q']/np.linalg.norm(c['q'],axis=1,keepdims=True)
            for i in range(1,len(q)):
                if q[i]@q[i-1]<0:q[i]*=-1
            if s.loop:
                q[-1]=q[0]*np.sign(q[-1]@q[0]) if False else q[-1]
                if c['t'] is not None:c['t'][-1]=c['t'][0]
                assert abs(abs(q[-1]@q[0])-1)<1e-9,(s.name,n)
            c['q']=q
        s.tr=tr;return s
S=lambda p,c=1,o=0:np.sin(pi2*(c*p+o));Co=lambda p,c=1,o=0:np.cos(pi2*(c*p+o))
clips=[]
def add(c):clips.append(c.solve());return c
STANCE=dict(fLx=.06,fRx=.06,hz=-.05)
# ---- Idle
c=Clip('Idle',2,True);p=c.p
c.set(**STANCE).set(hz=-.018*(1-Co(p)),hx=.03*S(p),hr=1.2*S(p),tp=1.5-1.8*S(p,1,-.08),tr=-1.2*S(p),bz=.022*S(p,1,-.10),by=-.032*S(p,1,-.08),bp=-1.6*S(p,1,-.08),
  hdp=2+1.6*S(p,1,-.18),hdr=5+1.2*S(p,1,.1),hdw=2*S(p),jaw=np.maximum(0,S(p,1,-.55))**4*9+np.maximum(0,S(p,1,-.20))**6*4,ear=4*np.maximum(0,S(p,1,-.3))**8,
  Psw=2+2*S(p,1,-.1),Pab=2+1.6*S(p,1,-.08),Pel=6+2*S(p,1,-.15),Pwp=4-1.5*S(p,1,-.2),Fsw=2*S(p,1,-.14),Fab=3+1.8*S(p,1,-.08),Fel=7+2.5*S(p,1,-.2),Fwp=2*S(p,1,-.25)).tail(.6,0,4.5,1.2,1,.10)
add(c)
# ---- run generator
def run(c,cyc,stride,lift,bounce,lean,arm,drop,kick=38,flight=.0):
    p=c.p*cyc
    for k,o in (('L',0.),('R',.5)):
        q=p+o
        up=np.maximum(0,-S(q))          # airborne half of the cycle
        c.set(**{'f%sy'%k:-stride*Co(q)-.03,'f%sz'%k:lift*up**.8+flight*np.maximum(0,-Co(p,2,-.08)),'f%sp'%k:kick*np.maximum(0,-S(q,1,.13))**1.5-14*np.maximum(0,Co(q,1,.05))**4,'f%sx'%k:0*q-.06})
    b=Co(p,2,-.10)                      # +1 just after each foot lands
    c.set(hz=-drop-bounce*b,hp=lean*.35+2*b,hr=4.5*S(p,1,.02),hw=-7*Co(p),hx=.045*S(p,1,.02),
      tp=lean*.65+3*Co(p,2,-.2),tr=-6*S(p,1,.0),tw=15*Co(p),bz=-.050*Co(p,2,-.24),by=-.02*Co(p,2,-.24),bp=3.5*Co(p,2,-.26),
      hdp=-lean*.85-2.5*Co(p,2,-.22),hdr=1.5*S(p),hdw=-8*Co(p),jaw=5+3*Co(p,2,-.2),ear=6+5*Co(p,2,-.25))
    a={'L':-Co(p,1,-.04),'R':Co(p,1,-.04)}   # arm forward when the same leg is back
    for ch,k in (('P',PIPE),('F',FREE)):
        w=a[k];g=.72 if ch=='P' else 1
        c.set(**{ch+'sw':g*arm*w-4,ch+'ab':7+2*Co(p,2,-.2),ch+'el':(34 if ch=='P' else 46)+16*g*w,ch+'tw':8+6*w,ch+'wp':(9+5*w if ch=='P' else 4*w)})
    c.set(Pwy=-24+4*a[PIPE],Pab=4)
    return c
c=run(Clip('NormalRun',.6,True),1,.36,.36,.085,13,30,.075,44,.03);c.tail(4,0,9,3.5,1,.10);add(c)
c=run(Clip('MaxSpeedSprint',.4,True),1,.46,.42,.075,27,50,.10,60,.07);c.set(hdp=3,ear=10,jaw=4).tail(6.5,0,5,3,1,.12);c.v['tlp'][0]+=8;add(c)
# ---- SuddenBoost : crouch, squash, explode forward into sprint lean
c=Clip('SuddenBoost',.8)
c.set(hz=[(0,-.05),(.22,-.27),(.30,-.28),(.42,-.02),(.55,-.10),(.8,-.13)],hp=[(0,0),(.25,14),(.42,14),(.8,10)],hy=[(0,0),(.25,.10),(.42,-.05),(.8,0)],
  tp=[(0,2),(.25,22),(.32,24),(.44,30),(.8,18)],tw=[(0,0),(.26,-14),(.44,16),(.62,-10),(.8,4)],hdp=[(0,0),(.25,-26),(.44,-32),(.8,-24)],jaw=[(0,0),(.26,3),(.44,22),(.66,14),(.8,8)],ear=[(0,0),(.25,-6),(.44,18),(.8,14)],
  bz=[(0,0),(.25,-.05),(.40,.03),(.46,.06),(.56,-.045),(.68,.03),(.8,0)],by=[(0,0),(.3,-.02),(.44,.04),(.56,-.03),(.8,0)],
  Psw=[(0,0),(.26,-42),(.44,52),(.62,-26),(.8,20)],Pab=[(0,2),(.26,20),(.8,9)],Pel=[(0,6),(.26,30),(.44,52),(.8,40)],Pwy=[(0,0),(.2,-24),(.8,-22)],Pwp=[(0,4),(.26,14),(.44,40),(.62,14),(.8,14)],Ptw=[(0,0),(.44,10),(.8,8)],
  Fsw=[(0,0),(.26,-55),(.44,-40),(.62,48),(.8,-30)],Fab=[(0,3),(.26,24),(.8,9)],Fel=[(0,7),(.26,40),(.44,25),(.62,60),(.8,38)],
  fLy=[(0,0),(.12,0),(.26,.0),(.42,.34),(.60,-.34),(.8,.26)],fLz=[(0,0),(.40,0),(.52,.30),(.62,.05),(.8,.05)],fLp=[(0,0),(.30,0),(.42,40),(.55,10),(.62,-8),(.8,30)],
  fRy=[(0,0),(.12,-.04),(.24,-.10),(.32,-.10),(.44,-.38),(.62,.32),(.8,-.34)],fRz=[(0,0),(.30,0),(.40,.26),(.48,.02),(.62,.04),(.72,.28),(.8,.08)],fRp=[(0,0),(.32,0),(.40,-10),(.50,0),(.62,38),(.8,-8)],fLx=.02,fRx=.02).tail([(0,0)][0][1],0,3,1.5,1.5,.12)
c.v['tlp']+=np.stack([c.K((0,0),(.26,-2),(.48,9+i*.3),(.8,7)) for i in range(8)]);add(c)
# ---- Jump
c=Clip('Jump',.6);c.air=np.clip((c.t-.22)/.1,0,1)
c.set(hz=[(0,-.05),(.14,-.28),(.18,-.28),(.28,.02),(.6,-.02)],hp=[(0,0),(.16,14),(.30,-4),(.6,4)],tp=[(0,2),(.16,20),(.30,-8),(.6,6)],hdp=[(0,0),(.16,-14),(.30,-6),(.6,-8)],jaw=[(0,0),(.16,4),(.30,18),(.6,10)],ear=[(0,0),(.16,-6),(.34,16),(.6,8)],
  bz=[(0,0),(.16,-.05),(.28,-.04),(.38,.055),(.5,.0),(.6,.02)],bp=[(0,0),(.16,3),(.36,-5),(.6,0)],
  Psw=[(0,0),(.16,-40),(.32,58),(.6,40)],Pab=[(0,2),(.16,16),(.32,24),(.6,30)],Pel=[(0,6),(.16,24),(.32,42),(.6,38)],Pwy=[(0,0),(.12,-26),(.3,-20),(.6,-18)],Pwp=[(0,4),(.32,24),(.6,24)],
  Fsw=[(0,0),(.16,-46),(.32,82),(.6,50)],Fab=[(0,3),(.16,18),(.32,28),(.6,42)],Fel=[(0,7),(.16,28),(.32,46),(.6,40)],
  fLy=[(0,0),(.20,0),(.32,.10),(.6,.16)],fLz=[(0,0),(.20,0),(.28,.0),(.42,.16),(.6,.18)],fLp=[(0,0),(.18,0),(.28,42),(.6,26)],
  fRy=[(0,0),(.20,0),(.32,-.10),(.6,-.26)],fRz=[(0,0),(.20,0),(.28,.02),(.42,.36),(.6,.40)],fRp=[(0,0),(.18,0),(.28,40),(.6,12)]).tail(0,0,3,0,1)
c.v['tlp']+=np.stack([c.K((0,0),(.16,4),(.34,-3),(.6,2)) for i in range(8)]);add(c)
# ---- DoubleJump : tuck, kick and flap a second time in the air
c=Clip('DoubleJump',.6);c.air=1.
c.set(hz=[(0,.0),(.12,-.08),(.26,.10),(.6,.02)],hp=[(0,4),(.12,20),(.28,-10),(.6,4)],hw=[(0,0),(.14,-10),(.30,10),(.6,0)],hr=[(0,0),(.14,5),(.32,-5),(.6,0)],tp=[(0,6),(.12,26),(.28,-12),(.6,6)],tw=[(0,0),(.14,-14),(.30,14),(.6,0)],hdp=[(0,-8),(.12,-18),(.28,-2),(.6,-8)],jaw=[(0,10),(.12,4),(.26,24),(.6,10)],ear=[(0,8),(.12,-4),(.30,18),(.6,8)],
  bz=[(0,0),(.12,-.05),(.28,-.04),(.38,.06),(.5,-.02),(.6,.02)],bp=[(0,0),(.14,4),(.36,-6),(.6,0)],
  Psw=[(0,40),(.13,-20),(.28,82),(.6,42)],Pab=[(0,30),(.13,48),(.28,20),(.6,32)],Pel=[(0,38),(.13,30),(.28,50),(.6,38)],Pwy=-18,Pwp=[(0,24),(.28,20),(.6,24)],
  Fsw=[(0,50),(.13,-30),(.28,115),(.6,52)],Fab=[(0,42),(.13,62),(.28,24),(.6,44)],Fel=[(0,40),(.13,24),(.28,40),(.6,40)],
  fLy=[(0,.16),(.12,-.10),(.28,.20),(.6,.10)],fLz=[(0,.18),(.12,.52),(.28,.04),(.6,.22)],fLp=[(0,26),(.12,4),(.28,48),(.6,24)],
  fRy=[(0,-.26),(.12,-.16),(.28,.06),(.6,-.24)],fRz=[(0,.40),(.12,.56),(.28,.04),(.6,.40)],fRp=[(0,12),(.12,0),(.28,46),(.6,12)]).tail(0,0,6,0,1.5)
c.v['tlp']+=np.stack([c.K((0,2),(.13,8),(.30,-4),(.6,2)) for i in range(8)]);add(c)
# ---- Landing : heavy squash, belly slaps down, wobble, stand
c=Clip('Landing',.6);c.air=np.clip(1-c.t/.08,0,1)
c.set(fLx=[(0,0),(.08,.12),(.45,.12),(.6,.06)],fRx=[(0,0),(.08,.12),(.45,.12),(.6,.06)],hz=[(0,.04),(.07,-.08),(.17,-.36),(.24,-.36),(.42,-.06),(.50,-.03),(.6,-.05)],hp=[(0,-2),(.17,14),(.42,2),(.6,0)],tp=[(0,-4),(.08,6),(.19,26),(.25,26),(.44,-3),(.6,2)],hdp=[(0,-6),(.10,-14),(.20,-16),(.28,-14),(.45,-4),(.6,0)],jaw=[(0,12),(.08,8),(.19,24),(.36,6),(.6,0)],ear=[(0,14),(.17,-10),(.32,10),(.6,0)],
  bz=[(0,.04),(.08,.06),(.19,-.075),(.30,.045),(.40,-.03),(.50,.015),(.6,0)],by=[(0,0),(.19,-.04),(.32,.02),(.6,0)],bp=[(0,-4),(.19,6),(.32,-4),(.44,2),(.6,0)],
  Psw=[(0,36),(.18,12),(.40,-4),(.6,2)],Pab=[(0,34),(.10,40),(.22,26),(.45,8),(.6,2)],Pel=[(0,34),(.20,22),(.6,6)],Pwy=[(0,-18),(.25,-20),(.6,0)],Pwp=[(0,12),(.17,-14),(.25,-14),(.42,2),(.6,4)],
  Fsw=[(0,46),(.18,16),(.40,-6),(.6,0)],Fab=[(0,46),(.10,54),(.22,34),(.45,10),(.6,3)],Fel=[(0,36),(.20,20),(.6,7)],
  fLz=[(0,.10),(.07,0),(.6,0)],fRz=[(0,.12),(.07,0),(.6,0)],fLp=[(0,24),(.07,4),(.1,0),(.6,0)],fRp=[(0,20),(.07,4),(.1,0),(.6,0)]).tail(0,0,3,0,1)
c.v['tlp']+=np.stack([c.K((0,-5),(.10,6),(.20,7),(.34,-2),(.6,0)) for i in range(8)]);add(c)
# ---- Slide : sits back on one haunch, leading leg out
c=Clip('Slide',.8)
wob=lambda f,a:a*np.sin(pi2*f*c.t)*np.clip((c.t-.18)/.1,0,1)*np.clip((.66-c.t)/.1,0,1)
c.set(hz=[(0,-.10),(.18,-.40),(.60,-.40),(.8,-.10)],hy=[(0,0),(.18,.12),(.60,.12),(.8,0)],hp=[(0,8),(.18,-32),(.60,-32),(.8,6)],hw=[(0,0),(.18,-10),(.60,-10),(.8,0)],hr=[(0,0),(.18,4),(.6,4),(.8,0)],tp=[(0,8),(.18,-2),(.60,0),(.8,10)],hdp=[(0,-8),(.18,26),(.60,26),(.8,-8)],jaw=[(0,6),(.2,20),(.60,16),(.8,6)],ear=[(0,6),(.2,18),(.60,18),(.8,8)],
  Psw=[(0,0),(.18,20),(.60,20),(.8,0)],Pab=[(0,8),(.18,36),(.60,36),(.8,8)],Pel=[(0,30),(.18,34),(.60,34),(.8,30)],Pwy=-20,Pwp=[(0,16),(.18,-6),(.6,-6),(.8,16)],
  Fsw=[(0,0),(.18,-14),(.60,-14),(.8,0)],Fab=[(0,8),(.18,54),(.60,52),(.8,8)],Fel=[(0,36),(.18,26),(.60,26),(.8,36)],
  fLy=[(0,.2),(.18,-.74),(.60,-.74),(.8,.1)],fLz=[(0,.05),(.18,.10),(.60,.10),(.8,0)],fLp=[(0,20),(.18,-38),(.60,-38),(.8,0)],
  fRy=[(0,-.2),(.18,-.50),(.60,-.50),(.8,-.1)],fRz=[(0,0),(.18,.0),(.60,.0),(.8,0)],fRp=[(0,0),(.18,-6),(.6,-6),(.8,0)],fRx=[(0,0),(.18,.16),(.6,.16),(.8,0)])
c.set(bz=wob(7,.035),bp=wob(7,2.5),hdr=wob(5,2),Fab=wob(5,4),hz=wob(9,.012));c.tail(0,0,3,0,2)
c.v['tlp']+=np.stack([c.K((0,3),(.18,(34,12,8,5,3,2,2,2)[i]),(.60,(34,12,8,5,3,2,2,2)[i]),(.8,3)) for i in range(8)]);add(c)
# ---- LosingBalance : teeters on one foot, arms windmill
c=Clip('LosingBalance',1.0);t=c.t;e=c.K((0,0),(.2,1),(.8,1),(1.0,.35))
c.set(hz=[(0,-.05),(.2,-.08),(.5,-.03),(.75,-.12),(1,-.08)],hx=[(0,0),(.25,.10),(.5,-.09),(.75,.12),(1,.05)],hr=[(0,0),(.25,-9),(.5,9),(.75,-11),(1,-4)],hp=[(0,0),(.25,-8),(.5,6),(.75,-10),(1,8)],tr=[(0,0),(.25,16),(.5,-15),(.75,18),(1,6)],tp=[(0,2),(.25,-12),(.5,14),(.75,-14),(1,16)],hdr=[(0,0),(.25,-12),(.5,12),(.75,-14),(1,-4)],hdp=[(0,0),(.25,10),(.5,-10),(.75,12),(1,-12)],jaw=[(0,0),(.2,18),(.5,12),(.75,24),(1,18)],ear=[(0,0),(.2,14),(.5,-4),(.75,16),(1,10)],
  bz=[(0,0),(.18,.03),(.30,-.04),(.55,.04),(.68,-.03),(.82,.04),(1,0)],bp=[(0,0),(.25,-4),(.5,5),(.75,-5),(1,3)],
  Psw=e*(35+42*np.sin(pi2*2*t)),Pab=e*(46+20*np.cos(pi2*2*t)),Pel=6+e*24,Pwp=4+e*4,
  Fsw=e*(40+75*np.sin(pi2*2*t+np.pi)),Fab=e*(62+28*np.cos(pi2*2*t+np.pi)),Fel=7+e*22,
  fLz=[(0,0),(.12,0),(.28,.34),(.44,.05),(.52,0),(1,0)],fLx=[(0,.06),(.28,.26),(.5,.08),(1,.08)],fLp=[(0,0),(.28,16),(.46,0),(1,0)],
  fRz=[(0,0),(.50,0),(.56,.02),(.74,.36),(.92,.10),(1,.04)],fRx=[(0,.06),(.5,.06),(.74,.28),(1,.12)],fRp=[(0,0),(.52,0),(.74,18),(1,0)],fRy=[(0,0),(.5,0),(.74,-.10),(1,-.18)]).tail(0,0,13,5,2,.10,0,e);add(c)
# ---- Falling : airborne, limbs flail
c=Clip('Falling',1.0);c.air=1.;p=c.p;e=c.K((0,.4),(.2,1),(1,1))
c.set(hz=.03*S(p,2),hp=[(0,4),(.3,-10),(1,-14)],hr=6*S(p,2)*e,hw=5*S(p,1)*e,tp=[(0,4),(.3,-14),(1,-16)],tr=-7*S(p,2,-.05)*e,hdp=[(0,-6),(.3,20),(1,24)],hdr=6*S(p,2,-.12)*e,jaw=[(0,10),(.2,26),(1,24)],ear=12+6*S(p,4),bz=.03+.03*S(p,4),bp=-5+3*S(p,4),
  Psw=e*(60+34*S(p,2)),Pab=e*(44+16*Co(p,2)),Pel=26+10*S(p,2,-.2),Pwp=10,Fsw=e*(90+50*S(p,2,.5)),Fab=e*(56+22*Co(p,2,.5)),Fel=28+14*S(p,2,.3),
  fLy=-.12+.24*S(p,2)*e,fLz=.36+.12*Co(p,2),fLp=22+14*S(p,2),fLx=.08,fRy=-.12-.24*S(p,2)*e,fRz=.36-.12*Co(p,2),fRp=22-14*S(p,2),fRx=.08).tail(0,0,9,0,2)
c.v['tlp']+=np.stack([c.K((0,2),(.3,14-i),(1,14-i)) for i in range(8)]);add(c)
# ---- PanickedLookBack : two run cycles, head whipped over the free shoulder
c=run(Clip('PanickedLookBack',1.2,True),2,.36,.36,.08,15,34,.08,44,.03);p=c.p;sd=SD[FREE];g=.5+.5*np.clip(1.6*S(p,1,-.25)+.35,-1,1)
g=.80+.20*Co(p,1,-.5)
c.set(tw=sd*26*g,hw=sd*5*g,hdw=sd*44*g+3*S(p,6),hdp=9*g,hdr=sd*6*g,jaw=13+5*S(p,4),ear=10,Fsw=8,Fab=10+6*S(p,4),Fel=10,Pab=5);c.tail(4,0,11,4,2,.10);add(c)
# ---- Grapple : wind back, lunge, clamp shut with the free hand, haul in
c=Clip('Grapple',1.0)
c.set(fLx=.08,fRx=.08,hz=[(0,-.05),(.24,-.16),(.40,-.20),(.52,-.20),(.74,-.10),(1,-.05)],hy=[(0,0),(.24,.10),(.40,-.13),(.52,-.13),(.74,.10),(1,0)],hp=[(0,0),(.24,2),(.40,12),(.74,-6),(1,0)],
  tp=[(0,2),(.24,-6),(.40,28),(.52,26),(.74,-8),(1,2)],tw=[(0,0),(.24,sd*30),(.40,-sd*30),(.52,-sd*28),(.74,sd*16),(1,0)],hdp=[(0,0),(.24,4),(.40,-24),(.52,-22),(.74,4),(1,0)],hdw=[(0,0),(.24,-sd*26),(.40,sd*24),(.52,sd*22),(.74,-sd*12),(1,0)],jaw=[(0,0),(.24,6),(.38,28),(.50,2),(.74,12),(1,0)],ear=[(0,0),(.4,14),(1,0)],
  bz=[(0,0),(.24,.02),(.42,-.05),(.54,.03),(.76,-.03),(1,0)],by=[(0,0),(.42,-.04),(.56,.02),(1,0)],
  Fsw=[(0,0),(.24,-34),(.40,98),(.52,96),(.74,44),(1,0)],Fab=[(0,3),(.24,30),(.40,6),(.52,2),(.74,8),(1,3)],Fel=[(0,7),(.24,62),(.40,8),(.52,14),(.74,96),(1,7)],Ftw=[(0,0),(.40,8),(.74,22),(1,0)],Fwp=[(0,0),(.24,-20),(.40,-26),(.50,34),(.74,30),(1,0)],
  Psw=[(0,2),(.24,18),(.40,-34),(.52,-34),(.74,4),(1,2)],Pab=[(0,2),(.40,24),(.74,12),(1,2)],Pel=[(0,6),(.40,26),(1,6)],Pwy=[(0,0),(.36,-26),(.6,-22),(1,0)],Pwp=[(0,4),(.24,14),(.40,-10),(.52,-10),(.74,10),(1,4)],
  **{'f%sy'%FREE:[(0,0),(.20,0),(.30,-.16),(.40,-.36),(.56,-.36),(.72,-.06),(1,0)],'f%sz'%FREE:[(0,0),(.18,0),(.30,.16),(.40,0),(.56,0),(.64,.09),(.74,0),(1,0)],'f%sp'%FREE:[(0,0),(.30,-8),(.40,0),(1,0)],
     'f%sy'%PIPE:[(0,0),(.28,.0),(.40,.14),(.56,.14),(.8,.10),(1,0)],'f%sp'%PIPE:[(0,0),(.26,0),(.40,20),(.54,18),(.74,0),(1,0)],'f%sz'%PIPE:[(0,0),(.8,0),(.9,.05),(1,0)]}).tail(0,0,4,0,1)
c.v['tlp']+=np.stack([c.K((0,0),(.24,-1),(.42,8),(.74,-2),(1,0)) for i in range(8)]);add(c)
# ---- HeavyPipeSmash : drag up overhead, hang, slam, bounce, heave upright. impact at 0.60 s
c=Clip('HeavyPipeSmash',1.4);c.pipefloor=0.;ps=SD[PIPE]
c.set(fLx=.10,fRx=.10,hz=[(0,-.05),(.18,-.16),(.42,.0),(.50,.01),(.60,-.30),(.66,-.26),(.90,-.26),(1.2,-.08),(1.4,-.05)],hy=[(0,0),(.40,.12),(.50,.12),(.60,-.14),(.9,-.12),(1.4,0)],hp=[(0,0),(.40,-10),(.50,-10),(.60,16),(.9,14),(1.2,2),(1.4,0)],
  tp=[(0,2),(.18,10),(.42,-20),(.50,-22),(.60,34),(.66,28),(.72,31),(.92,30),(1.2,4),(1.4,2)],tw=[(0,0),(.40,-ps*20),(.50,-ps*22),(.60,ps*0),(.92,ps*0),(1.4,0)],
  hdp=[(0,0),(.18,-8),(.42,16),(.50,16),(.60,-30),(.66,-20),(.92,-26),(1.2,-4),(1.4,0)],hdr=[(0,0),(.7,3),(1.0,-4),(1.4,0)],jaw=[(0,0),(.42,12),(.50,16),(.60,30),(.70,14),(.92,16),(1.2,6),(1.4,0)],ear=[(0,0),(.45,16),(.62,-12),(.76,8),(1.4,0)],
  bz=[(0,0),(.42,.045),(.54,.05),(.62,-.08),(.72,.05),(.82,-.035),(.92,.02),(1.05,0),(1.4,0)],by=[(0,0),(.62,-.045),(.72,.025),(.84,0),(1.4,0)],bp=[(0,0),(.45,-5),(.62,7),(.73,-4),(.84,2),(1,0),(1.4,0)],
  Psw=[(0,2),(.18,20),(.40,158),(.50,164),(.60,68),(.66,74),(.92,66),(1.2,14),(1.4,2)],Pab=[(0,2),(.18,14),(.40,6),(.50,4),(.60,0),(.92,2),(1.4,2)],Ptw=[(0,0),(.40,4),(.60,14),(.92,12),(1.4,0)],
  Pel=[(0,6),(.18,24),(.40,56),(.50,62),(.60,8),(.92,14),(1.2,16),(1.4,6)],Pwy=[(0,0),(.3,-20),(.92,-16),(1.4,0)],Pwp=[(0,4),(.18,18),(.40,-8),(.50,-14),(.60,47),(.66,43),(.70,51),(.92,46),(1.2,16),(1.4,4)],
  Fsw=[(0,0),(.18,16),(.40,120),(.50,128),(.60,20),(.72,-22),(.92,-8),(1.4,0)],Fab=[(0,3),(.18,10),(.40,24),(.50,24),(.60,34),(.92,26),(1.4,3)],Fel=[(0,7),(.40,52),(.50,56),(.60,24),(.92,30),(1.4,7)],
  **{'f%sy'%FREE:[(0,0),(.36,0),(.50,-.12),(.59,-.32),(.98,-.32),(1.14,-.12),(1.28,0),(1.4,0)],'f%sz'%FREE:[(0,0),(.36,0),(.50,.20),(.59,0),(.98,0),(1.12,.10),(1.26,0),(1.4,0)],'f%sp'%FREE:[(0,0),(.36,0),(.50,-14),(.59,0),(1.4,0)],
     'f%sy'%PIPE:[(0,0),(.36,.06),(.59,.12),(1.0,.10),(1.4,0)],'f%sp'%PIPE:[(0,0),(.46,0),(.59,14),(.95,10),(1.15,0),(1.4,0)]}).tail(0,0,4,0,1)
c.v['tlp']+=np.stack([c.K((0,0),(.42,-3),(.52,-4),(.64,10),(.80,3),(1.4,0)) for i in range(8)]);add(c)
# ---- checks: nothing under the floor, pipe clearance
if __name__=='__main__':
    for c in clips:
        lo={}
        for n,p_ in parts.items():
            Rw,Tw=fk(c.tr,n);z=np.einsum('nj,mj->nm',Rw[:,2],p_['V']-p_['pivot'])+Tw[:,2:];m=z.min(1);i=m.argmin();lo[n]=(m[i],i)
        bad={n:(round(a,2),int(i)) for n,(a,i) in lo.items() if a<-.03}
        print(f"{c.name:17s} {c.n+1:3d}f stretch {c.stretch:+.2f} pipe {lo['Pipe'][0]:+.2f}@{lo['Pipe'][1]} below:{bad}")
    D={c.name:(c.n,c.tr) for c in clips}
    write('Bruiser.glb',parts,D);write('Bruiser_skinned.glb',parts,D,True)
