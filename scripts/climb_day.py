#!/usr/bin/env python3
"""The town by day (2026-12-25, his six pictures of towns, shops and menus that "are really clear and understandable", over ours of flat night
paper that "looks like it's a 5 year old kindergarden project"): timbered houses, a tower, a shop with a striped awning, a cobbled square with the
great tree in its middle, drawn with an ink pen in lines and faces that know which side the light is on. Everything stands in metres before one
camera, so a house can be moved by its numbers. No picture is generated.

Since that evening it is late in the day (his "now it looks really good. still very mobiley, maybe slightly too childish": a blue sky with round white
clouds, bunting and a door in the tree are a picture book's town): the sun stands low on the right, walls are gold on that side and blue violet on
the other, long shadows fall to the left, a few windows are lit, roofs and cloth keep to earthy colours, and the strong ones are left to the heroes.

  python scripts/climb_day.py            into src/assets/art (then run unity_art.py), about 15 s
  python scripts/climb_day.py look <folder>     the same as PNGs in a folder

What it makes, all seen by the same camera, design px 1280 x 720 at twice the size:
  bg_road_town         the town without its tree and its shop
  ui_town_shop         the shop, open; ui_town_shop_shut   with its shutters and a lock, as it stands until his third fight (both cut out at SHOP)
  ui_tree_bare         the great tree's wood in its round bed of stone (cut out at TREE); its leaves are climb_tree.py
  ui_town_chain_1, _2  what the sign hangs on
"""
import base64
import io
import math
import random
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parent))
from climb_svg import shoot  # noqa: E402

ART = Path(__file__).resolve().parent.parent / "src" / "assets" / "art"
# Where the cut-out ones lie on the screen: x, y, w, h. The same numbers stand in Game/Fx/RoadTownStage.cs and Resources/Data/tree.json.
SHOP, TREE = (900, 200, 380, 350), (462, 150, 480, 364)

# --- An ink pen, a camera whose uprights stay upright, and faces one draws on in metres ---

INK,SHADED='#1a1322','#2b2450'
F,HY,CAM=1500.,236.,9.
def P(p): return (640+F*p[0]/p[2], HY+F*(CAM-p[1])/p[2])
def rgb(h): return tuple(int(h[i:i+2],16) for i in (1,3,5))
def hexa(c): return '#%02x%02x%02x'%tuple(max(0,min(255,round(v))) for v in c)
def mix(a,b,t): return hexa([x+(y-x)*t for x,y in zip(rgb(a),rgb(b))])
SUN,SHADE=(1.03,.90,.70),(.44,.41,.60)
def lit(c,k):
    """k 1: in the late sun, 0: in the shade (blue violet, as every shadow here)."""
    k=k*k*(3-2*k); return hexa([v*(s+(l-s)*k) for v,s,l in zip(rgb(c),SHADE,SUN)])
class Pen:
    def __init__(s,seed=1): s.o=[]; s.r=random.Random(seed); s.n=0; s.defs=[]
    def f(s,p): return f'{p[0]:.2f} {p[1]:.2f}'
    def path(s,pts,close=True): return 'M'+'L'.join(s.f(p) for p in pts)+('Z' if close else '')
    def rough(s,pts,amp=.5,step=26,close=True):
        """the hand: long edges swim a little."""
        out=[]; n=len(pts)
        for i in range(n if close else n-1):
            a,b=pts[i],pts[(i+1)%n]; d=math.dist(a,b); k=max(1,int(d//step)); out.append(a)
            nx,ny=(b[1]-a[1])/(d or 1),-(b[0]-a[0])/(d or 1)
            for j in range(1,k):
                t=j/k; w=s.r.uniform(-amp,amp); out.append((a[0]+(b[0]-a[0])*t+nx*w,a[1]+(b[1]-a[1])*t+ny*w))
        if not close: out.append(pts[-1])
        return out
    def poly(s,pts,fill='none',line=INK,w=1.6,op=1,clip=None,rough=.45,close=True,extra=''):
        if rough: pts=s.rough(pts,rough,close=close)
        s.raw(f'<path d="{s.path(pts,close)}" fill="{fill}"'+(f' stroke="{line}" stroke-width="{w:.2f}"' if line and w else '')+(f' opacity="{op}"' if op!=1 else '')+(f' clip-path="url(#{clip})"' if clip else '')+f' {extra}/>')
    def line(s,pts,w=1.2,line=INK,op=1,clip=None,rough=.4): s.poly(pts,'none',line,w,op,clip,rough,False)
    def raw(s,t): s.o.append(t)
    def curve(s,d,fill='none',line=INK,w=1.6,op=1,clip=None): s.raw(f'<path d="{d}" fill="{fill}"'+(f' stroke="{line}" stroke-width="{w:.2f}"' if line and w else '')+(f' opacity="{op}"' if op!=1 else '')+(f' clip-path="url(#{clip})"' if clip else '')+'/>')
    def circle(s,x,y,r,fill,line=INK,w=1.4,op=1,ry=None,clip=None): s.raw(f'<ellipse cx="{x:.2f}" cy="{y:.2f}" rx="{r:.2f}" ry="{(ry or r):.2f}" fill="{fill}"'+(f' stroke="{line}" stroke-width="{w:.2f}"' if line and w else '')+(f' opacity="{op}"' if op!=1 else '')+(f' clip-path="url(#{clip})"' if clip else '')+'/>')
    def clip(s,pts):
        s.n+=1; k=f'c{id(s)%9973}_{s.n}'; s.raw(f'<clipPath id="{k}"><path d="{s.path(pts)}"/></clipPath>'); return k
    def grad(s,stops,x1=0,y1=0,x2=0,y2=1):
        s.n+=1; k=f'g{id(s)%9973}_{s.n}'; s.raw(f'<linearGradient id="{k}" x1="{x1}" y1="{y1}" x2="{x2}" y2="{y2}">'+''.join(f'<stop offset="{o}" stop-color="{c}"/>' for o,c in stops)+'</linearGradient>'); return f'url(#{k})'
    def image(s,im,x,y,w,h,op=1,turn=0):
        f=io.BytesIO(); im.save(f,'PNG'); b=base64.b64encode(f.getvalue()).decode(); t=f' transform="rotate({turn} {x+w/2} {y+h/2})"' if turn else ''
        s.raw(f'<image x="{x:.1f}" y="{y:.1f}" width="{w:.1f}" height="{h:.1f}" href="data:image/png;base64,{b}"{t}'+(f' opacity="{op}"' if op!=1 else '')+'/>')
    def svg(s,w=1280,h=720): return f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}" stroke-linejoin="round" stroke-linecap="round">'+''.join(s.defs)+'\n'.join(s.o)+'</svg>'
class Face:
    """a flat piece of wall: metres to the right and up from its lower left corner."""
    def __init__(s,o,U,wide,high,k): s.o,s.U,s.w,s.h,s.k=o,U,wide,high,k
    def at(s,u,v): return P((s.o[0]+s.U[0]*u,s.o[1]+v,s.o[2]+s.U[2]*u))
    def box(s,u,v,w,h): return [s.at(u,v),s.at(u+w,v),s.at(u+w,v+h),s.at(u,v+h)]
    def px(s): return F/(s.o[2]+s.U[2]*s.w/2)

# --- Houses ---

LIGHT=(.80,.40,-.45)
def steps(n):
    d=sum(a*b for a,b in zip(n,LIGHT)); return 1 if d>.52 else .60 if d>.18 else .10
def norm(v): l=math.sqrt(sum(a*a for a in v)); return tuple(a/l for a in v)
def seen(n,p): return n[0]*(0-p[0])+n[1]*(CAM-p[1])+n[2]*(0-p[2])>0
STONES=['#b9b2ab','#a8a1a0','#c6beb2','#9c969a']
def stones(p,f,u0,v0,w,h,row=.42,cols=STONES,clip=None,lw=.9):
    y=v0; i=0
    while y<v0+h-.02:
        r=min(row*p.r.uniform(.88,1.12),v0+h-y); x=u0-(.35 if i%2 else 0)
        while x<u0+w:
            l=p.r.uniform(.55,1.05); a,b=max(x,u0),min(x+l,u0+w)
            if b-a>.08: p.poly(f.box(a,y,b-a,r),lit(p.r.choice(cols),f.k),INK,lw,rough=.35,clip=clip)
            x+=l
        y+=r; i+=1
WOOD='#8a5636'
def beam(p,f,u0,v0,u1,v1,t=.2,c=WOOD,lw=1.1,clip=None):
    d=math.hypot(u1-u0,v1-v0); nx,ny=-(v1-v0)/d*t/2,(u1-u0)/d*t/2
    p.poly([f.at(u0-nx,v0-ny),f.at(u1-nx,v1-ny),f.at(u1+nx,v1+ny),f.at(u0+nx,v0+ny)],lit(c,f.k),INK,lw,rough=.3,clip=clip)
def window(p,f,u,v,w=.95,h=1.25,arch=False,box=False,shut=None,glass='#7fa7b8',warm=False):
    warm=warm or p.r.random()<(.62 if f.k<.9 else .12); g='#ffca6a' if warm else glass
    if shut:
        for s in (-1,1):
            x=u-w*.5-.1 if s<0 else u+w+.1-.0
            a=u-.46 if s<0 else u+w+.06; q=f.box(a,v-.02,.4,h+.04); p.poly(q,lit(shut,f.k),INK,1); 
            for j in (.33,.66): p.line([f.at(a+.05,v+h*j),f.at(a+.35,v+h*j)],.8)
    p.poly(f.box(u-.12,v-.12,w+.24,h+.24),lit(WOOD,f.k),INK,1.3)
    if arch: q=[f.at(u,v),f.at(u+w,v)]+[f.at(u+w/2+w/2*math.cos(a*math.pi/8),v+h-w/2+w/2*math.sin(a*math.pi/8)) for a in range(9)]
    else: q=f.box(u,v,w,h)
    p.poly(q,g if warm else lit(g,.10+.75*f.k),INK,1.1,rough=0)
    k=p.clip(q)
    p.poly([f.at(u+w*.45,v),f.at(u+w*.85,v),f.at(u+w*1.2,v+h),f.at(u+w*.8,v+h)],mix(g if warm else lit(g,.10+.75*f.k),'#fff2cf',.45 if warm else .22),None,0,clip=k,rough=0)
    p.line([f.at(u+w/2,v),f.at(u+w/2,v+h)],1.1,clip=k,rough=0); p.line([f.at(u,v+h*.5),f.at(u+w,v+h*.5)],1.1,clip=k,rough=0)
    p.poly(f.box(u-.2,v-.26,w+.4,.16),lit('#a5704a',f.k),INK,1)
    if box:
        p.poly(f.box(u-.14,v-.56,w+.28,.32),lit('#9a5a38',f.k),INK,1.1); s=f.px()
        for i in range(6):
            x,y=f.at(u-.08+(w+.16)*i/5,v-.2+.09*(i%2)); p.circle(x,y,.15*s,lit('#5fa348',f.k),INK,.7)
        for i in range(5):
            x,y=f.at(u+(w)*i/4,v-.08+.08*(i%2)); p.circle(x,y,.085*s,lit(['#b8574e','#c98f45','#d8c3b4'][i%3],f.k),INK,.6)
def door(p,f,u,w=1.35,h=2.35,c='#9a6238'):
    a=[f.at(u,0),f.at(u+w,0)]+[f.at(u+w/2+w/2*math.cos(t*math.pi/10),h-w/2+w/2*math.sin(t*math.pi/10)) for t in range(11)]
    b=[f.at(u-.25,0),f.at(u+w+.25,0)]+[f.at(u+w/2+(w/2+.25)*math.cos(t*math.pi/10),h-w/2+(w/2+.25)*math.sin(t*math.pi/10)) for t in range(11)]
    p.poly(b,lit('#b9b2ab',f.k),INK,1.4,rough=0)
    for t in range(1,10): p.line([f.at(u+w/2+w/2*math.cos(t*math.pi/10),h-w/2+w/2*math.sin(t*math.pi/10)),f.at(u+w/2+(w/2+.25)*math.cos(t*math.pi/10),h-w/2+(w/2+.25)*math.sin(t*math.pi/10))],.9,rough=0)
    p.poly(a,lit(c,f.k),INK,1.3,rough=0); k=p.clip(a)
    for i in range(1,4): p.line([f.at(u+w*i/4,0),f.at(u+w*i/4,h)],.9,clip=k,rough=.2)
    for v in (.55,1.65): p.poly(f.box(u,v,w*.72,.12),lit('#4a4450',f.k),INK,.8,clip=k,rough=0)
    x,y=f.at(u+w*.82,1.1); p.circle(x,y,.07*f.px(),lit('#e8b84a',f.k),INK,.8)
def plaster(p,f,poly,wall,rows,seed):
    """timber on plaster: the wall's own shape `poly` in metres."""
    q=[f.at(*a) for a in poly]; p.poly(q,lit(wall,f.k),INK,1.6); k=p.clip(q)
    for i in range(3):   # a few marks where the plaster is worn
        u,v=p.r.uniform(.3,f.w-.6),p.r.uniform(.8,f.h-.3); p.poly([f.at(u,v),f.at(u+.5,v+.05),f.at(u+.62,v+.24),f.at(u+.2,v+.3)],mix(lit(wall,f.k),lit('#b98a62',f.k),.35),None,0,clip=k,rough=0)
    return k
def house(p,X,Z,w,d,h,rh,yaw,wall='#ecdcb8',roof='#cf6b3f',front='gable',base=.8,floor=2.75,door_at=None,win=2,warm=False,shut=None,boxes=False,chimney=None,full=.52,ov=.55,tall=1,sag=.12,top=True,cross=0,odd=1,cast=True):
    a=math.radians(yaw); ex=(math.cos(a),0,math.sin(a)); ez=(-math.sin(a),0,math.cos(a))
    def W(x,y,z): return (X+ex[0]*x+ez[0]*z, y, Z+ex[2]*x+ez[2]*z)
    # where it stands: a hard shadow to the lower left
    g=[W(-w/2,0,0),W(w/2,0,0),W(w/2,0,d),W(-w/2,0,d)]; s=[(q[0]-h*1.35,0,q[2]-h*.34) for q in g]
    if cast: p.poly([P(q) for q in (g[0],g[1],s[1],s[0],s[3],g[3])],SHADED,None,0,op=.46,rough=0)
    if cast=='only': return W
    sides=[]
    for o,U,l,n in ((W(-w/2,0,d),tuple(-c for c in ez),d,tuple(-c for c in ex)),(W(w/2,0,0),ez,d,ex),(W(-w/2,0,0),ex,w,tuple(-c for c in ez))):
        if seen(n,o): sides.append((o,U,l,n))
    lw=max(1.,min(2.2,F/Z/17))
    gable=front=='gable'
    for i,(o,U,l,n) in enumerate(sides):
        f=Face(o,U,l,h,steps(n)); isfront=U is ex; peak=(isfront==gable)
        shape=[(0,0),(l,0),(l,h)]+([(l/2,h+rh)] if peak else [])+[(0,h)]
        k=plaster(p,f,shape,wall,1,0)
        # beams
        fl=[base]+[v for v in (base+floor*j for j in range(1,5)) if v<h-.6]+[h]
        for v in fl[1:]: beam(p,f,0,v,l,v,.2,clip=k)
        n_=max(2,round(l/1.9))
        for j in range(n_+1): beam(p,f,l*j/n_,base,l*j/n_,h,.2 if 0<j<n_ else .26,clip=k)
        if peak:
            for t in ((.5,rh),(.25,rh*.5),(.75,rh*.5)): beam(p,f,l*t[0],h,l*t[0],h+t[1],.18,clip=k)
            beam(p,f,0,h+rh*.02,l*.25,h+rh*.36,.16,clip=k); beam(p,f,l,h+rh*.02,l*.75,h+rh*.36,.16,clip=k)
            if rh>2.3 and l>4: window(p,f,l/2-.42,h+.45,.84,min(1.25,rh*.42),arch=True,warm=warm)
        slim=abs(f.at(l,0)[0]-f.at(0,0)[0])/l<9
        for a_,b_ in zip(fl[:-1],fl[1:]):
            if slim: break
            for j in range(n_):
                u0,u1=l*j/n_,l*(j+1)/n_; r=p.r.random()
                if isfront and door_at is not None and a_==base and u0-.3<door_at*l<u1+.3: continue
                if r<full and b_-a_>1.7: window(p,f,(u0+u1)/2-.42,a_+(b_-a_)*.3,.84,min(1.25,(b_-a_)*.5),arch=p.r.random()<.35,box=boxes and p.r.random()<.7,shut=shut if u1-u0>1.7 else None,warm=warm)
                elif r<(1+full)/2: beam(p,f,u0+.1,a_+.1,u1-.1,b_-.1,.16,clip=k)
                elif r<.98: beam(p,f,u0+.1,b_-.1,u1-.1,a_+.1,.16,clip=k)
        if base: 
            stones(p,f,0,0,l,base,clip=k,lw=.8)
            p.line([f.at(0,base),f.at(l,base)],1.3)
        if isfront and door_at is not None: door(p,f,door_at*l-.67)
        # the roof's shadow on the wall
        if not peak: p.poly([f.at(0,h),f.at(l,h),f.at(l,h-.62),f.at(0,h-.62)],'#3a2a55',None,0,op=.34,rough=0,clip=k)
        else: p.poly([f.at(0,h),f.at(l/2,h+rh),f.at(l,h),f.at(l,h-.75),f.at(l/2,h+rh-.95),f.at(0,h-.75)],'#3a2a55',None,0,op=.34,rough=0,clip=k)
    # the roof: two hollow planes, the ridge sinks a little in the middle
    L=(d if gable else w)+2*ov; half=(w if gable else d)/2; run=half+ov; drop=rh*run/half
    def S(side,u,t):
        y=h+rh-drop*t-math.sin(math.pi*t)*rh*.07-sag*rh*.45*math.sin(math.pi*u)*(1-t*.6)+.05*rh*(abs(2*u-1)**3)*(1-t)
        along=-ov+L*u; across=side*run*t
        return W(across,y,along) if gable else W(-w/2+along,y,d/2+across)
    planes=[]
    for side in (-1,1):
        n=norm(tuple(c*side*rh+(half if i==1 else 0) for i,c in enumerate(ex if gable else ez)))
        planes.append((seen(n,S(side,.5,.5)),n,side))
    for vis,n,side in sorted(planes,key=lambda q:q[0]):
        if not vis: continue
        k_=steps(n); base_=lit(roof,k_)
        U=[i/10 for i in range(11)]; T=[i/6 for i in range(7)]
        ring=[P(S(side,u,0)) for u in U]+[P(S(side,1,t)) for t in T[1:]]+[P(S(side,u,1)) for u in U[::-1][1:]]+[P(S(side,0,t)) for t in T[::-1][1:-1]]
        # thickness at the eave
        e=[P(S(side,u,1)) for u in U]; px=F/Z
        p.poly(e+[(x,y+.2*px) for x,y in e[::-1]],lit('#6d4029',k_*.6),INK,lw,rough=0)
        p.poly(ring,base_,INK,lw*1.15,rough=.3); k=p.clip(ring)
        rows=max(5,round(math.hypot(run,drop)/.62)); dark=mix(base_,'#2a1830',.42); light=mix(base_,'#ffe9c4',.22)
        for i in range(rows):
            t0,t1=i/rows,(i+1)/rows; n2=max(5,round(L/.62)); off=.5*(i%2)
            for j in range(-1,n2+1):
                u0,u1=(j+off)/n2,(j+1+off)/n2; r=p.r.random(); u0c,u1c=max(0,u0),min(1,u1)
                if u1c<=u0c: continue
                if r<.16*odd: p.poly([P(S(side,u0c,t0)),P(S(side,u1c,t0)),P(S(side,u1c,t1)),P(S(side,u0c,t1))],mix(base_,light,.6) if r<.07*odd else mix(base_,dark,.3),None,0,clip=k,rough=0)
            # each course hangs in small bows
            pts=[]
            for j in range(-1,n2+1):
                for m in range(4):
                    u=(j+off+m/4)/n2
                    if 0<=u<=1: x,y=P(S(side,u,t1)); pts.append((x,y+(-.05 if m==0 else .05)*px))
            if i<rows-1: p.line(pts,.95*lw*.7,dark,.85,clip=k,rough=0)
            for j in range(n2):
                if p.r.random()<.38:
                    u=(j+off)/n2
                    if 0<u<1: p.line([P(S(side,u,t0+.012)),P(S(side,u,t1))],.8*lw*.7,dark,.85,clip=k,rough=0)
        # light along the ridge
        p.line([P(S(side,u,.05)) for u in U],1.5*lw*.8,light,.8,clip=k,rough=0)
    # chimney
    if chimney:
        cu,ct,side,ch=chimney; c=S(side,cu,ct); cw=.95
        for o,U,l,n in ((( c[0]-ex[0]*cw/2-ez[0]*0,0,c[2]-ex[2]*cw/2),ex,cw,tuple(-q for q in ez)),((c[0]+ex[0]*cw/2,0,c[2]+ex[2]*cw/2),ez,cw,ex),((c[0]-ex[0]*cw/2+ez[0]*cw,0,c[2]-ex[2]*cw/2+ez[2]*cw),tuple(-q for q in ez),cw,tuple(-q for q in ex))):
            if not seen(n,o): continue
            f=Face((o[0],c[1]-.7,o[2]),U,l,ch+.7,steps(n)); stones(p,f,0,0,l,ch+.7,.36,lw=.8); p.poly(f.box(0,0,l,ch+.7),'none',INK,lw)
            p.poly(f.box(-.1,ch+.55,l+.2,.26),lit('#8b858c',f.k),INK,1.2)
    # the boards along the gable, the ridge beam
    if True:
        for u in (0,1):
            face_n=tuple(-c for c in ez) if gable else tuple(-c for c in ex)
            if u==1: face_n=tuple(-c for c in face_n)
            if not seen(face_n,S(1,u,0)): continue
            kk=steps(face_n)
            for side in (-1,1):
                T=[i/6 for i in range(7)]; up=[P(S(side,u,t)) for t in T]; px=F/S(side,u,.5)[2]
                lowb=[(x,y+.42*px) for x,y in up]
                p.poly(up+lowb[::-1],lit('#a9693e',kk),INK,lw*1.1,rough=0)
                p.line([(x,y+.1*px) for x,y in up],1,mix(lit('#a9693e',kk),'#ffe1b0',.45),rough=0)
            x,y=P(S(1,u,0)); r=.3*F/S(1,u,0)[2]; p.poly([(x-r*.7,y-r*.6),(x+r*.7,y-r*.6),(x+r*.8,y+r*.9),(x,y+r*1.5),(x-r*.8,y+r*.9)],lit('#8a5030',kk),INK,lw,rough=0)
    return W

# --- What stands about ---

def union(p,cs,fill,line=INK,w=1.5,op=1):
    """round shapes grown together: one line round all of them."""
    if line: 
        for x,y,r in cs: p.circle(x,y,r+w*.9,line,None,0,op)
    for x,y,r in cs: p.circle(x,y,r,fill,None,0,op)
def cloud(p,x,y,s,line='#6b6c94'):
    """a long bank that lies flat in the air, its under side lit by the low sun"""
    r=p.r
    for dx,dy,l,h in ((-34,0,78,9),(30,7,92,8),(-6,-9,46,7),(74,14,44,5),(-88,8,40,5)):
        dx+=r.uniform(-8,8); X,Y,L,H=x+dx*s,y+dy*s,l*s*r.uniform(.9,1.15),h*s
        up=[(X-L,Y+H*.3)]+[(X-L+2*L*i/7,Y-H*(.35+.65*math.sin(math.pi*i/7))*r.uniform(.72,1.15)) for i in range(1,7)]+[(X+L,Y+H*.1)]
        low=[(X+L*.72,Y+H*.42),(X+L*.25,Y+H*.62),(X-L*.2,Y+H*.5),(X-L*.62,Y+H*.62)]
        d='M'+' '.join(f'{u:.1f} {v:.1f}' for u,v in up[:1])+''.join(f'Q{(u0+u1)/2:.1f} {min(v0,v1)-H*.18:.1f} {u1:.1f} {v1:.1f}' for (u0,v0),(u1,v1) in zip(up[:-1],up[1:]))+''.join(f'L{u:.1f} {v:.1f}' for u,v in low)+'z'
        p.curve(d,'#9d9ab9',line,1.2); 
        p.curve(f'M{X-L*.55:.1f} {Y+H*.52:.1f}Q{X+L*.1:.1f} {Y-H*.1:.1f} {X+L*.96:.1f} {Y+H*.12:.1f}L{X+L*.72:.1f} {Y+H*.42:.1f}L{X+L*.25:.1f} {Y+H*.62:.1f}L{X-L*.2:.1f} {Y+H*.5:.1f}z','#f6d0ab',None)
def ridge(p,y0,amp,step,fill,light,line,seed,w=1.4,snow=None):
    r=random.Random(seed); xs=list(range(-60,1360,step)); pts=[(x+r.uniform(-.3,.3)*step,y0-amp*(r.random()**1.4 if i%2 else .25*r.random())) for i,x in enumerate(xs)]
    p.poly(pts+[(1360,520),(-60,520)],fill,line,w,rough=.9)
    for i in range(1,len(pts)-1):
        a,b,c=pts[i-1],pts[i],pts[i+1]
        if b[1]<a[1] and b[1]<c[1]:
            h=min(a[1],c[1])-b[1]; m=(b[0]+h*.12,b[1]+h*.55); n=(b[0]-h*.10,b[1]+h*1.0)
            p.poly([b,c,(c[0],c[1]+30),(n[0]+h*.3,b[1]+h*1.5),n,m],light,None,0,rough=.8)
            if snow and h>34:
                s=.36; l=(b[0]+(a[0]-b[0])*s,b[1]+(a[1]-b[1])*s); q=(b[0]+(c[0]-b[0])*s,b[1]+(c[1]-b[1])*s)
                p.poly([b,q,(b[0]+(q[0]-b[0])*.55,q[1]-h*.10),(b[0]+h*.03,q[1]+h*.04),(b[0]+(l[0]-b[0])*.5,l[1]-h*.08),l],snow,line,w*.8,rough=.5)
def pine(p,x,y,h,c,line=INK,w=1.1):
    r=p.r; t=5; W=h*.24
    p.poly([(x-h*.03,y),(x+h*.03,y),(x+h*.03,y-h*.14),(x-h*.03,y-h*.14)],'#6d4a35',line,w*.8,rough=0)
    left,right=[],[]
    for i in range(t):
        a=y-h*.1-h*.9*(i/t); b=y-h*.1-h*.9*((i+.86)/t); q=W*(1-i/t)**.85
        left+= [(x-q,a+h*.03),(x-q*.42,b)]; right+=[(x+q,a+h*.03),(x+q*.42,b)]
    pts=left+[(x,y-h)]+right[::-1]
    p.poly(pts,c,line,w,rough=.6); 
    p.poly([(x+W*.06,y-h*.1)]+[q for q in right]+[(x,y-h*.98)],mix(c,'#f0b878',.30),None,0,rough=.4)
    if line and h>46:
        for i in range(1,t): 
            a=y-h*.1-h*.9*(i/t); q=W*(1-i/t)**.85; p.line([(x-q*.5,a+h*.035),(x-q*.1,a+h*.01),(x+q*.4,a+h*.04)],w*.7,line,.7)
def bush(p,x,y,w,c='#5fa348',flowers=None,lw=1.5):
    r=p.r; n=max(4,round(w/13)); cs=[]
    for i in range(n):
        u=(i+.5)/n; cs.append((x-w/2+w*u,y-w*.13-w*.13*math.sin(math.pi*u)+r.uniform(-1,1),w*.62/n+w*.075*math.sin(math.pi*u)+3))
    cs+= [(x-w*.12,y-w*.27,w*.14),(x+w*.16,y-w*.25,w*.13)]
    union(p,cs,mix(c,'#1d3a4a',.34),INK,lw); union(p,[(a+w*.02,b-w*.035,q*.86) for a,b,q in cs],c,None); union(p,[(a+w*.05,b-w*.075,q*.52) for a,b,q in cs[::2]+cs[-2:]],mix(c,'#e8f59a',.36),None)
    for i in range(int(w/7)):
        u,v=r.uniform(-.42,.42)*w,r.uniform(.04,.30)*w; p.line([(x+u-2.4,y-v),(x+u,y-v+1.8),(x+u+2.6,y-v-.6)],.9,mix(c,'#122a30',.62),.9,rough=0)
    if flowers:
        for i in range(int(w/9)): p.circle(x+r.uniform(-.42,.42)*w,y-r.uniform(.08,.36)*w,2.5,r.choice(flowers),INK,.8)
def tower(p,X,Z,w,h,yaw,rh=6,roof='#3f6f9f',flag='#d8412a',mast=2.6):
    a=math.radians(yaw); ex=(math.cos(a),0,math.sin(a)); ez=(-math.sin(a),0,math.cos(a)); W=lambda x,y,z:(X+ex[0]*x+ez[0]*z,y,Z+ex[2]*x+ez[2]*z)
    lw=max(1,min(2,F/Z/15))
    for q,y0,y1 in ((0,0,h),(.45,h,h+2.6)):
        a_=w/2+q
        for o,U,n in ((W(-a_,y0,w+q),tuple(-c for c in ez),tuple(-c for c in ex)),(W(a_,y0,-q),ez,ex),(W(-a_,y0,-q),ex,tuple(-c for c in ez))):
            if not seen(n,o): continue
            f=Face((o[0],y0,o[2]),U,w+2*q,y1-y0,steps(n)); l=f.w
            p.poly(f.box(0,0,l,f.h),lit('#b9b2ab',f.k),INK,lw)
            stones(p,f,0,0,l,f.h,.62,lw=.75)
            if q: 
                p.poly([f.at(0,0),f.at(l,0),f.at(l,.34),f.at(0,.34)],lit('#8b858c',f.k),INK,lw*.8)
                window(p,f,l/2-.55,.85,1.1,1.35,arch=True)
            else:
                for v in (h*.36,h*.66): p.poly([f.at(l/2-.22,v),f.at(l/2+.22,v),f.at(l/2+.22,v+1.1),f.at(l/2,v+1.45),f.at(l/2-.22,v+1.1)],'#33304a',INK,1,rough=0)
            p.poly(f.box(0,0,l,f.h),'none',INK,lw)
    a_=w/2+1.05; y=h+2.6; top=(X+ez[0]*w/2,y+rh,Z+ez[2]*w/2)
    c=[W(-a_,y-.15,-1.05),W(a_,y-.15,-1.05),W(a_,y-.15,w+1.05),W(-a_,y-.15,w+1.05)]
    for i,j,n in ((3,0,tuple(-q for q in ex)),(1,2,ex),(0,1,tuple(-q for q in ez))):
        n=norm((n[0]*.8,.5,n[2]*.8)); 
        if not seen(n,c[i]): continue
        A,B=c[i],c[j]
        def S(u,t): 
            b=tuple(q+(r-q)*u for q,r in zip(A,B)); k=t**1.25; return (top[0]+(b[0]-top[0])*k,top[1]+(b[1]-top[1])*t,top[2]+(b[2]-top[2])*k)
        T=[k/8 for k in range(9)]; ring=[P(S(0,t)) for t in T]+[P(S(1,t)) for t in T[::-1]]; col=lit(roof,steps(n)); p.poly(ring,col,INK,lw*1.1,rough=0); k=p.clip(ring); dark=mix(col,'#2a1830',.45)
        for r_ in range(1,9):
            t=r_/9; m=max(3,int(8*t)); pts=[]
            for q in range(m*4+1): x,y_=P(S(q/m/4,t)); pts.append((x,y_+(.06 if q%4 else -.05)*F/Z))
            p.line(pts,.9,dark,.9,clip=k,rough=0)
        p.poly([P(S(0,1)),P(S(1,1)),(P(S(1,1))[0],P(S(1,1))[1]+.2*F/Z),(P(S(0,1))[0],P(S(0,1))[1]+.2*F/Z)],lit('#6d4029',steps(n)*.6),INK,lw*.8,rough=0)
    x,y=P(top); s=F/Z; p.line([(x,y),(x,y-mast*s)],lw*1.2); p.curve(f'M{x} {y-(mast-.1)*s}q{1.2*s} {-.5*s} {2.2*s} {.1*s}t{1.5*s} {-.1*s}l{-.7*s} {.75*s}l{.6*s} {.6*s}q{-1.2*s} {.5*s} {-2.2*s} {0}t{-1.4*s} {-.1*s}z',flag,INK,lw*.8)
def banner(p,x,y,w,h,c,art=None):
    p.poly([(x-w/2-3,y-3),(x+w/2+3,y-3),(x+w/2+3,y+1),(x-w/2-3,y+1)],'#8a5636',INK,1.1,rough=0); p.poly([(x-w/2,y),(x+w/2,y),(x+w/2,y+h),(x,y+h-w*.3),(x-w/2,y+h)],c,INK,1.3,rough=.2)
    p.poly([(x+w*.18,y),(x+w/2,y),(x+w/2,y+h),(x+w*.18,y+h-w*.2)],mix(c,'#ffffff',.18),None,0,rough=0)
def barrel(p,x,y,h):
    w=h*.38; p.curve(f'M{x-w*.82} {y-h}C{x-w*1.18} {y-h*.7} {x-w*1.18} {y-h*.3} {x-w*.82} {y}Q{x} {y+h*.13} {x+w*.82} {y}C{x+w*1.18} {y-h*.3} {x+w*1.18} {y-h*.7} {x+w*.82} {y-h}z','#a5673c',INK,1.5)
    p.curve(f'M{x-w*.82} {y-h}C{x-w*1.18} {y-h*.7} {x-w*1.18} {y-h*.3} {x-w*.82} {y}Q{x-w*.6} {y+h*.06} {x-w*.3} {y+h*.08}C{x-w*.55} {y-h*.3} {x-w*.55} {y-h*.7} {x-w*.3} {y-h*.95}z','#7c4a35',None)
    for t in (.24,.76): p.curve(f'M{x-w*1.05} {y-h*t}Q{x} {y-h*t+h*.15} {x+w*1.05} {y-h*t}l0 {h*.085}Q{x} {y-h*t+h*.235} {x-w*1.05} {y-h*t+h*.085}z','#6a6673',INK,1)
    p.circle(x,y-h,w*.82,'#c98a56',INK,1.3,ry=h*.12)
def crate(p,x,y,s,c='#b57a48'):
    p.poly([(x-s*.5,y-s*.86),(x+s*.36,y-s*.92),(x+s*.36,y),(x-s*.5,y+s*.04)],c,INK,1.5,rough=.3); p.poly([(x+s*.36,y-s*.92),(x+s*.62,y-s*1.06),(x+s*.62,y-s*.16),(x+s*.36,y)],mix(c,'#ffe2b0',.28),INK,1.4,rough=.3); p.poly([(x-s*.5,y-s*.86),(x-s*.22,y-s*1.0),(x+s*.62,y-s*1.06),(x+s*.36,y-s*.92)],mix(c,'#ffe2b0',.5),INK,1.4,rough=.3)
    for v in (.3,.6): p.line([(x-s*.5,y-s*.9*v+s*.02),(x+s*.36,y-s*.92*v),(x+s*.62,y-s*.92*v-s*.15)],1,rough=.2)
    p.line([(x-s*.46,y),(x+s*.32,y-s*.88)],2.2,mix(c,'#3a2030',.5),rough=0)
def lamp(p,x,y,h):
    p.poly([(x-2.2,y),(x+2.2,y),(x+1.6,y-h),(x-1.6,y-h)],'#4a4152',INK,1.3,rough=0); p.poly([(x-6,y),(x+6,y),(x+4,y-6),(x-4,y-6)],'#5a5164',INK,1.2,rough=0)
    g=h*.12; y-=h; p.poly([(x-g*.6,y),(x+g*.6,y),(x+g*.85,y-g*1.5),(x-g*.85,y-g*1.5)],'#fbd674',INK,1.4,rough=0); p.line([(x,y),(x,y-g*1.5)],1,rough=0); p.poly([(x-g*1.1,y-g*1.5),(x+g*1.1,y-g*1.5),(x,y-g*2.3)],'#4a4152',INK,1.3,rough=0)

# --- The great tree ---

def smooth(pts,n=7):
    out=[]; q=[pts[0]]+list(pts)+[pts[-1]]
    for i in range(1,len(q)-2):
        a,b,c,d=q[i-1:i+3]
        for j in range(n):
            t=j/n; out.append(tuple(.5*((2*b[k])+(c[k]-a[k])*t+(2*a[k]-5*b[k]+4*c[k]-d[k])*t*t+(3*b[k]-a[k]-3*c[k]+d[k])*t**3) for k in range(len(b))))
    return out+[tuple(pts[-1])]
def along(c):
    """which way is its lit side (up and to the right), the same all the way along."""
    n=len(c); d=[]
    for i in range(n):
        a,b=c[max(0,i-1)],c[min(n-1,i+1)]; l=math.hypot(b[0]-a[0],b[1]-a[1]) or 1; d.append((-(b[1]-a[1])/l,(b[0]-a[0])/l))
    s=sum(q[0]*.8-q[1]*.6 for q in d); g=1 if s>=0 else -1
    return [(q[0]*g,q[1]*g) for q in d]
def strip(pts,off=0,wide=1,thin=0):
    """x, y, half width along a bough: its outline. `off`: moved to its lit side by so much of its width. `thin`: it begins as a point and is whole after
    so much of its length, so that a light or a shadow does not end in a step where the bough comes out of another; under 0: pointed at both ends."""
    c=smooth(pts); N=along(c); L,Rr=[],[]; n=len(c); full=wide
    for i,((x,y,w),(nx,ny)) in enumerate(zip(c,N)):
        u=i/(n-1); wide=full*(max(0,min(1,(u-.4*thin)/(.6*thin))) if thin>0 else min(1,u/-thin,(1-u)/-thin)**.7 if thin else 1)
        x+=nx*w*off; y+=ny*w*off; L.append((x-nx*w*wide,y-ny*w*wide)); Rr.append((x+nx*w*wide,y+ny*w*wide))
    return L+Rr[::-1],c
def inside(x,y,pts):
    """is this point in that outline."""
    r=False; j=pts[-1]
    for i in pts:
        if (i[1]>y)!=(j[1]>y) and x<(j[0]-i[0])*(y-i[1])/(j[1]-i[1])+i[0]: r=not r
        j=i
    return r
BARK='#8a5a3c'
def blade(p,x,y,a,l,c,lw=1.5):
    """one young leaf from x, y, `a` degrees (0 right, 90 up), `l` long, with its rib."""
    u,v=math.cos(math.radians(a)),-math.sin(math.radians(a)); n,m=-v,u
    at=lambda k,q:f'{x+u*l*k+n*l*q:.1f} {y+v*l*k+m*l*q:.1f}'
    p.curve(f'M{at(0,0)}C{at(.25,.34)} {at(.72,.30)} {at(1,0)}C{at(.72,-.30)} {at(.25,-.34)} {at(0,0)}z',c[0],INK,lw)
    p.curve(f'M{at(.10,0)}C{at(.30,.22)} {at(.70,.20)} {at(.92,0)}z',c[1],None)
    p.curve(f'M{at(.04,0)}L{at(.74,0)}','none',mix(c[0],INK,.6),1)
YOUNG=(('#3f6f45','#86984a'),('#5b8048','#b3a955'),('#33603f','#6d8a48'))
def sprigs(p,boughs,K):
    """young leaves: a fan at the end of every bough, and single ones along its outer half. The clumps of climb_tree.py lie over them later."""
    r=random.Random(31)
    for q in boughs:
        c=smooth(q); n=len(c); side=1; went=0
        for i in range(n//2,n-3):
            went+=math.dist(c[i][:2],c[i-1][:2])
            if went<17*K or c[i][2]>13*K: continue
            went=0; side=-side; (x,y,w),(x1,y1,_)=c[i],c[i+1]; a=math.degrees(math.atan2(y-y1,x1-x))
            blade(p,x-side*math.sin(math.radians(a))*w*.7,y-side*math.cos(math.radians(a))*w*.7,a+side*r.uniform(38,62),K*r.uniform(17,22),r.choice(YOUNG),1.4)
        (x0,y0,_),(x,y,_)=c[-3],c[-1]; a=math.degrees(math.atan2(y0-y,x-x0)); some=[-62,58,-32,30,-2]
        for d in some: blade(p,x-(x-x0)*.3,y-(y-y0)*.3,a+d+r.uniform(-7,7),K*(27-abs(d)*.10+r.uniform(-2,2)),r.choice(YOUNG),1.5)
def trunk(p,X,Y,K=1,ring=True,door=True):
    """the great tree's wood, its foot's middle at X, Y; a round bed of stone round it."""
    T=lambda pts: [(X+x*K,Y+y*K,w*K) for x,y,w in pts]
    if ring:
        a,b=212*K,52*K; h=21*K; y0=Y+9*K
        p.circle(X-a*.12,y0+h*1.05,a*1.10,SHADED,None,0,.46,ry=b*1.12)
        p.curve(f'M{X-a} {y0}A{a} {b} 0 0 0 {X+a} {y0}l0 {h}A{a} {b} 0 0 1 {X-a} {y0+h}z',lit('#b9b2ab',.6),INK,2)
        n=30
        for row in (0,1):
            for i in range(n):
                t0,t1=[math.pi-(i+j+.5*row)*math.pi/n for j in (0,1)]; t1=max(t1,0)
                if t0<=0: continue
                k=.25+.75*max(0,math.cos((t0+t1)/2-.9)); f=lambda t,v:(X+a*math.cos(t),y0+b*math.sin(t)+v*h)
                p.poly([f(t0,row*.5),f(t1,row*.5),f(t1,row*.5+.5),f(t0,row*.5+.5)],lit(p.r.choice(STONES),k),INK,1.1,rough=.2)
        p.circle(X,y0,a,'#cfc7bb',INK,2,ry=b); 
        for i in range(n): t=2*math.pi*i/n; p.line([(X+a*math.cos(t),y0+b*math.sin(t)),(X+a*.905*math.cos(t),y0+b*.88*math.sin(t))],1.1,rough=0)
        p.circle(X,y0,a*.905,'#55713f',INK,1.6,ry=b*.88); p.circle(X+8*K,y0-3*K,a*.84,'#7d8f49',None,0,ry=b*.76)
        r=p.r
        for i in range(64):
            t=r.uniform(0,2*math.pi); k=r.uniform(.55,.86); x,y=X+a*k*math.cos(t),y0+b*k*.92*math.sin(t); s=K*r.uniform(3,5); p.line([(x-s*.5,y-s),(x,y),(x+s*.5,y-s*1.1)],1,'#2f6a3c',rough=0)
        for i in range(26):
            t=r.uniform(.05,math.pi-.05); k=r.uniform(.74,.87); x,y=X+a*k*math.cos(t),y0+b*k*.95*math.sin(t); p.circle(x,y,2.6*K+.6,r.choice(['#eadfc8','#d9b38a','#e0bb62']),INK,.9)
    roots=[[(0,-74,20),(-34,-44,24),(-76,-13,18),(-122,6,11),(-156,13,6),(-176,14,1)],[(0,-60,18),(-22,-36,24),(-46,2,18),(-74,28,10),(-96,38,5),(-112,40,1)],[(0,-60,18),(26,-36,24),(50,2,18),(80,28,10),(102,38,5),(118,40,1)],[(0,-74,20),(36,-44,24),(80,-13,18),(128,6,11),(162,12,6),(182,13,1)],[(2,-50,22),(6,8,20),(2,36,11),(-3,48,5),(-7,54,1)]]
    boughs=[[(0,-84,20),(-22,-124,33),(-66,-168,25),(-138,-205,17),(-206,-222,10),(-256,-228,5),(-288,-226,1)],[(-90,-180,10),(-128,-216,12),(-164,-252,7),(-190,-284,1)],[(-196,-219,7),(-232,-246,5),(-256,-270,1)],[(0,-90,18),(-14,-134,29),(-46,-198,21),(-84,-256,12),(-108,-300,6),(-120,-330,1)],[(-70,-236,9),(-98,-262,7),(-134,-292,1)],[(0,-100,20),(4,-146,26),(6,-216,18),(-6,-280,10),(-12,-322,5),(-16,-350,1)],[(4,-236,9),(22,-270,7),(34,-308,1)],[(2,-90,18),(20,-134,29),(52,-198,21),(90,-256,12),(114,-300,6),(126,-330,1)],[(76,-236,9),(104,-262,7),(140,-292,1)],[(2,-84,20),(26,-124,33),(72,-168,25),(146,-205,17),(214,-222,10),(262,-228,5),(294,-226,1)],[(96,-180,10),(136,-216,12),(172,-252,7),(198,-284,1)],[(204,-219,7),(240,-246,5),(264,-270,1)]]
    stem=[[(2,14,66),(0,-24,53),(-2,-74,45),(0,-124,46),(4,-160,34)]]
    roots_,stem_=[T(q) for q in roots],[T(q) for q in stem]
    allp=[T(q) for q in boughs]+roots_+stem_
    for q in allp: p.poly(strip(q)[0],INK,INK,4.4,rough=0)
    base,dark,light=lit(BARK,.62),lit(BARK,.12),lit(BARK,1)
    for q in allp: p.poly(strip(q)[0],base,None,0,rough=0)
    # (the roots come out of the trunk lower down than they begin)
    late=lambda q: -.42 if q in stem_ else .62 if q in roots_ else .36
    for q in allp: p.poly(strip(q,-.62,.40,late(q))[0],dark,None,0,rough=0)
    for q in allp: p.poly(strip(q,.52,.34,late(q))[0],mix(light,'#ffd9a0',.12),None,0,rough=0)
    # the bark runs with the wood; where one limb goes into another only the last one's lines are drawn, or they are a tangle
    cover=[strip(q,0,1.06)[0] for q in allp]
    def hidden(x,y,after): return any(inside(x,y,o) for o in cover[after+1:])
    for at_,q in enumerate(allp):
        o,c=strip(q); n=len(c); N=along(c)
        for off in (-.42,.02,.4):
            i=0
            while i<n-2:
                l=p.r.randint(4,10); part=strip([],0) if False else c[i:i+l]
                line=[(x+nx*w*off,y+ny*w*off) for (x,y,w),(nx,ny) in zip(part,N[i:i+l])]
                line=[v for v in line if not hidden(*v,at_)]
                if len(line)>2 and part[-1][2]>5*K:
                    p.line(line,1.25,mix(dark,INK,.55),.8,rough=.5)
                i+=l+p.r.randint(1,4)
    sprigs(p,[T(q) for q in boughs],K)
    if door:
        x,y=X+1*K,Y+17*K; w,h=17*K,46*K
        def arch(g): return f'M{x-w-g} {y}L{x-w-g} {y-h+w}A{w+g} {w+g} 0 0 1 {x+w+g} {y-h+w}L{x+w+g} {y}z'
        p.curve(arch(5*K),'#cfc7bb',INK,1.8); 
        for t in range(1,7): u=math.pi*t/7; p.line([(x+w*math.cos(u),y-h+w-w*math.sin(u)),(x+(w+5*K)*math.cos(u),y-h+w-(w+5*K)*math.sin(u))],1,rough=0)
        p.curve(arch(0),'#a5673c',INK,1.6); p.line([(x-w*.34,y),(x-w*.34,y-h+2*K)],1.1,rough=0); p.line([(x+w*.34,y),(x+w*.34,y-h+2*K)],1.1,rough=0); p.circle(x+w*.62,y-h*.42,2.2*K,'#f0c14b',INK,1)
        for i in range(3): p.poly([(x-w-(8+5*i)*K,y+(5*i)*K),(x+w+(8+5*i)*K,y+(5*i)*K),(x+w+(9+5*i)*K,y+(5*i+5)*K),(x-w-(9+5*i)*K,y+(5*i+5)*K)],['#d6cec2','#c9c0b4','#bdb4aa'][i],INK,1.4,rough=.2)
        for wx,wy in ((21,-92),): 
            a,b=X+wx*K,Y+wy*K; p.circle(a,b,9.5*K,'#c98a56',INK,1.6); p.circle(a,b,6.6*K,'#fbd674',INK,1.2); p.line([(a-6.6*K,b),(a+6.6*K,b)],1,rough=0); p.line([(a,b-6.6*K),(a,b+6.6*K)],1,rough=0)

# --- The town ---

TX,TZ=2.6,66.      # the tree's foot
def shaded(x,y,by=0):
    """how much shade lies on this stone, in steps: a pool of light where the heroes stand, dusk toward the houses."""
    d=math.hypot((x-520)/640,(y-545)/118)+by
    return 0 if d<.80 else .16 if d<1.04 else .34 if d<1.34 else .50
def ground(p):
    g=p.grad([(0,'#a99b72'),(.25,'#a98a72'),(1,'#9a7f74')]); y=P((0,0,112))[1]
    p.poly([(-5,y),(1285,y),(1285,725),(-5,725)],g,None,0,rough=0)
    # flagstones in rings round the tree
    r=6.6; i=0
    while r<44:
        w=.95+.012*r; n=int(2*math.pi*r/1.75); off=p.r.random()
        for j in range(n):
            a0,a1=(j+off)/n*2*math.pi,(j+off+.94)/n*2*math.pi; q=[]
            for a,s in ((a0,0),((a0+a1)/2,0),(a1,0),(a1,1),((a0+a1)/2,1),(a0,1)):
                k=r+w*(.05+.9*s); q.append((TX+k*math.cos(a),0,TZ+k*math.sin(a)))
            if min(c[2] for c in q)<25: continue
            far=max(c[2] for c in q); pts=[P(c) for c in q]
            if all(x<-20 or x>1300 or y>740 for x,y in pts): continue
            c=p.r.choice(['#d6b68a','#d2b186','#dbbc91','#cfae84','#d6b68a']); b=(r-7)%9.4<1.0
            if b: c=p.r.choice(['#c29f78','#bc9973','#c7a47d'])
            x,y=sum(a for a,_ in pts)/len(pts),sum(b for _,b in pts)/len(pts); c=mix(c,'#4d4470',shaded(x,y,p.r.uniform(-.07,.07)))
            p.poly(pts,c,mix(c,'#6a4a50',.42 if far<60 else .28),max(.5,min(1.2,F/far/30)),rough=0)
        r+=w; i+=1
def sky(p):
    p.raw(f'<rect x="-5" y="-5" width="1290" height="500" fill="{p.grad([(0,"#4f709a"),(.16,"#6480a6"),(.40,"#aca6b8"),(.60,"#ecc49e"),(.80,"#f8e0b2")])}"/>')
    for x,y,s in ((180,92,1.5),(470,50,1.1),(1000,66,1.7),(1220,128,1.1),(690,112,.9),(330,150,.8)): cloud(p,x,y,s)
    peaks(p,[(-60,300),(58,120),(150,232),(262,150),(352,238),(478,84),(596,224),(690,146),(800,238),(930,92),(1052,226),(1150,140),(1240,236),(1330,130),(1400,300)],'#8286aa','#e3b39c','#5f5f8a'); ridge(p,318,96,66,'#5d6a8a','#b98f8c','#3f4568',9,1.4)
    for row,(y,h,c,l) in enumerate(((322,50,'#566f80','#36475f'),(344,60,'#43626a','#263a4c'),(372,74,'#35504f',INK))):
        r=p.r; x=-30+row*9
        while x<1310: pine(p,x,y+r.uniform(-7,7)+14*math.sin(x/150+row*2),h*r.uniform(.8,1.2),mix(c,'#22384a',r.uniform(0,.30)),l,1.0+.1*row); x+=r.uniform(17,27)
def peaks(p,pts,fill,light,line,w=1.5):
    r=p.r; full=[]
    for a,b in zip(pts[:-1],pts[1:]):
        full.append(a)
        for t in (.3,.62): full.append((a[0]+(b[0]-a[0])*t+r.uniform(-9,9),a[1]+(b[1]-a[1])*t+r.uniform(-9,9)))
    full.append(pts[-1]); p.poly(full+[(1400,520),(-60,520)],fill,line,w,rough=.8); k=p.clip(full+[(1400,520),(-60,520)])
    for i in range(1,len(pts)-1):
        a,b,c=pts[i-1:i+2]
        if not (b[1]<a[1] and b[1]<c[1]): continue
        h=min(a[1],c[1])-b[1]; j=i*3; right=full[j:j+4]
        p.poly(right+[(c[0]-h*.3,c[1]+90),(b[0]-h*.12,b[1]+h*1.35),(b[0]+h*.10,b[1]+h*.95),(b[0]-h*.06,b[1]+h*.62),(b[0]+h*.07,b[1]+h*.32)],light,None,0,clip=k,rough=.8)
        l,q=full[j-1],full[j+1]; p.poly([b,q,(b[0]+(q[0]-b[0])*.6,q[1]-h*.09),(b[0]+h*.05,q[1]+h*.09),(b[0]-h*.04,q[1]-h*.05),(b[0]+(l[0]-b[0])*.6,l[1]+h*.03),l],'#f6dcc6',line,w*.75,rough=.4,clip=k)
def wall(p):
    Z=104
    for x0,x1 in ((-60,60),):
        f=Face((x0,0,Z),(1,0,0),x1-x0,6.4,.62); p.poly(f.box(0,0,f.w,f.h),lit('#b9b2ab',f.k),INK,1.4); 
        k=p.clip(f.box(0,0,f.w,f.h)); r=p.r
        for i in range(420): u,v=r.uniform(0,f.w),r.uniform(.3,5.9); p.poly(f.box(u,v,r.uniform(.8,1.5),.55),lit(r.choice(STONES),f.k),'#5a5266',.7,clip=k,rough=0)
        for i in range(int(f.w/2.4)): p.poly(f.box(i*2.4,f.h,1.45,1.15),lit('#b9b2ab',f.k),INK,1.2,rough=0)
        p.line([f.at(0,f.h),f.at(f.w,f.h)],1.4,rough=0)
def weapon(p,name,x,y,high,turn=0,clip=None):
    """one of the heroes' weapons, its middle at x, y (climb_weapons.py has drawn it)."""
    im=Image.open(ART/f'weapon_{name}@2x.webp').convert('RGBA'); im=im.crop(im.getbbox()); im=im.resize((max(1,round(high*3*im.width/im.height)),round(high*3)),Image.LANCZOS); w=high*im.width/im.height
    if clip: p.raw(f'<g clip-path="url(#{clip})">')
    p.image(im,x-w/2,y-high/2,w,high,turn=turn)
    if clip: p.raw('</g>')
SHOP_AT=15.6,51,9.6,7,5.5,-30
def shop(p,shut=False):
    X,Z,w,d,h,yaw=SHOP_AT
    W=house(p,X,Z,w,d,h,3.3,yaw,wall='#e7cfa6',roof='#47717a',front='eave',door_at=None,base=.8,chimney=(.2,.35,-1,1.9),win=0,odd=.35,cast=False)
    a=math.radians(yaw); ex=(math.cos(a),0,math.sin(a)); o=W(-w/2,0,0); f=Face(o,ex,w,h,.62); s=f.px()
    def Q(x,y,z): return P(W(-w/2+x,y,z))
    q=f.box(.45,.7,w-.9,4.1)
    if shut:
        # shutters, a bar across them, and the lock everybody knows
        p.poly(q,lit('#9a623a',.62),INK,1.8,rough=0); k=p.clip(q)
        for i in range(1,12): p.line([f.at(.45+(w-.9)*i/12,.7),f.at(.45+(w-.9)*i/12,4.8)],1.1 if i!=6 else 2.4,rough=.2,clip=k)
        for v in (1.75,3.95): p.poly(f.box(.45,v,w-.9,.34),lit('#7c4a35',.62),INK,1.2,rough=.2,clip=k)
        p.poly(f.box(.2,2.62,w-.4,.5),lit('#c08450',.8),INK,1.6,rough=.2)
    else:
        # the open front, lit by a lamp from inside: the second weapons hang on its wall
        p.poly(q,'#6a4032',INK,1.8,rough=0); k=p.clip(q); x,y=f.at(w*.5,3.1)
        for r,c in ((4.6,'#7f4f38'),(3.1,'#9a653f'),(1.7,'#b98049')): p.circle(x,y,r*s,c,None,0,clip=k,ry=r*.72*s)
        for i in range(1,12): p.line([f.at(.45+(w-.9)*i/12,.7),f.at(.45+(w-.9)*i/12,4.8)],.9,'#4a2a2a',.55,clip=k)
        for u,name,hh,turn in ((1.83,'crossbow',1.14,0),(3.8,'hook',1.95,0),(5.35,'thunder',2.2,0),(6.75,'rod',2.3,0),(8.1,'lantern',2.2,0)):
            x,y=f.at(u,2.72); weapon(p,name,x,y,hh*s,turn,k)
        p.poly([f.at(.45,4.8),f.at(w-.45,4.8),f.at(w-.45,4.0),f.at(.45,4.0)],'#2a1a30',None,0,op=.38,rough=0,clip=k)
    for u in (.3,w-.3): p.poly(f.box(u-.17,0,.34,h-.4),lit('#8a5636',.8),INK,1.5,rough=.2)
    # the counter
    p.poly([Q(.2,0,-1.1),Q(w-.2,0,-1.1),Q(w-.2,1.15,-1.1),Q(.2,1.15,-1.1)],lit('#a5673c',.62),INK,1.8,rough=.3)
    for i in range(1,11): p.line([Q(.2+(w-.4)*i/11,0,-1.1),Q(.2+(w-.4)*i/11,1.15,-1.1)],1,rough=.2)
    p.poly([Q(.2,.95,-1.1),Q(w-.2,.95,-1.1),Q(w-.2,1.15,-1.1),Q(.2,1.15,-1.1)],'#3a2a55',None,0,op=.34,rough=0)
    p.poly([Q(0,1.15,-1.3),Q(w,1.15,-1.3),Q(w,1.4,-1.3),Q(0,1.4,-1.3)],lit('#c98a56',.8),INK,1.5,rough=0); p.poly([Q(0,1.4,-1.3),Q(w,1.4,-1.3),Q(w,1.4,-.2),Q(0,1.4,-.2)],'#dba36c',INK,1.5,rough=0)
    n=12
    if shut:
        # the awning is rolled up
        for i in range(n):
            u0,u1=-.3+(w+.6)*i/n,-.3+(w+.6)*(i+1)/n; c='#8d3b39' if i%4!=0 else '#d9c6a0'
            p.poly([Q(u0,5.42,-.5),Q(u1,5.42,-.5),Q(u1,4.72,-.5),Q(u0,4.72,-.5)],mix(c,'#5a2a55',.24),INK,1.2,rough=0); p.poly([Q(u0,5.42,-.5),Q(u1,5.42,-.5),Q(u1,5.08,-.5),Q(u0,5.08,-.5)],c,None,0,rough=0)
        p.poly([Q(-.3,5.42,-.5),Q(w+.3,5.42,-.5),Q(w+.3,4.72,-.5),Q(-.3,4.72,-.5)],'none',INK,1.8,rough=0)
        x,y=f.at(w/2,2.75); s*=.95; d_=f'M{x-.46*s} {y}v{-.55*s}a{.46*s} {.46*s} 0 0 1 {.92*s} 0v{.55*s}'; p.curve(d_,'none',INK,.44*s); p.curve(d_,'none','#d4cfe0',.2*s)
        p.curve(f'M{x-.8*s} {y-.12*s}h{1.6*s}v{1.24*s}h{-1.6*s}z','#f0b43c',INK,2.2); p.curve(f'M{x-.8*s} {y+.74*s}h{1.6*s}v{.38*s}h{-1.6*s}z','#c17c22',None); p.circle(x,y+.36*s,.17*s,INK,None); p.poly([(x-.08*s,y+.38*s),(x+.08*s,y+.38*s),(x+.13*s,y+.78*s),(x-.13*s,y+.78*s)],INK,None,0,rough=0)
    else:
        for i in range(n):
            u0,u1=-.4+(w+.8)*i/n,-.4+(w+.8)*(i+1)/n; c='#8d3b39' if i%4!=0 else '#d9c6a0'
            p.poly([Q(u0,5.45,0),Q(u1,5.45,0),Q(u1,4.75,-2.0),Q(u0,4.75,-2.0)],c,INK,1.2,rough=0)
            a_,b_=Q(u0,4.75,-2.0),Q(u1,4.75,-2.0); e=.55*F/Z; p.curve(f'M{a_[0]} {a_[1]}L{b_[0]} {b_[1]}L{b_[0]} {b_[1]+e*.55}Q{(a_[0]+b_[0])/2} {(a_[1]+b_[1])/2+e*1.35} {a_[0]} {a_[1]+e*.55}z',mix(c,'#5a2a55',.22),INK,1.2)
        for u in (0,w): p.line([Q(u,0,-1.8),Q(u,4.7,-1.9)],3.8,INK,rough=0); p.line([Q(u,0,-1.8),Q(u,4.7,-1.9)],2,'#a5673c',rough=0)
    # its sign, over the front: two swords crossed
    x,y=Q(w*.5,7.0,-.3); g=1.2*s
    for dx in (-.62,.62): p.poly([(x+dx*g-2.4,y),(x+dx*g+2.4,y),(x+dx*g+2.4,y+g*1.25),(x+dx*g-2.4,y+g*1.25)],lit('#8a5636',.7),INK,1.3,rough=0)
    def plate(r,c,l,lw_): p.poly([(x+r*a_,y+r*b_) for a_,b_ in ((-1.22,-.80),(1.22,-.80),(1.36,-.62),(1.36,.62),(1.22,.80),(-1.22,.80),(-1.36,.62),(-1.36,-.62))],c,l,lw_,rough=0)
    plate(g,'#c99355',INK,2.2); plate(g*.84,'#5a3826',INK,1.4)
    for m in (-1,1):
        T=lambda u,v: (x+m*(u*.80+v*.60)*g, y+(-u*.60+v*.80)*g)
        p.poly([T(-.34,-.085),T(.70,-.085),T(.92,0),T(.70,.085),T(-.34,.085)],'#e9eef6',INK,1.4,rough=0); p.poly([T(-.34,0),T(.90,0),T(.70,.085),T(-.34,.085)],'#aeb9cc',None,0,rough=0)
        p.poly([T(-.46,-.24),T(-.34,-.24),T(-.34,.24),T(-.46,.24)],'#f0b43c',INK,1.3,rough=0); p.poly([T(-.80,-.07),T(-.46,-.07),T(-.46,.07),T(-.80,.07)],'#8a5636',INK,1.2,rough=0)
    return Q
def under(p,x,z,w,h=.3):
    a,b=P((x,0,z)); p.poly([(a+w*.45,b+w*.02),(a+w*.40,b+w*.14),(a-w*.95,b+w*(.14+h*.5)),(a-w*1.02,b+w*.02),(a-w*.45,b-w*.10)],SHADED,None,0,op=.46,rough=0)
def stall(shut=False,seed=4):
    """the shop, and before it a barrel full of weapons"""
    p=Pen(seed); shop(p,shut); x,z,h=17.3,47.4,34; under(p,x,z,h*.9); a,b=P((x,0,z)); barrel(p,a,b,h); w=h*.38*.82
    p.circle(a,b-h,w*.84,'#33203a',INK,1.2,ry=h*.085); k=p.clip([(a-60,b-h-90),(a+60,b-h-90),(a+60,b-h+1),(a+w*.7,b-h+2.4),(a,b-h+3.2),(a-w*.7,b-h+2.4),(a-60,b-h+1)])
    for dx,name,hh,turn in ((-4.5,'axe',44,-14),(6,'sword',50,-26),(1,'hammer',44,6)): weapon(p,name,a+dx,b-h-hh*.18,hh,turn,k)
    return p
def front(p):
    """what stands nearest, in the shade of a house one does not see: it gives the square its depth, and the lower left corner an end"""
    p.raw('<filter id="dusk" x="-20%" y="-20%" width="140%" height="140%" color-interpolation-filters="sRGB"><feColorMatrix type="matrix" values=".34 0 0 0 .035  0 .31 0 0 .028  0 0 .50 0 .075  0 0 0 1 0"/></filter>')
    p.poly([(-10,648),(70,644),(190,676),(286,730),(-10,730)],SHADED,None,0,op=.50,rough=.6)
    p.raw('<g filter="url(#dusk)">')
    barrel(p,112,706,72); crate(p,34,728,96,'#c08450'); barrel(p,168,762,90)
    p.raw('</g>')
def town(seed=11):
    p=Pen(seed); sky(p); wall(p)
    tower(p,-20,99,6,10.4,24,6.2,'#4a627f','#a53a34',1.6); tower(p,30,101,5,8.6,-24,5.2,'#74455a','#b8863c')
    items=[]
    def H(*a,**k): items.append((a[1],lambda: house(p,*a,**k)))
    roofs=['#b8633f','#ad593e','#9c4d3c','#4c6480','#75485b','#47717a']; walls=['#e6d6b6','#dfc59c','#e8dcc6','#dcc0a2','#d6c9b6']
    ground(p)
    for x,z,w,d,h,rh,yaw,ro,wa,fr in ((-34,92,9,8,7,5.4,16,0,0,'eave'),(-24.5,88,7.5,8,7.6,5.6,14,4,2,'gable'),(-14.5,90,8,8,6.6,5,6,1,1,'eave'),(-5,93,7,8,6.6,5.2,3,3,3,'gable'),(9,94,7.4,8,6.6,5.2,-3,2,0,'gable'),(18.5,90,8.6,8,6.8,5.2,-8,0,4,'eave'),(28.5,88,7.6,8,7.4,5.8,-14,5,1,'gable'),(38,92,9,8,7,5.4,-18,1,3,'eave')):
        H(x,z,w,d,h,rh,yaw,wall=walls[wa],roof=roofs[ro],front=fr,door_at=.5,chimney=(.3,.3,1 if fr!='gable' else 1,1.8))
    H(-22.6,68,8,9,7,5.4,34,wall=walls[1],roof=roofs[0],door_at=.5,boxes=True,full=.86,shut='#4d8a7b',chimney=(.6,.35,-1,2))
    H(-20.2,53.5,8.4,9,6.6,5.6,42,wall=walls[2],roof=roofs[3],door_at=.42,boxes=True,full=.86,shut='#b5543c',chimney=(.55,.3,-1,2.2))
    H(-24.5,39.5,9,9,6.8,5.8,46,wall=walls[0],roof=roofs[2],door_at=.5,boxes=True,full=.86,shut='#3f6f9f',chimney=(.5,.3,-1,2.2))
    H(24.5,66,8.4,9,7,5.4,-32,wall=walls[3],roof=roofs[1],door_at=.5,boxes=True,full=.86,shut='#4d8a7b',chimney=(.6,.35,1,2))
    H(27.5,41,9,9,6.8,5.8,-46,wall=walls[2],roof=roofs[4],door_at=.5,boxes=True,full=.86,shut='#4d8a7b',chimney=(.5,.3,1,2.2))
    def at(x,z): return P((x,0,z))
    def I(z,fn): items.append((z,fn))
    # the shop is a picture of its own (it opens and shuts); its shadow lies here, or the edge of that picture would cut it off
    I(SHOP_AT[1],lambda: house(p,*SHOP_AT[:5],3.3,SHOP_AT[5],cast='only'))
    for x,z,w,fl in ((-9.6,84,40,None),(-14.6,60,46,('#f4e3ef','#f06a6a')),(-16.5,46.5,56,('#f7b84b','#f4e3ef')),(20.8,60,50,('#f4e3ef','#f7b84b')),(23.0,45.5,60,('#f06a6a','#f4e3ef'))): I(z-.1,lambda x=x,z=z,w=w,fl=fl: (under(p,x,z,w*.8,.1),bush(p,*at(x,z),w,p.r.choice(['#5d7f43','#6b8a47','#4f7446']),fl)))
    for x,z,h in ((-11.6,57,29),(-12.9,55.6,26),(20.6,42.8,34)): I(z,lambda x=x,z=z,h=h: (under(p,x,z,h*.8),barrel(p,*at(x,z),h)))
    for x,z,s in ((-10.0,56,24),(-17.3,44.4,28)): I(z,lambda x=x,z=z,s=s: (under(p,x,z,s*1.0),crate(p,*at(x,z),s)))
    for x,z in ((-11.5,71),(15.8,71),(-14.3,50.6)): I(z,lambda x=x,z=z: (under(p,x,z,34),lamp(p,*at(x,z),5.0*F/z)))
    y=P((0,0,79))[1]
    p.raw('<linearGradient id="air" x1="0" y1="0" x2="0" y2="1">'+''.join(f'<stop offset="{o}" stop-color="{c}" stop-opacity="{k}"/>' for o,c,k in ((0,'#e2ab86',0),(.40,'#e2ab86',.20),(.80,'#e2ab86',.24),(1,'#d8a888',0)))+'</linearGradient>')
    items.append((79,lambda: p.raw(f'<rect x="-5" y="40" width="1290" height="{y-40:.1f}" fill="url(#air)"/>')))
    for z,fn in sorted(items,key=lambda q:-q[0]): fn()
    def bunting(a,b,sag,n):
        A=lambda t:(a[0]+(b[0]-a[0])*t,a[1]+(b[1]-a[1])*t+sag*4*t*(1-t)); p.line([A(i/24) for i in range(25)],1.5,rough=0)
        for i in range(n):
            t=(i+.5)/n; x,y=A(t); x2,y2=A(t+.32/n); x1,y1=A(t-.32/n); p.poly([(x1,y1),(x2,y2),((x1+x2)/2,(y1+y2)/2+13)],['#d8483a','#f0b43c','#3f7f8c','#f6ead2'][i%4],INK,1.1,rough=0)
    front(p)
    return p


# --- Into the game ---

def cut(im, box):
    x, y, w, h = box
    return im.crop((2 * x, 2 * y, 2 * (x + w), 2 * (y + h)))


def chain(h):
    """what the sign hangs on, from a ring in the bough"""
    p = Pen(1)
    p.poly([(4.5, 12), (13.5, 12), (13.5, h), (4.5, h)], INK, None, 0, rough=0)
    for y in range(16, h, 9):
        p.poly([(7, y), (11, y), (11, min(h, y + 6)), (7, min(h, y + 6))], "#a7a1b8", None, 0, rough=0)
    p.circle(9, 9, 5.2, "none", INK, 7)
    p.circle(9, 9, 5.2, "none", "#a7a1b8", 2.8)
    return p


def wood():
    p, (x, y) = Pen(5), P((TX, 0, TZ))
    trunk(p, x, y, .8, door=False)
    return p


def main():
    look = Path(sys.argv[2]) if sys.argv[1:2] == ["look"] else None
    # Each is a browser of its own, and they do not wait for each other.
    jobs = (("bg_road_town", town, None), ("ui_town_shop", stall, SHOP), ("ui_town_shop_shut", lambda: stall(True), SHOP), ("ui_tree_bare", wood, TREE), ("ui_town_chain_1", lambda: chain(90), (0, 0, 18, 90)), ("ui_town_chain_2", lambda: chain(54), (0, 0, 18, 54)))

    def make(job):
        key, draws, box = job
        out = (look or ART) / f"_{key}.png"
        if not shoot(draws().svg(), out, clear=box is not None):
            raise SystemExit(f"{key}: no picture")
        im = Image.open(out)
        im = cut(im.convert("RGBA"), box) if box else im.convert("RGB")
        if look:
            im.save(look / f"{key}.png")
        else:
            im.save(ART / f"{key}@2x.webp", lossless=True, quality=60, method=4, exact=False)
        out.unlink()
        return key, im.size

    with ThreadPoolExecutor(5) as pool:
        for made in pool.map(make, jobs):
            print(*made)
    print("the tree's foot:", *(round(v, 1) for v in P((TX, 0, TZ))))


if __name__ == "__main__":
    main()
