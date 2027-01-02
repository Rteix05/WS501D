import numpy as np, pickle, geo
from anim import C, ORDER, PV, HV, unit
from export import GLB, MATS, col8, lin
from geo import hexc
rng=np.random.default_rng(4)
# ---- small effect meshes in studs
def flat(T,c): 
    T=np.asarray(T,float); n=np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]); n/=np.linalg.norm(n,axis=1)[:,None]+1e-12
    return T.reshape(-1,3),np.repeat(n,3,0),np.tile(np.array(hexc(c)),(len(T)*3,1))
def box(a,b,c,col):
    v=np.array([(x*a,y*b,z*c) for x in(-1,1) for y in(-1,1) for z in(-1,1)],float); f=[(0,1,3),(0,3,2),(4,6,7),(4,7,5),(0,4,5),(0,5,1),(2,3,7),(2,7,6),(0,2,6),(0,6,4),(1,5,7),(1,7,3)]; return flat([[v[i] for i in q] for q in f],col)
def fromcomp(c):
    t=c.tris(); n=np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0]); n/=np.linalg.norm(n,axis=1)[:,None]+1e-12; return t.reshape(-1,3),np.repeat(n,3,0),np.repeat(np.array(c.C),3,0)
puff=fromcomp(geo.ball((0,0,0),1,hexc('#b7aa99'),nu=7,nv=5)); star=fromcomp(geo.spike((0,0,0),(0,1,0),.16,.16,hexc('#f6d36b')))
rope=fromcomp(geo.tube([(0,0,0,.05),(0,1,0,.05)],hexc('#8a6f4c'),n=6,round0=False,round1=False))
hk=[geo.tube([(0,-.25,0,.07),(0,.35,0,.08)],hexc('#7b7f80'),n=6)]+[geo.tube([(0,.30,0,.075),(.30*np.cos(a),.52,.30*np.sin(a),.07),(.50*np.cos(a),.34,.50*np.sin(a),.06),(.54*np.cos(a),.08,.54*np.sin(a),.012)],hexc('#8f9495'),n=5,round1=False) for a in (0,2.094,4.189)]
hook=tuple(np.concatenate(q) for q in zip(*[fromcomp(c) for c in hk]))
MESH=dict(Dust=puff,SpeedLine=box(.022,.022,1,'#e9e6df'),Spark=star,PanicMark=box(.045,.30,.045,'#1a1818'),GrappleHook=hook,GrappleRope=rope)
CNT=dict(Dust=8,SpeedLine=6,Spark=8,PanicMark=3)
NODES=[(f'FX_{k}{i+1}',k) for k,c in CNT.items() for i in range(c)]+[('GrappleHook','GrappleHook'),('GrappleRope','GrappleRope')]
def qz(d,ax): # rotation taking axis ax to d
    a=np.asarray(ax,float); d=unit(np.asarray(d,float)); c=a@d
    if c<-.9999: return np.array([1.,0,0,0]) if abs(a[0])<.5 else np.array([0,1.,0,0])
    v=np.cross(a,d); q=np.r_[v,1+c]; return q/np.linalg.norm(q)
def foot(c,i,s): R,t=C[c]['W'][i]['Foot'+s]; v=HV['Foot'+s]@R.T+t; return np.array([v[:,0].mean(),.08,v[:,2].min()+.25])
def tracks(cn):
    c=C[cn]; n=c['n']; loop=c['extras']['loop']; T=(n-1)/30; tr={k:[np.zeros((n,3)),np.tile([0,0,0,1.],(n,1)),np.full((n,3),1e-4)] for k,_ in NODES}
    def life(node,t0,L,pos,scale,rot=None):
        for i in range(n):
            t=i/30; u=(t-t0)
            if loop: u%=T
            u/=L
            if 0<=u<=1:
                k=np.sin(np.pi*min(1,u**.6))+1e-4; tr[node][0][i]=pos(u); tr[node][2][i]=np.maximum(np.asarray(scale,float)*k,1e-4)
                if rot is not None: tr[node][1][i]=rot
    def dust(j,t0,p,v,s,L=.22): p=np.asarray(p,float);v=np.asarray(v,float); life(f'FX_Dust{j%8+1}',t0,L,lambda u:p+v*(1-(1-u)**2),(s,s*.75,s))
    def lines(ts,L,z0,ln,y=(1.6,5.2),dz=-2.5):
        for j,t0 in enumerate(ts):
            a=j*2.4; x=1.5*np.cos(a)+.4*np.sign(np.cos(a)); yy=y[0]+(y[1]-y[0])*((j*.37)%1); life(f'FX_SpeedLine{j%6+1}',t0,L,lambda u,x=x,yy=yy:np.array([x,yy,z0+dz*u]),(1,1,ln))
    def burst(t0,p,k,s,L=.18,fl=1.,sc=.3):
        for j in range(k):
            a=2*np.pi*j/k+.3; d=unit(np.array([np.cos(a),abs(np.sin(a))*fl+.1 if fl<1 else np.sin(a),.35*np.sin(3*a)])); life(f'FX_Spark{j+1}',t0,L,lambda u,d=d:p+d*s*u,(sc,sc*1.7,sc),qz(d,(0,1,0)))
    ft=lambda t,s:foot(cn,min(n-1,int(round(t*30))),s)
    if cn=='NormalRun':
        for j,(t,s) in enumerate(((.19,'L'),(.49,'R'))): dust(j*2,t,ft(t,s),(0,.35,-.7),.17); dust(j*2+1,t+.03,ft(t,s)+[.15,0,-.1],(.1,.2,-.5),.11)
    if cn=='MaxSpeedSprint':
        for j,(t,s) in enumerate(((.12,'L'),(.32,'R'))): dust(j*3,t,ft(t,s),(0,.5,-1.2),.22,.18); dust(j*3+1,t+.03,ft(t,s)+[.2,0,-.1],(.2,.3,-1),.15,.18); dust(j*3+2,t+.02,ft(t,s)-[.2,0,.1],(-.2,.3,-.9),.13,.18)
        lines([0,.07,.13,.2,.27,.33],.2,.6,.8)
    if cn=='PanickedLookBack':
        for j in range(6): t=.12+.2*j; dust(j,t,ft(t,'LR'[j%2]),(0,.35,-.7),.15)
        for j in range(3):
            for i in range(n):
                R,p=c['W'][i]['Head']; on=.75+.25*np.sin(2*np.pi*(i/30/1.2*6+j*.33)); a=(-.6,0,.6)[j]; d=np.array([np.sin(a),np.cos(a),0]); m=f'FX_PanicMark{j+1}'; tr[m][0][i]=p+np.array([0,.95,.1])+d*(.75+.12*on); tr[m][1][i]=qz(d,(0,1,0)); tr[m][2][i]=(1,on,1)
    if cn=='SuddenBoost':
        for j in range(8): a=np.pi*(j/7); dust(j,.36+.008*j,ft(.36,'R')+[0,.02,0],(1.1*np.cos(a),.25+.3*(j%2),-.35-1.0*np.sin(a)),.24+.06*(j%3),.34)
        lines([.42,.46,.5,.54,.58,.62],.18,.7,.9)
    if cn=='Jump':
        for j in range(6): a=2*np.pi*j/6; dust(j,.25,[.55*np.cos(a),.08,.2+.4*np.sin(a)],(.6*np.cos(a),.12,.6*np.sin(a)),.15,.24)
    if cn=='Landing':
        for j in range(8): a=2*np.pi*j/8; dust(j,.08,[.7*np.cos(a),.1,.25+.6*np.sin(a)],(1.2*np.cos(a),.18,1.2*np.sin(a)),.24,.36)
    if cn=='Slide':
        for j in range(8): 
            for k in range(3):
                t0=.32+.026*j+.215*k
                if t0+.16<1.0: d=unit(np.array([(-.5+j/7)*.9,.55+.25*(j%2),-1])); p=np.array([-.5+.12*j,.1,.35-.1*(j%3)]); life(f'FX_Spark{j+1}',t0,.16,lambda u,d=d,p=p:p+d*1.1*u+np.array([0,-.35*u*u,0]),(.12,.26,.12),qz(d,(0,1,0)))
        for j in range(4): dust(j,.33+.13*j,[-.3+.2*j,.12,-.4],(0,.3,-1.0),.18,.3)
    if cn=='DirtyDash':
        lines([.50,.55,.60,.65,.70,.75],.16,.3,1.0,(1.2,3.8))
        for j in range(4): t=.50+.09*j; dust(j,t,ft(t,'LR'[j%2]),(0,.3,-.9),.16)
        i=int(round(.95*30)); R,p=c['W'][i]['Wrench']; M=HV['Wrench']@R.T+p; tip=M[np.argmax(M@np.array([0,0,1.]))]; burst(.95,tip,8,.55)
    if cn=='WrenchSlam':
        lines([.46,.49,.52,.55],.12,.4,.7,(3.2,6.0),0)
        i=18; R,p=c['W'][i]['Wrench']; M=HV['Wrench']@R.T+p; tip=M[np.argmin(M[:,1])]; tip=np.array([tip[0],.08,tip[2]]); burst(.60,tip,8,.8,.2,.6)
        for j in range(8): a=2*np.pi*j/8; dust(j,.61,tip+[.2*np.cos(a),.02,.2*np.sin(a)],(1.0*np.cos(a),.2,1.0*np.sin(a)),.2,.34)
    if cn=='Grapple':
        lines([.62,.72,.82,.92,1.02,1.12],.2,1.0,1.0)
        for i in range(n):
            t=i/30; R,p=c['W'][i]['HandL']; h=p+R@np.array([-.02,-.62,.10]); a=np.interp(t,[.44,.62,.8,1.0,1.2,1.3],[52,46,28,2,-30,-40]); d=np.array([0,np.cos(np.radians(a)),np.sin(np.radians(a))]); L=np.interp(t,[.16,.44,.55,1.3,1.42],[0,.0,6.2,6.2,.3]); vis=.10<=t<=1.42
            if not vis: continue
            g=h+d*L if t>.44 else h; tr['GrappleHook'][0][i]=g; tr['GrappleHook'][1][i]=qz(d if t>.40 else R@np.array([0,-.2,1.]),(0,1,0)); tr['GrappleHook'][2][i]=1 if .13<t<1.40 else .5
            if L>.05: tr['GrappleRope'][0][i]=h; tr['GrappleRope'][1][i]=qz(d,(0,1,0)); tr['GrappleRope'][2][i]=(1,L,1)
    return tr
def main(path):
    g=GLB(); J=g.j; J['materials']=MATS[:1]; J['scenes']=[dict(name='RAZOR_FX',nodes=[0])]; J['nodes']=[dict(name='RAZOR_FX',children=[])]; mi={}
    for k,(v,nn,c) in MESH.items():
        if k!='GrappleHook' and k!='x': pass
        J['meshes'].append(dict(name=k,primitives=[dict(attributes=dict(POSITION=g.acc(v,'VEC3',5126,34962,True),NORMAL=g.acc(nn,'VEC3',5126,34962),COLOR_0=g.acc(col8(c),'VEC4',5123,34962,norm=True)),material=0)])); mi[k]=len(J['meshes'])-1
    ix={}
    for nm,k in NODES: ix[nm]=len(J['nodes']); J['nodes'].append(dict(name=nm,mesh=mi[k],scale=[1e-4]*3)); J['nodes'][0]['children'].append(ix[nm])
    for cn in ORDER:
        tr=tracks(cn); t=g.acc((np.arange(C[cn]['n'])/30).astype(np.float32)[:,None],'SCALAR',5126,mm=True); an=dict(name=cn,channels=[],samplers=[])
        for nm,(p,q,s) in tr.items():
            used=s.max()>.001; ch=(('translation',p,'VEC3'),('rotation',q,'VEC4'),('scale',s,'VEC3')) if used else (('scale',s,'VEC3'),)
            for path_,a,ty in ch: an['samplers'].append(dict(input=t,output=g.acc(a,ty,5126),interpolation='STEP' if 0 else 'LINEAR')); an['channels'].append(dict(sampler=len(an['samplers'])-1,target=dict(node=ix[nm],path=path_)))
        J['animations'].append(an)
    g.save(path)
if __name__=='__main__':
    from export import write; import os,shutil
    O='dist'; shutil.rmtree(O,ignore_errors=True); os.makedirs(O+'/Roblox_rigged_single_clips'); ex=dict(units='1 unit = 1 stud',forward='+Z',up='+Y')
    write(O+'/RAZOR.glb',C,order=ORDER,extras=ex); main(O+'/RAZOR_FX.glb'); write(O+'/RAZOR_Rigged.glb',C,skinned=True,order=ORDER,extras=ex)
    for k in ORDER: write(f'{O}/Roblox_rigged_single_clips/RAZOR_{k}.glb',{k:C[k]},skinned=True,extras=ex)
