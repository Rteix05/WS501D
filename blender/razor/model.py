import numpy as np, geo
from geo import *
from shapely.geometry import Polygon, Point, LineString, box
geo.Y0=1499.
H=hexc
FUR,FURL,FURD,FURDD=H('#968575'),H('#aa9787'),H('#7b685c'),H('#5f4e45')
MUZ,BAG,BELLY,SHIRT=H('#b39f8f'),H('#6f5b54'),H('#ae9783'),H('#5f4e45')
PINK,PINKD,PINKL,NOSE,NOSEL=H('#c48d82'),H('#94625c'),H('#d6a294'),H('#b96f6e'),H('#dba3a0')
VEST,VESTL,VESTD,LAPEL=H('#3a3c3b'),H('#484b4a'),H('#2a2b2b'),H('#4c4f4e')
TROU,TROUL,BOOT,SOLE=H('#4b4a43'),H('#5c574e'),H('#363430'),H('#262421')
BELT,CUFF,CUFFL,GLOVE,GP=H('#5e4637'),H('#5d4436'),H('#785c49'),H('#48403a'),H('#94816f')
SIL,SILD,INK,RUSTP=H('#a0a3a3'),H('#6e7171'),H('#0d0c0c'),H('#5a4335')
MET,METL,RUST,GROOVE,METD=H('#837b73'),H('#a19991'),H('#8a5c43'),H('#6b554a'),H('#5a544f')
TOOTH,TOOTHD,WHITE,IRIS,MOUTH,SCAR,CLAW,BAND=H('#edcb85'),H('#c79f5a'),H('#f3efe8'),H('#a34e1c'),H('#4a2524'),H('#d07f7c'),H('#5b3532'),H('#3f4241')
N={}
def node(name,parent,pivot): N[name]=dict(parent=parent,pivot=np.array(pivot,float),comps=[],decals=[])
def add(name,*c): N[name]['comps']+=c
def dec(name,*l):
    for q in l: N[name]['decals']+=q
def mir(c): V=c.V*[-1,1,1]; q=Comp(V,c.F[:,::-1],c.C,c.ow,closed=False); return q
MP=lambda p:[(-x,y) for x,y in p]
f2=lambda pts:[(x-580,y) for x,y in pts]      # front crop -> model x,y
b2=lambda pts:[(405-x,y) for x,y in pts]      # back crop -> model x (mirrored),y
# ---------------- hierarchy
J=dict(Hips=(0,950,630),Torso=(0,900,632),Head=(0,300,440),Jaw=(0,335,335),
 UpperArmL=(214,445,625),LowerArmL=(303,725,681),HandL=(335,925,610),
 UpperLegL=(112,985,622),LowerLegL=(176,1182,537),FootL=(172,1400,610))
node('Hips',None,J['Hips']); node('Trousers','Hips',J['Hips']); node('Torso','Hips',J['Torso']); node('Chest','Torso',(0,520,620))
node('Shirt','Torso',(0,600,620)); node('Belt','Torso',(0,900,632)); node('Vest','Torso',(0,600,632)); node('VestTrim','Vest',(0,600,632)); node('Chain','Vest',(160,930,500))
node('Head','Torso',J['Head']); node('Jaw','Head',J['Jaw']); node('Nose','Head',(0,342,75)); node('Incisors','Head',(0,385,140)); node('Whiskers','Head',(0,345,130))
for sd,m in (('L',1),('R',-1)):
    mm=lambda p:(p[0]*m,p[1],p[2])
    node('Ear'+sd,'Head',mm((96,185,392))); node('Eye'+sd,'Head',mm((75,236,256))); node('Eyelid'+sd,'Head',mm((75,236,256))); node('Brow'+sd,'Head',mm((70,205,262)))
    node('UpperArm'+sd,'Torso',mm(J['UpperArmL'])); node('LowerArm'+sd,'UpperArm'+sd,mm(J['LowerArmL'])); node('Hand'+sd,'LowerArm'+sd,mm(J['HandL'])); node('Glove'+sd,'Hand'+sd,mm(J['HandL'])); node('Wristbands_'+sd,'LowerArm'+sd,mm((335,908,616)))
    node('UpperLeg'+sd,'Hips',mm(J['UpperLegL'])); node('LowerLeg'+sd,'UpperLeg'+sd,mm(J['LowerLegL'])); node('Foot'+sd,'LowerLeg'+sd,mm(J['FootL']))
node('Earring','EarL',(196,222,500)); node('Armband','UpperArmL',(252,600,646))
# ---------------- head
ST={72:[(0,314),(14,315),(24,320),(32,328),(36,337),(40,347),(37,359),(22,370),(0,373)],
110:[(0,287),(20,289),(35,297),(45,309),(53,323),(60,342),(57,364),(36,384),(0,390)],
160:[(0,250),(27,252),(44,263),(52,281),(62,300),(76,326),(76,354),(50,377),(0,383)],
205:[(0,222),(35,223),(50,232),(48,250),(64,276),(90,305),(93,335),(66,362),(0,368)],
224:[(0,187),(42,190),(64,204),(48,230),(66,264),(98,298),(103,330),(76,354),(0,360)],
262:[(0,160),(48,163),(94,184),(76,222),(88,260),(118,290),(121,325),(88,346),(0,350)],
305:[(0,136),(56,140),(108,168),(106,208),(112,248),(140,282),(142,325),(98,362),(0,372)],
360:[(0,117),(62,121),(114,150),(136,195),(148,245),(162,285),(155,325),(102,362),(0,370)],
415:[(0,117),(58,122),(108,152),(132,195),(148,245),(163,285),(152,325),(96,352),(0,358)],
455:[(0,146),(42,151),(80,174),(102,210),(112,245),(116,280),(104,310),(62,330),(0,335)],
482:[(0,190),(24,193),(45,206),(58,226),(64,246),(64,268),(56,286),(34,298),(0,300)]}
rings=[];ks=sorted(ST)
for s in ks:
    h=ST[s]; rings.append(np.array([(x,y,s) for x,y in h]+[(-x,y,s) for x,y in h[-2:0:-1]],float))
def hc(i,j):
    j=min(j,15-j); s=ks[i]
    if j<=1: return MUZ if s<205 else FURL if 224<=s<360 else FUR
    if j<=4: return FUR
    if j==5: return FURL if s<262 else FUR
    if j==6: return FUR if s<305 else FURD
    return MOUTH if s<262 and s>=160 else FURD
head=loft(rings,hc,FUR); add('Head',head)
# cheek ruff, straight from the jagged edge in the side view
for t,(bx,by,bs) in {(166,212,472):(118,205,405),(181,268,478):(140,250,415),(178,312,462):(146,295,412),(160,344,446):(132,325,405),(136,366,418):(112,345,380)}.items():
    for m in (1,-1): add('Head',spike((bx*m,by,bs),(t[0]*m,t[1],t[2]),30,20,FURL if by in(205,250) else FUR if by==295 else FURD,ref=(0,1,.15)))
for bx,by,bs,tx,ty,ts,w in ((-8,122,335,12,72,362,22),(24,124,340,48,88,368,17),(48,128,348,72,112,376,13),(-2,122,365,-2,92,398,16)): add('Head',spike((bx,by,bs),(tx,ty,ts),w,16,FUR,ref=(1,.2,0)))
add('Nose',ball((0,341,66),(37,29,30),NOSE,axis=(0,-1,0.0),nu=10,nv=6,colf=lambda i:NOSEL if i<2 else NOSE,ow=.8))
for m in (1,-1): dec('Nose',decal(N['Nose']['comps'][0],[(12*m,352),(26*m,348),(25*m,358),(14*m,364)],'front',INK,1.2))
# scar + eye bags + muzzle detail + mouth line
dec('Head',decal(head,[(322,236),(338,262),(352,272),(344,284),(348,308),(332,284),(326,268)],'left',SCAR,2.2,ink=1.2,inkw=2))
for m in (1,-1):
    w=view((.72*m,0.05,-.7)); c=np.array([77*m,238,250]); e1,e2,_=w; cx,cy=c@e1,c@e2; t=np.linspace(0,2*np.pi,18)[:-1]
    dec('Head',decal(head,np.c_[cx+42*np.cos(t),cy+12+32*np.sin(t)],w,BAG,1.6))
    sv='left' if m>0 else 'right'
    dec('Head',decal(head,strip([(172,384),(205,368),(262,347),(292,326),(306,308),(318,312)],5),sv,INK,2.2))
    dec('Head',decal(head,Polygon([(226,360),(240,352),(262,342),(290,322),(286,342),(277,352),(268,348),(261,362),(251,354),(243,368),(234,360)]),sv,TOOTH,3.2,ink=2.2,inkw=3))
    for x,y in ((124,352),(140,340),(146,356)): dec('Head',decal(head,Point(x,y).buffer(2.6,2),sv,FURDD,1.6))
# whiskers: straight thin prisms, no outline
def whisk(a,b,c): return tube([(*a,2.2),(*b,1.8),(*c,.7)],INK,n=3,round0=False,round1=False,ow=0)
for m in (1,-1):
    for a,b,c in (((66,340,130),(150,322,160),(238,318,205)),((68,352,140),(150,345,176),(246,372,225)),((64,362,150),(120,374,176),(176,410,205))): add('Whiskers',whisk(*[(q[0]*m,*q[1:]) for q in (a,b,c)]))
# incisors
for m in (1,-1):
    f=lambda y,c,hw,s,d:np.array([(c-hw,y,s-d),(c+hw,y,s-d),(c+hw,y,s+d),(c-hw,y,s+d)],float)
    add('Incisors',loft([f(372,m*16.5,15.5,132,16),f(400,m*17,15.5,136,14),f(438,m*14.5,12.5,152,7)],lambda i,j:TOOTHD if j in(1,3) else TOOTH,ow=.7))
# jaw
JS={168:(383,404,26),200:(366,412,52),260:(343,401,80),320:(330,384,100),365:(325,372,96)}
jr=[]
for s,(a,b,w) in JS.items():
    h=[(0,a+4),(w*.8,a+4),(w,a+(b-a)*.35),(w*.82,a+(b-a)*.75),(w*.4,b),(0,b+1)]; jr.append(np.array([(x,y,s) for x,y in h]+[(-x,y,s) for x,y in h[-2:0:-1]],float))
add('Jaw',loft(jr,lambda i,j:MOUTH if j in(0,9) else FURD if j in(1,8,2,7) else FURDD,FURD))
for m in (1,-1): add('Jaw',spike((9*m,378,178),(8*m,362,172),7,5,TOOTH,ow=.4))
# ears
EO=[(93,128),(112,100),(148,58),(195,36),(236,62),(252,122),(224,212),(180,236),(138,236),(112,205)]
EN=[(93,128),(112,100),(148,58),(195,36),(236,62),(253,106),(219,122),(250,150),(224,212),(180,236),(138,236),(112,205)]
nE=nrm((182,0,-157)); nE=nrm(nE+np.array([0,.05,0]))
def ear(poly):
    P=np.array(poly,float); c=np.array([176,146.]); T=lambda q,o:np.stack([q[:,0],q[:,1],392+(q[:,0]-93)/157*178],1)+nE*o
    sh=lambda k,cc=c:cc+(P-cc)*k
    R=[(P,-4),(P,5),(sh(.84),3),(sh(.72),-12),(sh(.40,c+[-8,8]),-26)]
    cc=lambda i,j:[PINKL,PINKL,PINKD,PINK,PINK][i] if i!=1 else (FURL if P[j][0]<125 else PINKL)
    k=[T(q,o) for q,o in R]; bk=[T(sh(.8,c+[-6,4]),-34),T(sh(.4,c+[-10,8]),-46)]
    j0=[i for i,q in enumerate(poly) if q==(219,122)]
    res=loft(bk[::-1]+k,lambda i,j:(H('#b58d80') if P[j][0]>140 else FUR) if i<2 else (FURL if P[j][0]<140 and i<4 else [FURL,PINKL,PINKD,PINK][min(i-2,3)]),PINK); res.pin=[(z[j],.12) for z in bk[::-1]+k for j in j0]; return res
E1=ear(EN); add('EarL',E1); add('EarR',mir(ear(EO)))
for n,m in (('EarL',1),('EarR',-1)):
    e=N[n]['comps'][0]; w=view((nE[0]*m,nE[1],nE[2])); g=lambda pts:[(np.array([x*m,y,392+(x-93)/157*178])@w[0],np.array([x*m,y,0])@w[1]) for x,y in pts]
    dec(n,decal(e,g([(118,190),(128,158),(152,142),(150,165),(138,200),(130,214)]),w,PINKD,2.5))
    dec(n,decal(e,strip(g([(150,128),(182,132),(200,155),(204,186)]),3),w,PINKD,2.5))
add('Earring',torus((198,232,506),nrm((157,0,178)),(0,1,0),17,24,6,SIL,n=12,m=6,ow=.45))
# eyes: eyeball + rotating upper lid + fixed lower lid
for sd,m in (('L',1),('R',-1)):
    c=np.array([75*m,236,256]); gz=nrm((.12*m,.03,-1))
    add('Eye'+sd,ball(c,32,WHITE,axis=gz,nu=14,angs=[0,9.5,21,45,75,110,145,180],colf=lambda i:INK if i==0 else IRIS if i==1 else WHITE,ow=0))
    a=nrm((-.42*m,-1,-.10)); add('Eyelid'+sd,ball(c,35,BAG,axis=a,nu=16,angs=[0,30,55,76],ow=.5))
    a=nrm((.05*m,1,-.05)); add('Head',ball(c,34.5,BAG,axis=a,nu=16,angs=[0,30,50,66],ow=.4))
    # brow ridge, inner end low = the scowl
    add('Brow'+sd,tube([(20*m,226,214,9,9),(44*m,214,216,16,17),(78*m,199,236,17,19),(110*m,186,278,13,15),(126*m,182,310,5,6)],FURL,n=8,ref=(0,1,0),ow=.8))
# ---------------- torso
def sec(y,hw,f,b,n=20,p=2.4): return ell((0,y,(f+b)/2),(1,0,0),(0,0,1),hw,(b-f)/2,n,p,np.pi/n)
TS=[(400,150,480,690),(470,170,466,740),(560,170,464,758),(650,158,478,768),(705,158,476,770),(760,163,468,774),(820,165,462,778),(870,160,470,774),(918,148,488,762)]
torso=loft([sec(*t) for t in TS],FUR,FURD); add('Torso',torso)
belly=Polygon([(-100,770),(-86,722),(-50,698),(0,690),(50,698),(86,722),(100,770),(108,830),(92,900),(-92,900),(-108,830)])
dec('Torso',decal(torso,belly,'front',BELLY,2.5)); dec('Torso',decal(torso,strip([(2,800),(-4,815),(1,828)],3.5),'front',FURDD,4))
shirt=loft([sec(*t) for t in ((455,176,460,742),(560,176,458,764),(650,164,472,774),(692,163,471,775))],SHIRT); add('Shirt',shirt)
chest=loft([sec(*t) for t in ((330,92,478,640),(380,146,466,692),(440,178,456,736),(490,179,453,752))],FURD); add('Chest',chest)
add('Chest',tube([(0,440,585,98,92),(0,375,528,91,86),(0,315,458,85,78),(0,285,405,80,70)],FURD,n=14,ph=0))
NL=[(-96,486),(-74,508),(-58,542),(-44,514),(-14,526),(2,540),(20,526),(32,514),(37,544),(47,512),(76,500),(96,480)]
dec('Shirt',decal([shirt,chest],[(-120,410)]+NL+[(120,410)],'front',FURD,8,wall=False),decal([shirt],strip(NL,7),'front',INK,7,wall=False))
for m in (1,-1): dec('Chest',decal(chest,strip([(70*m,430),(44*m,462),(12*m,470)],4),'front',FURDD,2.5))
# belt + hips + trousers
bs=[(884,164,470,776),(918,166,474,776)]; belt=loft([sec(*t) for t in bs],BELT); add('Belt',belt)
dec('Belt',decal(belt,box(-52,880,-38,922),'front',CUFFL,4,ink=2.5),decal(belt,box(26,880,34,922),'front',CUFFL,4,ink=2.5))
add('Hips',loft([sec(885,140,500,752),sec(925,150,494,758)],FURD))
tr=loft([sec(*t) for t in ((902,170,482,770),(950,190,490,772),(1000,190,496,752),(1034,150,520,722),(1052,80,560,690))],TROU); add('Trousers',tr)
dec('Trousers',decal(tr,strip([(-10,920),(-10,985),(16,985),(16,920)],3.5),'front',INK,2),decal(tr,strip([(3,1000),(3,1040)],3.5),'front',INK,2))
for m in (1,-1): dec('Trousers',decal(tr,Polygon([(68*m,918),(140*m,910),(146*m,968),(118*m,986),(74*m,974)]),'back',TROUL,2.4,ink=1.2,inkw=2.5))
for x in (-30,-15,0,14,28): add('Trousers',spike((x,944,768),(x*1.1,924-(8 if x==0 else 0),771),10,6,PINK,ow=.45))
# ---------------- vest
VS=[(332,112,500,664),(370,186,476,716),(410,206,464,744),(470,204,454,770),(530,200,449,788),(620,199,460,794),(720,206,475,799),(810,217,480,814),(858,222,480,819),(904,216,484,808)]
OP=lambda y:np.interp(y,[332,380,530,650,760,904],[84,86,78,78,92,113])
def vsec(y,hw,f,b,op,n=30,p=2.7,d=0):
    c=(f+b)/2; hw-=d; r=(b-f)/2-d; g=lambda q:np.sign(q)*abs(q)**(2/p)
    t0=np.arcsin(min(op/hw,.999)**(p/2)); t=np.linspace(t0,2*np.pi-t0,n)
    return np.array([(hw*g(np.sin(a)),y,c-r*g(np.cos(a))) for a in t])
def vshell(rows,col,d=12,ow=1.0,out=0,cap=None):
    rr=[]
    for y,hw,f,b in rows: rr.append(np.concatenate([vsec(y,hw+out,f-out,b+out,OP(y)),vsec(y,hw,f,b,OP(y),d=d)[::-1]]))
    c=loft(rr,col); nn=len(rr[0]); h=nn//2 # replace fan caps with strips
    F=[f for f in c.F.tolist()]; keep=[i for i,f in enumerate(F) if max(f)<nn*len(rr)]
    F2=[F[i] for i in keep]; C2=[c.C[i] for i in keep]; cc=c.C[0]
    for base,fl in ((0,1),((len(rr)-1)*nn,0)):
        for j in range(h-1):
            a,b_,d_,e=base+j,base+j+1,base+nn-1-j,base+nn-2-j
            q=[[a,b_,e],[a,e,d_]]; F2+=[z[::-1] for z in q] if fl else q; C2+=[cc,cc]
    # orient cap strips to match neighbours
    V=c.V[:nn*len(rr)]; import trimesh; t=trimesh.Trimesh(V,np.array(F2),process=False); trimesh.repair.fix_normals(t); return Comp(V,t.faces,C2,ow)
vest=vshell(VS,VEST); add('Vest',vest)
VT=[vest]
band=vshell([(832,218,480,816),(880,219,482,813)],VESTL,d=6,out=7,ow=.8); add('VestTrim',band)
hem=vshell([(888,212,488,804),(912,208,492,800)],BELT,d=8,ow=.8); add('VestTrim',hem)
for x in (-128,128): dec('VestTrim',decal(band,box(x-9,824,x+9,888),'back',VESTL,8,ink=5))
# lapels / collar fronts (front-crop outlines)
for m in (1,-1):
    g=lambda pts:[((580-x)*m,y) for x,y in pts]
    lap2=g([(490,440),(464,470),(414,522),(446,585),(504,652),(502,560),(496,500)]); col=g([(492,350),(440,340),(395,448),(462,462),(486,430)])
    dec('Vest',decal(vest,lap2,'front',LAPEL,9,ink=6,inkw=4))
    dec('Vest',decal(vest,Point(*g([(437,523)])[0]).buffer(7.5,2),'front',SIL,14,ink=11,inkw=2.5))
    dec('Vest',decal(vest,strip([(q*m,y) for q,y in (((92,660),(104,760),(124,892)) if m>0 else ((130,590),(136,720),(150,868)))],6),'front',SIL,4,ink=2.5,inkw=2.5))
    dec('Vest',decal(vest,strip(g([(420,732),(374,808)]),13),'front',LAPEL,4,ink=2.5,inkw=3)); dec('Vest',decal(vest,Point(*g([(416,738)])[0]).buffer(4,2),'front',SIL,6))
    # hanging waist tabs
    T=lambda q:np.stack([q[:,0],q[:,1],np.interp(q[:,1],[868,1000],[499,512])],1)
    add('VestTrim',slab(g([(398,868),(430,868),(432,975),(418,1000),(400,985)]),T,(0,0,1),6,VESTL,ow=.7))
dec('Vest',decal(vest,strip([(172,592),(108,662)],13),'front',SILD,4,ink=2.5,inkw=3))
dec('Vest',decal(vest,[(124,784),(136,800),(162,830),(140,826),(126,832)],'front',RUSTP,3,ink=1.8,inkw=2.5))
bv=lambda pts,c,o=3,**k:dec('Vest',decal(vest,b2(pts),'back',c,o,**k))
bv([(250,540),(292,512),(362,556),(318,640),(246,618)],RUSTP); bv([(470,742),(522,712),(532,812),(462,808)],RUSTP)
for p in ([(228,464),(345,440),(466,442),(596,462)],): dec('Vest',decal(vest,strip(b2(p),4),'back',INK,3))
for p in ([(272,460),(296,640),(290,815)],[(552,460),(530,640),(536,815)]): dec('Vest',decal(vest,strip(b2(p),4),'back',INK,3.6))
for p in ([(495,362),(508,384),(540,402),(518,430),(516,472),(500,436),(480,412),(468,392),(486,386)],[(497,502),(515,496),(516,518),(500,548),(498,524)]): bv(p,FUR,4.2,ink=3.2,inkw=3)
# folded collar round the neck
ci=[(0,262,592),(52,266,585),(88,292,558),(97,340,512),(88,400,470)]; co=[(0,328,664),(92,328,652),(160,346,596),(182,392,520),(182,450,462)]
def cr(i,m):
    a,b=np.array(ci[i],float),np.array(co[i],float); mid=(a+b)/2; o=nrm(mid-np.array([0,mid[1]+60,560])); t=6.5; a=a+o*7; b=b+o*9
    q=np.array([a+o*t,b+o*t*1.4,b-o*t*.4,a-o*t]); return q*[m,1,1]
COL=loft([cr(i,1) for i in range(4,0,-1)]+[cr(i,-1) for i in range(0,5)],LAPEL,ow=.8); add('Vest',COL)
for m in (1,-1): dec('Vest',decal(COL,Point(155*m,430).buffer(7.5,2),'front',SIL,4,ink=2.5,inkw=2.5))
# torn armholes: one row of rag points round each shoulder
rng=[1,.6,.9,.55,.95,.7,.6,1,.65,.95,.6]
for m in (1,-1):
    for i,k in enumerate(rng):
        a=2*np.pi*i/11+.1; ca,sa=np.cos(a),np.sin(a); up=max(0,-sa)
        b=np.array([m*(188+up*4),452+74*sa,628+80*ca]); t=np.array([m*(212+up*18*k+6*k),452+(82+16*k*(.5+up))*sa*(1-.0*up),628+(86+16*k)*ca]); add('Vest',spike(b,t,30,6+up*9,VESTL if up>.55 else VEST,ref=(0,ca,-sa),ow=.6))
# buckle + chain (viewer-right hip in the front view)
add('Chain',torus((160,958,492),(1,0,0),(0,1,0),24,24,5,SIL,n=4,m=4,ow=.45))
cp=np.array([(122,934,492),(128,966,494),(142,992,498),(162,1010,504),(186,1018,512),(204,1006,524),(211,982,536),(210,954,544),(205,926,548)],float)
for i in range(len(cp)-1):
    for q in (0,.5):
        p=cp[i]*(1-q)+cp[i+1]*q; d=nrm(cp[i+1]-cp[i]); v=(0,0,1) if (2*i+int(q*2))%2 else nrm(np.cross(d,(0,0,1))); v=nrm(np.asarray(v)-d*np.dot(v,d))
        add('Chain',torus(p,d,v,11,7,3,SIL if (2*i+int(q*2))%2 else SILD,n=6,m=4,ow=.3))
# ---------------- arms (left, then mirrored)
ua=[(206,430,624,38,68),(222,470,626,43,70),(236,530,634,41,54),(250,590,645,38,47),(272,650,662,37,43),(298,708,677,39,43),(304,730,682,37,40)]
la=[(303,722,681,39,42),(312,768,668,41,43),(322,820,645,36,39),(330,870,625,31,33),(334,915,612,28,30)]
ua=[(*p[:3],p[3]-5,p[4]-5) for p in ua]; la=[(*p[:3],p[3]-5,p[4]-5) for p in la]
def limb(p,cols): return tube(p,lambda i,j:cols[0] if j in cols[2] else cols[1],n=10)
A1=limb(ua,(FURL,FUR,(0,1,9)));A2=limb(la,(FURL,FUR,(0,1,9)))
tuft=[((330,712,694),(362,706,722),13),((336,735,694),(366,744,716),12),((330,755,688),(356,776,700),11)]
cuff=[tube([(330,868,627,42,45),(332,880,623,49,52),(333,892,619,49,52),(334,897,617,45,48),(337,930,609,44,47),(338,938,607,49,51),(339,950,604,47,50)],lambda i,j:CUFFL if i in(1,3) else CUFF,n=12,round0=False,round1=False,ow=.9)]
def glove(): return tube([(337,935,608,34,38),(341,965,602,36,46),(341,1012,592,36,56),(338,1052,582,31,59),(337,1066,580,25,55)],GLOVE,n=10,p=2.8,round0=False,round1=False)
for sd,m in (('L',1),('R',-1)):
    f=(lambda c:c) if m>0 else mir; vw='left' if m>0 else 'right'
    add('UpperArm'+sd,f(A1)); add('LowerArm'+sd,f(A2)); add('Wristbands_'+sd,f(cuff[0]))
    for b,t,w in tuft: add('LowerArm'+sd,f(spike(b,t,w,9,FURD,ref=(0,1,0),ow=.6)))
    g=f(glove()); add('Glove'+sd,g)
    dec('Glove'+sd,decal(g,box(562,976,618,1014),vw,GP,3,ink=1.8,inkw=3))
    for s in (538,565,593,620): dec('Glove'+sd,decal(g,Point(s,1046).buffer(9,3),vw,GP,4.5,ink=2.5,inkw=2.5))
    add('Hand'+sd,f(tube([(334,915,612,26,28),(338,950,604,28,34)],FUR,n=8)))
def finger(pts,r,claw,ow=.75):
    c=[tube([(*p,q) for p,q in zip(pts,r)],PINK,n=6,round0=False,ow=ow)]; a,b=np.array(pts[-2],float),np.array(pts[-1],float); d=nrm(b-a)
    if claw: c.append(spike(b+d*4,b+d*24+np.array(claw),8,7,CLAW,ow=.5))
    return c
for i,s in enumerate((536,565,594,621)):
    L=[0,8,4,-12][i]; add('HandL',*finger([(337,1052,s),(338,1090+L*.5,s-2),(330,1120+L,s-3),(316,1142+L,s-2)],[16,15.5,14,11],(-4,0,0)))
add('HandL',*finger([(312,985,572),(286,1022,552),(272,1052,543),(272,1078,541)],[19,17,15,11],(3,0,0)))
# ---------------- wrench: traced from the right-side view, in its own plane
WE,WH=np.array([-262,992,700.]),np.array([-489,1166,240.]); D=nrm(WH-WE); nW=np.array([-1,.12,.25]); nW=nrm(nW-D*nW.dot(D)); U=np.cross(nW,D); U=U if U[1]<0 else -U
sc=np.linalg.norm(WH-WE)/495; th=np.radians(16.4)
def w2(pts): 
    q=np.array(pts,float)-[625,1005]; return np.stack([(q[:,0]*np.cos(th)+q[:,1]*np.sin(th))*sc,q[:,0]*np.sin(th)-q[:,1]*np.cos(th)],1)
TW=lambda q:WE+np.outer(q[:,0],D)+np.outer(q[:,1],U)
GRIP=TW(np.array([[150.,0]]))[0]
hd=w2([(612,1038),(596,1025),(590,1003),(600,980),(622,969),(650,972),(800,1022),(930,1072),(985,1086),(1035,1076),(1068,1064),(1115,1060),(1160,1076),(1186,1106),(1201,1162),(1172,1152),(1150,1128),(1122,1122),(1100,1150),(1080,1196),(1064,1232),(1030,1212),(1010,1182),(985,1156),(940,1138),(800,1096)])
jw=w2([(1082,1192),(1100,1188),(1132,1200),(1170,1214),(1146,1230),(1108,1238),(1050,1234),(1056,1218)])
node('Wrench','HandR',GRIP); node('WrenchJaw','Wrench',TW(w2([(1075,1215)]))[0]); node('WrenchScrew','Wrench',TW(w2([(1046,1146)]))[0])
wr=slab(hd,TW,nW,17,MET,sidecol=METD,bev=4,ow=.9); add('Wrench',wr); wj=slab(jw,TW,nW,13,METL,sidecol=METD,bev=3,ow=.8); add('WrenchJaw',wj)
Lw=lambda pts:[tuple(q) for q in w2(pts)]
for sg in (1,-1):
    e1,e2,w=D,U,nW*sg; vw=(e1,e2,w); off=np.array([WE@e1,WE@e2]); g=lambda pts:[(a+off[0],b+off[1]) for a,b in Lw(pts)]
    dec('Wrench',decal(wr,strip(g([(690,1026),(975,1122)]),38).buffer(8).buffer(-6),vw,GROOVE,2.4,ink=1.2,inkw=3))
    dec('Wrench',decal(wr,Point(*g([(624,1005)])[0]).buffer(20,4),vw,METL,3,ink=1.8,inkw=3),decal(wr,Point(*g([(624,1005)])[0]).buffer(13,4),vw,INK,4))
    for p in ([(1074,1072),(1108,1066),(1090,1110),(1066,1128)],[(1136,1084),(1166,1092),(1180,1122),(1150,1108)],[(1012,1170),(1040,1186),(1052,1216),(1030,1206)],[(986,1094),(1010,1092),(1004,1112)]): dec('Wrench',decal(wr,Polygon(g(p)),vw,RUST,2.4))
    dec('WrenchJaw',decal(wj,Polygon(g([(1098,1196),(1130,1206),(1112,1230),(1090,1222)])),vw,RUST,2.2))
    dec('WrenchScrew',decal(wr,Polygon(g([(1032,1108),(1078,1122),(1062,1182),(1012,1164)])),vw,INK,3))
    for k in (.16,.38,.60,.82):
        a=np.array([(1032,1108),(1078,1122)],float); b=np.array([(1012,1164),(1062,1182)],float); q=a*(1-k)+b*k; q=q+[[7,0],[-7,0]]
        dec('WrenchScrew',decal(wr,strip(g(q),8),vw,SIL,6))
# right hand closed round the handle
for i,a in enumerate((112,137,162,187)):
    c=TW(np.array([[float(a),0]]))[0]; o=lambda n,u:tuple(c+nW*n+U*u)
    add('HandR',tube([(*o(28,24),13),(*o(36,-6),14),(*o(30,-36),14.5),(*o(2,-50),14),(*o(-24,-38),12.5),(*o(-31,-18),9.5)],PINK,n=6,ow=.75,ref=D))
o=lambda a,n,u:tuple(TW(np.array([[a,0.]]))[0]+nW*n+U*u)
add('HandR',tube([(-318,985,576,18),(*o(196,-28,38),17),(*o(214,-32,12),15),(*o(214,-26,-12),11)],PINK,n=6,ow=.75))
# knotted armband, left upper arm only
ab=tube([(243,566,640,46,56),(248,578,643,50,59),(262,622,653,46,53),(266,634,657,42,48)],lambda i,j:BAND,n=12,round0=False,round1=False,ow=.9); add('Armband',ab)
kn=np.array([300,590,672.]); add('Armband',ball(kn,(13,14,15),VESTL,nu=8,nv=5,ow=.7))
for tip,wd in (((362,522,742),19),((374,622,738),18)):
    d=np.array(tip)-kn; e=nrm(d); v=nrm(np.cross(e,(.75,0,-.65))); T=lambda q:kn+np.outer(q[:,0],e)+np.outer(q[:,1],v); L=np.linalg.norm(d); add('Armband',slab([(4,-6),(L*.55,-wd),(L,-4),(L*.72,wd*.9),(4,6)],T,np.cross(e,v),4,BAND,ow=.7))
# ---------------- legs
ul=[(112,985,622,84,108),(134,1040,602,70,86),(156,1095,576,59,70),(171,1148,548,53,61),(176,1180,538,53,57)]
ll=[(176,1180,538,52,55),(174,1206,548,51,53),(172,1226,558,43,45),(172,1262,580,47,47),(174,1288,591,56,56),(174,1302,597,53,53),(174,1312,600,44,43),(173,1390,607,30,32)]
yaw=np.radians(22); f_=np.array([np.sin(yaw),0,-np.cos(yaw)]); l_=np.array([np.cos(yaw),0,np.sin(yaw)]); AK=np.array(J['FootL'],float)
Q=lambda a,l,y:np.array([AK[0],0,AK[2]])+f_*a+l_*l+np.array([0,y,0])
def shoe(rows,col,bot=1490): return loft([np.array([Q(a,-w,bot),Q(a,w,bot),Q(a,w*1.03,bot-16),Q(a,w*.93,top+(bot-top)*.38),Q(a,w*.55,top),Q(a,-w*.55,top),Q(a,-w*.93,top+(bot-top)*.38),Q(a,-w*1.03,bot-16)]) for a,top,w in rows],col)
def leg():
    U1=tube(ul,TROU,n=12); L1=tube(ll,TROU,n=12,round1=False); C=[]
    C.append(tube([(174,1316,600,45,49),(174,1322,601,50,53),(173,1345,603,48,52),(172,1385,608,42,47),(172,1425,612,45,55)],BOOT,n=12,round0=False,round1=False))
    C.append(shoe([(-68,1420,30),(-58,1398,42),(-15,1380,48),(28,1388,50),(62,1412,55),(90,1430,60)],BOOT,1478))
    C.append(loft([np.array([Q(a,s*w,y) for s,y in ((-1,1476),(1,1476),(1,1490),(-1,1490))]) for a,w in ((-72,36),(-60,47),(-15,52),(40,55),(88,62))],SOLE,ow=.7))
    P=[shoe([(70,1438,50),(110,1440,57),(146,1452,58),(166,1466,54)],PINK)]
    for l,a1,sp in ((-46,206,-8),(-16,230,-3),(15,228,4),(45,204,10)):
        P.append(tube([(*Q(130,l,1470),17,17),(*Q(130+(a1-130)*.45,l+sp*.5,1461),17,16),(*Q(a1,l+sp,1473),13,12.5)],PINK,n=6,round0=False,ref=l_,ow=.8,ph=0)); P.append(spike(Q(a1+4,l+sp,1472),Q(a1+38,l+sp*1.4,1487.5),9,7.5,CLAW,ref=l_,ow=.55))
    return U1,L1,C,P
ul=[(*p[:3],p[3]-(3 if i==0 else 6),p[4]-(3 if i==0 else 6)) for i,p in enumerate(ul)]; ll=[(*p[:3],p[3]-6,p[4]-6) for p in ll]
U1,L1,BC,FC=leg()
laces=[]
for y,fw in ((1338,28),(1354,28),(1370,27),(1386,26),(1402,27)): laces.append((y,fw))
for sd,m in (('L',1),('R',-1)):
    f=(lambda c:c) if m>0 else mir
    u,l=f(U1),f(L1); add('UpperLeg'+sd,u); add('LowerLeg'+sd,l); add('Foot'+sd,*[f(c) for c in BC+FC])
    kp=Polygon([(-(400-580)*m-x*m,y) for x,y in ((26,1136),(4,1128),(-10,1142),(-34,1150),(-26,1172),(-36,1190),(-10,1200),(2,1230),(14,1200),(34,1186),(22,1168))])
    dec('UpperLeg'+sd,decal(u,kp,'front',GP,3,ink=1.8,inkw=3)); dec('LowerLeg'+sd,decal(l,kp,'front',GP,3,ink=1.8,inkw=3))
    dec('UpperLeg'+sd,decal(u,[(x*m,y) for x,y in ((152,1046),(168,1060),(186,1058),(176,1084),(160,1100),(162,1078),(146,1070))],'front',RUSTP if 0 else TROUL,2.4))
    for y,wd in laces:
        a=22 if y<1390 else 22; dv=view((f_[0]*m,0,f_[2])); cx=np.array([172*m,0,608])@dv[0]
        dec('Foot'+sd,decal([f(BC[0])],strip([(cx-wd*.8,y),(cx+wd*.8,y)],7),dv,SOLE if 0 else INK,2.6))
    dec('LowerLeg'+sd,decal(l,strip([(150*m,1246),(196*m,1238)],4),'front',INK,2),decal(l,strip([(140*m,1284),(186*m,1290)],4),'front',INK,2))
# ---------------- tail
tp=np.array([(0,945,738),(0,1010,772),(3,1112,816),(12,1220,856),(44,1328,918),(104,1408,1008),(180,1446,1110),(258,1452,1212),(332,1462,1300)],float); trd=[36,33,29,26,23,19,15,10,2.5]
names=['Tail']+['TailSegment%d'%i for i in range(2,9)]
def tcol(i,j): return PINKL if j in(2,3) else PINK
for i,nm in enumerate(names):
    node(nm,'Hips' if i==0 else names[i-1],tp[i]); a,b=tp[i],tp[i+1]; ra,rb=trd[i],trd[i+1]; last=i==7
    seg=tube([(*a,ra*.99),(*(a*.5+b*.5),(ra+rb)/2*1.01),(*b,rb)],PINK,n=8,round0=True,round1=not last); add(nm,seg)
    if i: d=nrm(b-a); add(nm,tube([(*(a+d*2),ra+1.8),(*(a+d*6.5),ra+1.6)],PINKD,n=8,round0=False,round1=False,ow=0))
def tris(n): return sum(len(c.F) for c in N[n]['comps']+N[n]['decals'])
if __name__=='__main__':
    for n in N: print(n,tris(n),end=' | ')
    print('\ntotal',sum(map(tris,N)))
