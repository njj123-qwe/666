"""Rebuild our metric prop prototypes and offline mesh preview. Python 3, no downloads."""
import math as m, json, random, struct, wave
from pathlib import Path
from collections import Counter
ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'kit'/'models'
SFX=ROOT/'kit'/'sfx'
for path in [OUT,SFX,ROOT/'preview']: path.mkdir(parents=True,exist_ok=True)
colors=dict(Teal='0F8886',Sea='19AE9D',Dark='15494F',Rubber='263145',Graphite='414C61',Orange='FF742B',
            Sun='FFB333',Milk='FFF1CF',Steel='99AFBB',Ice='DDEDEB',White='F7F9EA',Mint='72F8C0',
            Coral='F8544F',Ink='142635',Wood='DEA06A',Paper='FEDC60',Blue='337598',Lilac='9584BA')
def rgb(c): return [int(c[i:i+2],16)/255 for i in [0,2,4]]
def scale(a,t):return [x*t for x in a]
def add(a,b):return [x+y for x,y in zip(a,b)]
def sub(a,b):return [x-y for x,y in zip(a,b)]
def dot(a,b):return sum(x*y for x,y in zip(a,b))
def unit(a):return scale(a,1/m.sqrt(dot(a,a)))
def cross(a,b):return [a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]]
def fmt(v):return ' '.join(f'{x:.6f}' for x in v)
def ry(p,t):
    x,y,z=p
    return (x*m.cos(t)+z*m.sin(t),y,-x*m.sin(t)+z*m.cos(t))
def rz(p,t):
    x,y,z=p
    return (x*m.cos(t)-y*m.sin(t),x*m.sin(t)+y*m.cos(t),z)
catalog=[]
verts=[]; faces=[]; parts=[]
def solid(c,rings,mat,part):
    # All rings ordered the same way. Keep planar face normals for a faceted silhouette.
    n=len(rings[0]); first=len(verts); parts.append(part)
    for r in rings:verts.extend([[round(x,6) for x in p] for p in r])
    def poly(ids):
        a,b,d=[verts[i] for i in ids[:3]]
        if dot(cross(sub(b,a),sub(d,a)),sub(a,c))<0: ids=ids[::-1]
        for j in range(1,len(ids)-1):faces.append((len(parts)-1,mat,ids[0],ids[j],ids[j+1]))
    poly(list(range(first,first+n)))
    for k in range(len(rings)-1):
        for j in range(n):
            a=first+k*n+j; b=first+k*n+(j+1)%n
            poly([a,b,b+n,a+n])
    last=first+(len(rings)-1)*n
    poly(list(range(last,last+n)))
def box(part,mat,c,size,b=.009,yaw=0,tilt=0):
    x,y,z=scale(size,.5); b=min(b,x*.72,y*.72,z*.72); rings=[]
    for h,v in ([(-y,0),(y,0)] if b==0 else [(-y,b*.44),(-y+b*.46,0),(y-b*.46,0),(y,b*.44)]):
        a=x-v; d=z-v; g=b*.8-v*.8
        pts=[(-a,-d),(a,-d),(a,d),(-a,d)] if b==0 else [(-a+g,-d),(a-g,-d),(a,-d+g),(a,d-g),(a-g,d),(-a+g,d),(-a,d-g),(-a,-d+g)]
        rings.append([add(c,ry(rz((u,h,w),tilt),yaw)) for u,w in pts])
    solid(c,rings,mat,part)
def rod(part,mat,a,b,r,n=12):
    w=unit(sub(b,a)); u=unit(cross(w,(0,1,0) if abs(w[1])<.9 else (1,0,0))); v=cross(u,w)
    circle=[add(scale(u,r*m.cos(i*m.tau/n)),scale(v,r*m.sin(i*m.tau/n))) for i in range(n)]
    solid(scale(add(a,b),.5),[[add(p,q) for q in circle] for p in (a,b)],mat,part)
def save(key,label):
    # Manifold checks before writing assets.
    edges=Counter(); mats=sorted({f[1] for f in faces}); normals={}; lines=['# Off Duty | Y up, metres | palette sRGB',f'mtllib {key}.mtl']
    lines+=['v '+fmt(v) for v in verts]
    last=-1
    for part,mat,a,b,c in faces:
        if part!=last: lines.extend([f'o {parts[part]}_{part:02}',f'usemtl {mat}','s off']); last=part
        edges.update([(a,b),(b,c),(c,a)])
        norm=fmt(unit(cross(sub(verts[b],verts[a]),sub(verts[c],verts[a]))))
        if norm not in normals: normals[norm]=len(normals)+1; lines.append('vn '+norm)
        lines.append('f '+' '.join(str(i+1)+'//'+str(normals[norm]) for i in (a,b,c)))
    assert all(cnt==1 and edges[(b,a)]==1 for (a,b),cnt in edges.items())
    (OUT/(key+'.obj')).write_text('\n'.join(lines)+'\n',encoding='ascii')
    (OUT/(key+'.mtl')).write_text('\n'.join(f'newmtl {mat}\nKd {fmt(rgb(colors[mat]))}\nKs 0.06 0.06 0.06\nNs 20\nd 1.0\nillum 2\n' for mat in mats),encoding='ascii')
    dims=[round(max(ax)-min(ax),3) for ax in zip(*verts)]
    print(key,len(faces),dims)
    catalog.append(dict(id=key,name=label,v=verts[:],f=[[mat,a,b,c] for _,mat,a,b,c in faces],size=dims))
    verts.clear(); faces.clear(); parts.clear()

# Shared pads and orange rub rail. Travel direction +Z.
box('bumper','Orange',(0,.203,0),(.89,.104,1.35),.059)
box('platform','Teal',(0,.261,0),(.858,.056,1.312),.036)
box('mat','Dark',(0,.29,0),(.724,.012,1.18),.01)
for j in range(-5,6):box('rib','Teal',(0,.299,.095*j),(.63,.008,.022),0)
for s in [-1,1]:
    x=s*.357
    box('reflector','Milk',(s*.446,.205,.43),(.005,.042,.22),0)
    box('socket','Dark',(x,.309,-.56),(.11,.08,.134))
    rod('rail','Steel',(x,.30,-.56),(x,1.04,-.645),.027)
    rod('band','Orange',(x,.86,-.627),(x,.93,-.634),.032)
    for z in [-.49,.49]:
        box('fork','Steel',(x,.124,z),(.078,.106,.08))
        rod('tire','Rubber',(x-.035,.076,z),(x+.035,.076,z),.076,16)
        rod('hub','Steel',(x-.039,.076,z),(x+.039,.076,z),.045)
        rod('axle','Orange',(x-.043,.076,z),(x+.043,.076,z),.019)
rod('bar','Steel',(-.382,1.038,-.645),(.382,1.038,-.645),.028)
rod('grip','Dark',(-.32,1.038,-.645),(.32,1.038,-.645),.033)
for x in [-.315,.286]:rod('cap','Sun',(x,1.038,-.645),(x+.029,1.038,-.645),.034)
for i in [-1,0,1]:
    box('stripe','Milk',(i*.105,.203,.676),(.049,.071,.004),0,tilt=-.4)
save('PR_Cart','双人平板车')

for j in range(5):
    ang=j*m.tau/5
    box('spoke','Graphite',ry((0,.091,.143),ang),(.056,.05,.30),yaw=ang)
    a=ry((-.034,.043,.273),ang);b=ry((.034,.043,.273),ang)
    rod('tire','Rubber',a,b,.043)
    rod('cap','Steel',ry((-.036,.043,.273),ang),ry((.036,.043,.273),ang),.024)
rod('post','Ink',(0,.08,0),(0,.31,0),.059)
rod('piston','Steel',(0,.26,0),(0,.42,0),.036)
box('base','Rubber',(0,.402,0),(.51,.083,.46),.055)
box('seat','Teal',(0,.468,0),(.526,.09,.477),.061)
box('stem','Rubber',(0,.61,-.258),(.125,.403,.05))
box('back','Dark',(0,.806,-.255),(.512,.49,.108),.069)
box('pad','Teal',(0,.808,-.193),(.468,.436,.06),.039)
box('tab','Orange',(.221,.893,-.155),(.044,.075,.02))
for x in [-.282,.282]:
    box('rest','Ink',(x,.587,0),(.042,.23,.06))
    box('pad','Graphite',(x,.706,0),(.078,.045,.30))
rod('lever','Steel',(.08,.38,0),(.32,.33,0),.012)
box('knob','Orange',(.32,.335,0),(.057,.044,.093))
save('PR_Chair','漂移办公椅')

box('body','Steel',(0,.011,0),(.398,.022,.27))
box('gasket','Ink',(0,.023,0),(.396,.004,.265))
box('lid','Ice',(0,.031,0),(.398,.012,.27))
for x in [-.121,.121]:rod('hinge','Graphite',(x-.034,.021,-.131),(x+.034,.021,-.131),.007)
box('sticker','Teal',(0,.0378,0),(.06,.0015,.056),yaw=.18)
for j in range(2):box('pause','Milk',ry((.009-j*.018,.0387,0),.18),(.008,.0003,.028),0,yaw=.18)
box('tag','Orange',(.135,.0376,.069),(.068,.0014,.029),yaw=-.22)
save('PR_Laptop','抱紧的笔记本')

box('panel','Teal',(0,1.015,-.374),(1.6,.59,.049))
box('frame','Ice',(0,1.315,-.374),(1.6,.03,.052))
box('top','Milk',(0,.737,0),(1.6,.055,.74),.028)
box('edging','Wood',(0,.706,0),(1.575,.016,.727))
for x in [-.725,.725]:
    for z in [-.28,.28]:box('leg','Ice',(x,.35,z),(.06,.7,.06))
    box('shoe','Dark',(x,.021,0),(.078,.042,.646))
box('stand','Graphite',(0,.781,-.165),(.286,.033,.171))
box('support','Ink',(0,.936,-.19),(.07,.31,.06))
box('screen','Ink',(0,1.08,-.153),(.654,.37,.056))
box('sleep','Dark',(0,1.08,-.123),(.619,.329,.006),0)
box('status','Mint',(.28,.906,-.123),(.022,.007,.006),0)
box('keyboard','Graphite',(0,.784,.168),(.434,.035,.15))
for i in range(4):box('row','Steel',(0,.804,.121+i*.031),(.397,.008,.02),0)
box('mouse','Ice',(.355,.79,.162),(.069,.051,.108),.026)
for x,y,c in [(-.497,1.12,'Paper'),(-.592,.98,'Coral'),(.561,1.095,'Milk')]:
    box('memo',c,(x,y,-.346),(.1,.098,.005),0,tilt=x*.19)
rod('cup','Orange',(-.52,.766,.009),(-.52,.91,.009),.063)
rod('coffee','Ink',(-.52,.91,.009),(-.52,.911,.009),.056)
save('EN_Desk','开放工位')

box('body','Dark',(0,.21,0),(.612,.42,.148),.039)
box('fascia','Milk',(0,.21,.067),(.595,.397,.061),.035)
box('grille','Ink',(-.079,.21,.099),(.36,.304,.015))
for j in range(8):box('slat','Graphite',(-.079,.078+.037*j,.114),(.36,.019,.016),.005)
rod('ring','Steel',(.191,.126,.094),(.191,.126,.127),.054)
rod('dial','Teal',(.191,.126,.124),(.191,.126,.152),.042)
box('light','Coral',(.191,.30,.109),(.086,.045,.029))
save('PR_Speaker','返岗广播')

for s in [-1,1]:
    box('wall','Steel',(1.18*s,1.34,0),(.14,2.68,.34))
    box('frame','Dark',(1.081*s,1.31,0),(.061,2.62,.29))
    box('light','Mint',(s*1.08,1.293,.15),(.032,2.5,.015),0)
    box('inside','Teal',(s*1.083,1.3,-1.469),(.076,2.6,2.67))
    rod('rail','Steel',(s*.976,1.06,-.282),(s*.976,1.06,-2.628),.032)
box('lintel','Steel',(0,2.69,0),(2.5,.22,.34))
box('panel','Ink',(0,2.69,.176),(.48,.16,.03))
for s in [-1,1]:box('arrow','Mint',(s*.039,2.69,.195),(.124,.035,.016),0,tilt=s*.57)
box('back','Dark',(0,1.29,-2.788),(2.15,2.58,.08))
box('ceiling','Milk',(0,2.597,-1.4),(2.17,.06,2.7))
box('floor','Teal',(0,.01,-1.33),(2.154,.02,2.827),0)
box('mark','Mint',(0,.022,-1.3),(.22,.003,.88),0)
for s in [-1,1]:box('mark','Mint',(s*.254,.022,-1.527),(.79,.003,.213),0,yaw=-s*.75)
save('EN_Lift','下班电梯')
(ROOT/'preview'/'data.js').write_text('const models='+json.dumps(catalog,ensure_ascii=False,separators=(',',':'))+';\nconst shades='+json.dumps(colors)+';',encoding='utf-8')

# Synthesized one-shots. No recordings or stock sound library.
rng=random.Random(18)
def sine(f,t):return m.sin(m.tau*f*t)
def chime(t,f):
    if t<0:return 0
    return (1-m.exp(-290*t))*m.exp(-4.9*t)*(sine(f,t)+.27*sine(f*2.013,t)+.09*sine(f*3.911,t))
def write_sound(name,dur,fn):
    hz=48000; total=round(hz*dur)
    signal=[fn(i/hz)*min(1,i/96,(total-1-i)/1440) for i in range(total)]
    level=21000/max(map(abs,signal))
    with wave.open(str(SFX/(name+'.wav')),'wb') as f:
        f.setparams((1,2,hz,total,'NONE',''))
        f.writeframes(struct.pack('<%dh'%total,*[round(level*s) for s in signal]))
write_sound('SFX_OffDuty',1.8,lambda t:chime(t,659.25)+.9*chime(t-.25,523.25)+.7*chime(t-.54,783.99))
write_sound('SFX_Load',.46,lambda t:m.exp(-16*t)*sine(135+105*m.exp(-18*t),t)+.24*chime(t-.075,553)+rng.uniform(-.19,.19)*m.exp(-44*t))
write_sound('SFX_Recall',1.14,lambda t:sum(chime(t-i*.29,887-i*117)*(.8+.2*sine(24,t)) for i in range(3)))
write_sound('SFX_Delivered',1.53,lambda t:sum(chime(t-i*.115,n) for i,n in enumerate([523.25,659.25,783.99,1046.5])))
write_sound('SFX_Skid',.59,lambda t:m.sin(m.pi*t/.59)**2*(.35*rng.uniform(-1,1)+.52*sine(611-245*t,t+.00031*sine(14,t))+.23*sine(196+238*t,t)))
