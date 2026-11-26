# -*- coding: utf-8 -*-
"""Compose les écrans du jeu en SVG (1920x1080) et la page de galerie.
Usage : python vectoriser.py   (une fois, crée vecteurs/*.svg à partir des planches validées)
        python build.py        (écrit les écrans *.svg et index.html)
Les personnages et les décors viennent de vecteurs/ (planches de concept art vectorisées).
L'interface (titres, boutons, jauges) est dessinée ici, avec les couleurs de la charte « DA »."""
import os, re, math
HERE = os.path.dirname(os.path.abspath(__file__)); VEC = os.path.join(HERE, 'vecteurs')
INK='#14101F'; NIGHT='#1C1830'; CARD='#2A2444'; PAPER='#FFF8EC'; MUTED='#B9B3D0'
RED='#FF3B3B'; YEL='#FFC81F'; TEAL='#19B5B0'; ORA='#FF7A1F'; PINK='#FF3DA8'; GOLD='#E8B23A'; GOLD_D='#A8740C'
BLUE='#2F7BFF'; GREEN='#2BB34A'; VIOLET='#8A2BE2'
S=f'stroke="{INK}" stroke-width="6" stroke-linejoin="round" stroke-linecap="round"'
S4=f'stroke="{INK}" stroke-width="4" stroke-linejoin="round" stroke-linecap="round"'
BUNGEE="Bungee, Impact, 'Arial Black', sans-serif"; ARCHIVO="Archivo, Arial, sans-serif"; MONO="'Space Mono', Consolas, monospace"

# ---------- vecteurs détaillés ----------
_cache = {}
def vec(name):
    """Renvoie (largeur, hauteur, contenu) d'un SVG de vecteurs/."""
    if name not in _cache:
        s = open(os.path.join(VEC, name + '.svg'), encoding='utf-8').read()
        w = float(re.search(r'width="([\d.]+)"', s).group(1)); h = float(re.search(r'height="([\d.]+)"', s).group(1))
        _cache[name] = (w, h, s[s.index('>', s.index('<svg')) + 1:s.rindex('</svg>')])
    return _cache[name]
USE_DEFS = False   # True : page HTML (un seul exemplaire de chaque vecteur, appelé par <use>)
def emb(name, x, y, h=None, w=None):
    """Place un vecteur : coin haut-gauche en (x,y), hauteur h ou largeur w."""
    vw, vh, inner = vec(name); k = (h / vh) if h else (w / vw)
    t = f'translate({x:.1f} {y:.1f}) scale({k:.4f})'
    if USE_DEFS and name.startswith('fond-'):
        return f'<image href="vecteurs/{name}.svg" x="{x}" y="{y}" width="{vw*k:.0f}" height="{vh*k:.0f}"/>'
    return f'<use href="#v-{name}" transform="{t}"/>' if USE_DEFS else f'<g transform="{t}">{inner}</g>'
def size(name, h): vw, vh, _ = vec(name); return vw * h / vh

# ---------- interface ----------
def g(inner, t='', cls=''):
    return '<g' + (f' transform="{t}"' if t else '') + (f' class="{cls}"' if cls else '') + f'>{inner}</g>'
def txt(x,y,s,size,fill=PAPER,font=BUNGEE,anchor='start',sw=0,rot=0,weight='400',ls=0,cls=''):
    s=s.replace('&','&amp;').replace('<','&lt;')
    base=f'x="{x}" y="{y}" font-family="{font}" font-size="{size}" font-weight="{weight}" text-anchor="{anchor}"'+(f' letter-spacing="{ls}"' if ls else '')
    out=(f'<text {base} fill="{INK}" stroke="{INK}" stroke-width="{sw}" stroke-linejoin="round">{s}</text>' if sw else '')+f'<text {base} fill="{fill}">{s}</text>'
    return g(out, f'rotate({rot} {x} {y})' if rot else '', cls) if (rot or cls) else out
def plate(x,y,w,h,col,rot=0,r=0,op=1):
    return g(f'<rect x="{x+10}" y="{y+12}" width="{w}" height="{h}" rx="{r}" fill="{INK}"/><rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{r}" fill="{col}" fill-opacity="{op}" {S}/>', f'rotate({rot} {x+w/2} {y+h/2})' if rot else '')
def btn(cx,cy,r,col,label,size=None):
    size=size or r*0.36
    return (f'<circle cx="{cx}" cy="{cy+10}" r="{r}" fill="{INK}"/><circle cx="{cx}" cy="{cy}" r="{r}" fill="{col}" stroke="{INK}" stroke-width="7"/>'
            f'<path d="M{cx-r*0.6:.0f} {cy-r*0.45:.0f} A{r*0.78:.0f} {r*0.78:.0f} 0 0 1 {cx:.0f} {cy-r*0.78:.0f}" stroke="#FFFFFF" stroke-width="{r/9:.0f}" fill="none" stroke-linecap="round" opacity=".7"/>')+txt(cx,cy+size*0.36,label,size,INK,BUNGEE,'middle')
def key(cx,cy,r=26):
    k=''
    for dy in (-r*0.95, r*0.95):
        k+=f'<circle cx="0" cy="{dy:.1f}" r="{r}" fill="{GOLD}" {S4}/><circle cx="0" cy="{dy:.1f}" r="{r*0.36:.1f}" fill="{GOLD_D}" {S4}/>'
    k+=f'<rect x="{-r*0.22:.1f}" y="{-r*0.3:.1f}" width="{r*0.44:.1f}" height="{r*0.6:.1f}" rx="4" fill="{GOLD}" {S4}/>'
    return g(g(k,'','spin-key'), f'translate({cx} {cy})')
def gauge(x,y,w,h,level):
    a,b=w*0.22,w*0.56
    return (f'<rect x="{x+8}" y="{y+10}" width="{w}" height="{h}" rx="{h/2}" fill="{INK}"/><clipPath id="gc{x}{y}"><rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{h/2}"/></clipPath>'
            f'<g clip-path="url(#gc{x}{y})"><rect x="{x}" y="{y}" width="{a}" height="{h}" fill="{RED}"/><rect x="{x+a}" y="{y}" width="{b}" height="{h}" fill="{GREEN}"/><rect x="{x+a+b}" y="{y}" width="{w-a-b}" height="{h}" fill="{VIOLET}"/></g>'
            f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{h/2}" fill="none" {S}/><path d="M{x+a} {y} V{y+h} M{x+a+b} {y} V{y+h}" stroke="{INK}" stroke-width="5"/>'
            f'<path d="M{x+w*level-16:.0f} {y-22} L{x+w*level+16:.0f} {y-22} L{x+w*level:.0f} {y+6} Z" fill="{PAPER}" {S4}/>')
def rays(cx,cy,n,col,op=.12,R=1900):
    out=''
    for i in range(n):
        a=2*math.pi*i/n; b=a+math.pi/n*0.9
        out+=f'<path d="M{cx} {cy} L{cx+R*math.cos(a):.0f} {cy+R*math.sin(a):.0f} L{cx+R*math.cos(b):.0f} {cy+R*math.sin(b):.0f} Z"/>'
    return f'<g fill="{col}" opacity="{op}">{out}</g>'
def shadow(cx,cy,rx,ry=None,op=.45): return f'<ellipse cx="{cx}" cy="{cy}" rx="{rx}" ry="{ry or rx*0.12}" fill="{INK}" opacity="{op}"/>'
def svg(body): return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1920 1080" width="1920" height="1080">{body}</svg>'
def grad(i,c,vertical=False,rev=False):
    o1,o2=('0','.9') if rev else ('.9','0')
    d='x1="0" y1="0" x2="0" y2="1"' if vertical else 'x1="0" y1="0" x2="1" y2="0"'
    return f'<defs><linearGradient id="{i}" {d}><stop offset="0" stop-color="{c}" stop-opacity="{o1}"/><stop offset="1" stop-color="{c}" stop-opacity="{o2}"/></linearGradient></defs>'

# ---------- écrans ----------
def ecran_titre():
    b=emb('fond-titre',0,0,h=1080)
    b+=grad('t-bas','#0A0614',True,True)+'<rect y="760" width="1920" height="320" fill="url(#t-bas)"/>'
    b+=shadow(1500,1010,300,30)+emb('clic-sprint',1090,440,h=600)
    b+=plate(310,60,800,370,YEL,-4)
    b+=g(txt(710,358,'OUT!',260,RED,BUNGEE,'middle',sw=18),'rotate(-4 710 245)')
    b+=plate(400,470,620,300,CARD,0,22,.96)
    b+=f'<rect x="424" y="494" width="572" height="112" rx="14" fill="{RED}" {S}/>'+txt(710,568,'1 JOUEUR · HISTOIRE',38,PAPER,BUNGEE,'middle')
    b+=f'<rect x="424" y="630" width="572" height="112" rx="14" fill="#3A3360" {S}/>'+txt(710,704,'2 JOUEURS · COURSE',38,MUTED,BUNGEE,'middle')
    b+=txt(710,838,"Traverse la maison avant l'aube.",40,PAPER,ARCHIVO,'middle',weight='600',sw=8)
    b+=btn(520,960,46,YEL,'B1',28)+txt(586,974,'VALIDER',30,PAPER,BUNGEE,sw=8)
    b+=txt(960,1052,'APPUIE SUR UN BOUTON',38,YEL,BUNGEE,'middle',sw=8,cls='blink-txt')
    b+=txt(1880,1050,'MEILLEUR TEMPS  CLI  04:12',26,PAPER,MONO,'end',weight='700',sw=6)
    return svg(b)
def ecran_selection():
    b=f'<rect width="1920" height="1080" fill="{NIGHT}"/>'+rays(960,1400,26,PINK,.08)
    b+=txt(960,120,'CHOISIS TON JOUET',88,YEL,BUNGEE,'middle',sw=12)+txt(960,176,'Quatre jouets oubliés dans le même bac.',32,MUTED,ARCHIVO,'middle')
    P=[('J1','CLIC',RED,'Robot de tôle à capuche','Nerveux · insolent','clic-34'),('J2','KWAK',BLUE,'Canard sur roulettes','Frimeur','kwak-34'),
       ('J3','BADABOUM',GREEN,'Singe à cymbales','Bruyant · chaotique','badaboum-34'),('J4','COSMO',ORA,'Petit extraterrestre astronaute','Héroïque · trop sûr de lui','cosmo-34')]
    for i,(j,n,c,d,t,v) in enumerate(P):
        x=110+i*435; sel=(i==0); y=215 if sel else 250
        b+=f'<rect x="{x+12}" y="{y+14}" width="395" height="700" rx="24" fill="{INK}"/><rect x="{x}" y="{y}" width="395" height="700" rx="24" fill="{CARD}" stroke="{c if sel else INK}" stroke-width="{12 if sel else 6}"/>'
        b+=f'<rect x="{x+18}" y="{y+18}" width="359" height="470" rx="14" fill="{PAPER}"/><rect x="{x+18}" y="{y+400}" width="359" height="88" rx="14" fill="{c}" opacity=".35"/>'
        hh=440; ww=size(v,hh); b+=emb(v,x+197-ww/2,y+34,h=hh)
        b+=f'<rect x="{x+30}" y="{y+30}" width="84" height="52" rx="26" fill="{c}" {S4}/>'+txt(x+72,y+68,j,30,PAPER,BUNGEE,'middle')
        b+=txt(x+197,y+556,n,52 if len(n)<7 else 44,PAPER if sel else MUTED,BUNGEE,'middle')
        b+=txt(x+197,y+606,d,26,PAPER,ARCHIVO,'middle',weight='600')+txt(x+197,y+646,t,24,MUTED,ARCHIVO,'middle')
        if sel: b+=f'<path d="M{x+167} {y-34} L{x+227} {y-34} L{x+197} {y-4} Z" fill="{YEL}" {S}/>'
    b+=btn(560,1010,38,PAPER,'◀ ▶',20)+txt(616,1022,'CHANGER',28,PAPER,BUNGEE)+btn(960,1010,38,YEL,'B1',24)+txt(1016,1022,'VALIDER',28,PAPER,BUNGEE)+btn(1360,1010,38,PAPER,'○',28)+txt(1416,1022,'RETOUR',28,PAPER,BUNGEE)
    return svg(b)
NIVEAUX = {
    1: ('LE BAC À JOUETS', 'fond-niveau1', 'clic-course', 760, 512, 190, '02:41', .52, .37),
    2: ('LE COULOIR', 'fond-niveau2', 'clic-regard', 720, 560, 200, '02:05', .40, .50),
    3: ('LA CUISINE', 'fond-niveau3', 'clic-sprint', 930, 342, 175, '01:22', .70, .68),
    4: ('LE JARDIN', 'fond-niveau4', 'clic-saut', 1140, 640, 210, '00:34', .18, .88),
}
def ecran_jeu(n=1):
    nom, fond, pose, cx, sol, hh, temps, jauge, aube = NIVEAUX[n]
    b=emb(fond,0,0,h=1080)
    ww=size(pose,hh); b+=shadow(cx,sol+4,70,8,.35)+emb(pose,cx-ww/2,sol-hh+4,h=hh)
    b+=f'<path d="M{cx-200} {sol-100} h80 M{cx-220} {sol-64} h70 M{cx-194} {sol-28} h60" stroke="{PAPER}" stroke-width="6" stroke-linecap="round" opacity=".7"/>'
    b+=grad(f'j-noir{n}','#0A0614')+f'<rect width="{300+n*60}" height="1080" fill="url(#j-noir{n})"/>'
    b+=plate(40,36,520,150,CARD,0,20)+key(104,110)+txt(160,84,'MANIVELLE',26,YEL,MONO,weight='700',ls=2)+gauge(160+n,112,360,40,jauge)
    b+=plate(700,36,520,84,YEL,-1.5,12)+txt(960,94,f'{n} · {nom}',36,INK,BUNGEE,'middle',rot=-1.5)
    b+=plate(1360,36,520,150,CARD,0,20)+txt(1390,84,"AVANT L'AUBE",26,YEL,MONO,weight='700',ls=2)+txt(1850,96,temps,52,RED if n==4 else PAPER,BUNGEE,'end')
    b+=f'<rect x="1390" y="126" width="460" height="22" rx="11" fill="#15205E" {S4}/><rect x="1390" y="126" width="{460*aube:.0f}" height="22" rx="11" fill="{ORA}"/><circle cx="{1390+460*aube:.0f}" cy="137" r="18" fill="{YEL}" {S4}/>'
    for i,(c,l,t) in enumerate(((YEL,'B1','SAUT'),(TEAL,'B2','GRAPPIN'),(GOLD,'B3','MANIVELLE'))):
        b+=btn(90+i*330,1000,42,c,l,28)+txt(146+i*330,1012,t,28,PAPER,BUNGEE,sw=8)
    b+=txt(1880,1014,f'{12480+n*3150:,}'.replace(',',' '),54,PAPER,BUNGEE,'end',sw=8)
    return svg(b)
def ecran_panne():
    b='<rect width="1920" height="1080" fill="#0D0A18"/><ellipse cx="1400" cy="560" rx="560" ry="520" fill="#2A2444" opacity=".8"/><ellipse cx="1400" cy="560" rx="380" ry="420" fill="#3A3360" opacity=".7"/>'
    b+=shadow(1400,985,280,30,.6)+emb('clic-panne',1400-size('clic-panne',800)/2,180,h=800)
    b+=txt(140,430,'…CLIC',250,PAPER,BUNGEE)+txt(150,530,'Le ressort est vide.',56,MUTED,ARCHIVO,weight='600')
    b+=plate(140,640,620,150,RED,-2,18)+g(txt(190,742,'CONTINUER ?',58,PAPER)+txt(700,742,'9',74,YEL,BUNGEE,'end'),'rotate(-2 450 715)')
    b+=btn(190,900,46,GOLD,'B3',28)+txt(256,914,'REMONTER LA CLÉ',32,PAPER,BUNGEE)+btn(190,1000,36,PAPER,'○',28)+txt(256,1012,'RETOUR AU MENU',28,MUTED,BUNGEE)
    return svg(b)
def ecran_score():
    b='<rect width="1920" height="1080" fill="#FF8A3D"/><rect width="1920" height="540" fill="#FF5C8A" opacity=".55"/>'+rays(1480,1080,24,YEL,.35)
    b+=f'<circle cx="1480" cy="1100" r="340" fill="{YEL}" {S}/>'+emb('clic-saut',1480-size('clic-saut',760)/2,60,h=760)
    b+=plate(100,70,900,170,YEL,-2,10)+txt(550,188,"AVANT L'AUBE !",86,INK,BUNGEE,'middle',rot=-2)+plate(100,300,900,330,CARD,0,22)
    for i,(k,v) in enumerate((('TEMPS','04:12'),('TOURS DE CLÉ','148'),('PANNES','2'),('SCORE','12 480'))):
        y=372+i*72; b+=txt(150,y,k,30,MUTED,MONO,weight='700',ls=2)+txt(950,y,v,48 if k=='SCORE' else 40,YEL if k=='SCORE' else PAPER,BUNGEE,'end')
    b+=txt(100,686,'TON NOM',30,INK,MONO,weight='700',ls=3)
    for i,ch in enumerate('CLI'):
        x=100+i*190; b+=plate(x,745,160,190,PAPER if i else YEL,0,18)+txt(x+80,888,ch,130,INK,BUNGEE,'middle')
        if i==0: b+=f'<path d="M{x+50} 728 L{x+110} 728 L{x+80} 700 Z" fill="{INK}"/><path d="M{x+50} 962 L{x+110} 962 L{x+80} 990 Z" fill="{INK}"/>'
    b+=plate(700,745,300,190,CARD,0,18)
    for i,(n,t) in enumerate((('1 MAT','03:58'),('2 CLI','04:12'),('3 RAF','04:40'))):
        b+=txt(730,806+i*52,n,30,YEL if i==1 else PAPER,MONO,weight='700')+txt(970,806+i*52,t,30,YEL if i==1 else PAPER,MONO,'end',weight='700')
    b+=btn(150,1028,34,YEL,'B1',22)+txt(200,1040,'LETTRE SUIVANTE',26,INK,BUNGEE)+txt(1880,1050,"Valeurs d'exemple",22,INK,MONO,'end',weight='700')
    return svg(b)
def planche_kit():
    b=f'<rect width="1920" height="1080" fill="{PAPER}"/>'+txt(60,90,'KIT VECTORIEL',60,INK)+txt(640,86,'Planches de concept art vectorisées : chaque dessin est un SVG.',28,'#55506A',ARCHIVO,weight='600')
    x=50
    for n,l in (('clic-course','COURSE'),('clic-sprint','SPRINT DE PANIQUE'),('clic-saut','SAUT'),('clic-glissade','GLISSADE'),('clic-regard','REGARD EN ARRIÈRE'),('clic-panne','PANNE')):
        w=size(n,285); b+=emb(n,x,170,h=285)+txt(x+w/2,500,l,20,INK,MONO,'middle',weight='700'); x+=w+30
    x=90
    for n,l in (('clic-face','CLIC · FACE'),('clic-34','CLIC · TROIS-QUARTS'),('kwak-34','KWAK'),('badaboum-34','BADABOUM'),('cosmo-34','COSMO')):
        w=size(n,440); b+=emb(n,x,570,h=440)+txt(x+w/2,1052,l,20,INK,MONO,'middle',weight='700'); x+=w+150
    return svg(b)

SCREENS=[('01-titre','Écran titre',ecran_titre,"Le titre OUT!, le choix du mode et le meilleur temps. « Appuie sur un bouton » clignote."),
 ('02-selection','Choix du jouet',ecran_selection,"Mode course à 2 joueurs. On change de jouet avec gauche et droite."),
 ('03-niveau1','En jeu · Le bac à jouets',lambda: ecran_jeu(1),"Niveau 1. En haut : la jauge de manivelle (vide, OK, surcharge), le nom du niveau, le temps avant l'aube. À gauche, l'obscurité qui poursuit Clic."),
 ('04-niveau2','En jeu · Le couloir',lambda: ecran_jeu(2),"Niveau 2. Clic regarde derrière lui : les lumières s'éteignent."),
 ('05-niveau3','En jeu · La cuisine',lambda: ecran_jeu(3),"Niveau 3. Clic sprinte sur le plan de travail, l'aspirateur-robot est à gauche. La jauge approche de la surcharge."),
 ('06-niveau4','En jeu · Le jardin',lambda: ecran_jeu(4),"Niveau 4. L'aube est presque là, la jauge est presque vide."),
 ('07-panne','Panne sèche',ecran_panne,"Quand le ressort est vide. Un compte à rebours laisse le temps de remonter la clé."),
 ('08-score','Niveau terminé',ecran_score,"Le temps, le score et la saisie du nom en 3 lettres, comme le demande la borne."),
 ('09-kit','Kit vectoriel',planche_kit,"Les six poses de Clic, ses vues de face et de trois-quarts, et les trois autres jouets.")]

if __name__=='__main__':
    for name,_,fn,_ in SCREENS:
        open(os.path.join(HERE,name+'.svg'),'w',encoding='utf-8').write(fn())
    USE_DEFS=True; figs=''; WH=' width="1920" height="1080"'
    for name,title,fn,desc in SCREENS:
        figs+=f'<section><div class="head"><span class="num">{name[:2]}</span><h2>{title}</h2></div><p class="desc">{desc}</p><div class="screen">{fn().replace(WH,"",1)}</div></section>\n'
    defs='<svg width="0" height="0" style="position:absolute" aria-hidden="true"><defs>'+''.join(f'<g id="v-{n}">{vec(n)[2]}</g>' for n in _cache if not n.startswith('fond-'))+'</defs></svg>'
    tpl=open(os.path.join(HERE,'page.tpl.html'),encoding='utf-8').read()
    out=tpl.replace('<!--SCREENS-->',defs+figs); open(os.path.join(HERE,'index.html'),'w',encoding='utf-8').write(out)
    print('ok', len(out)//1024, 'Ko pour index.html ;', {n: os.path.getsize(os.path.join(HERE,n+'.svg'))//1024 for n,_,_,_ in SCREENS})
