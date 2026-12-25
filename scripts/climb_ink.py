#!/usr/bin/env python3
"""The ink pass (2026-12-25, his "it looks like it's a 5 year old kindergarden project"): a flat cut-out picture gets dark lines on its steps of
colour, a line along its own edge, a hard shadow side at its lower left and a thin light at its upper right. The scripts that make a picture
(climb_heroes.py, climb_weapons.py, climb_foes.py, climb_wood.py ...) call it last, so making it again gives the same picture.

  from climb_ink import inked, rim, INK
  inked(im, wide=4, edge=6)     the lines, inside the picture's own edge
  rim(im, 12)                   a dark line all round it, outside its edge: for what stands alone in a menu
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parent))
from climb_flat import filled, lab  # noqa: E402
from climb_papercut import near  # noqa: E402


def blur(a, r, n=3):
    r=int(r)
    if r<1: return a
    for _ in range(n):
        for ax in (0,1):
            k=2*r+1
            c=np.cumsum(np.pad(a,[(r+1,r) if i==ax else (0,0) for i in range(2)],mode='edge'),ax,dtype=np.float32)
            a=(np.take(c,range(k,c.shape[ax]),ax)-np.take(c,range(0,c.shape[ax]-k),ax))/k
    return a

def shift(a,dx,dy):
    """moved by dx right, dy down"""
    out=np.zeros_like(a)
    H,W=a.shape[:2]
    ys,yd=(0,dy) if dy>=0 else (-dy,0)
    xs,xd=(0,dx) if dx>=0 else (-dx,0)
    out[yd:H-ys, xd:W-xs]=a[ys:H-yd, xs:W-xd]
    return out

def smooth(x,a,b):
    t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)

def steps(rgb,a,lo=9,hi=26):
    """How strong the step of colour is between a spot and its neighbours, 0..1."""
    v=lab(filled(rgb,a))*np.array([1.15,.8,.8])
    H,W=a.shape; e=np.zeros((H,W),np.float32)
    # across 3 px, as the steps are softened over 2
    for dy,dx in ((0,2),(2,0),(2,2),(2,-2)):
        s=np.zeros((H,W),np.float32)
        A=v[max(0,-dy):H-max(0,dy), max(0,-dx):W-max(0,dx)]
        B=v[max(0,dy):, max(0,dx):] if dx>=0 else v[dy:, :W+dx]
        if dx<0: A=v[:H-dy, -dx:]
        d=np.sqrt(((A-B)**2).sum(-1))
        if dx>=0: s[dy//2:dy//2+d.shape[0], dx//2:dx//2+d.shape[1]]=d
        else: s[dy//2:dy//2+d.shape[0], -dx//2:-dx//2+d.shape[1]]=d
        e=np.maximum(e,s)
    e*= (blur(a,2,1)>.97)
    return smooth(e,lo,hi)

INK=np.array([0x1a,0x13,0x22],np.float32)/255

def inked(im, wide=3.2, edge=5.0, lo=9, hi=26, shade=.30, side=16, light=.16, lit=7, ink=INK):
    """wide: px of a line inside; edge: of the line round it (inside its own edge); side: px of the shadow side; all px of this picture."""
    q=np.asarray(im.convert('RGBA'),np.float32)/255
    rgb,a=q[...,:3].copy(),q[...,3]
    on=(a>.5).astype(np.float32)
    # shadow side lower left, light upper right
    if shade:
        d=int(side); out=1-shift(on, d, -d)     # what leaves the piece when one goes to the lower left
        sh=smooth(blur(out,3),.35,.65)*on
        rgb*=1-(1-np.array([1-shade*1.0,1-shade*1.08,1-shade*.72],np.float32))*sh[...,None]
        l=int(lit); up=1-shift(on,-l,l)
        hl=smooth(blur(up,2),.40,.60)*on*(1-sh)
        rgb+= (1-rgb)*light*hl[...,None]
    e=steps(q[...,:3],a,lo,hi)
    r=max(1,round(wide/2.2))
    line=smooth(blur(e,r,2),.34,.62) if wide>0 else 0*e
    # the line round it, laid on its own edge from inside
    k=int(round(edge))
    er=blur(on,max(1,k//2),2)
    rim=1-smooth(er,.72,.93)
    rim*=on
    L=np.clip(np.maximum(line*.92,rim),0,1)[...,None]
    dark=np.clip(rgb*.16+ink*.86,0,1)
    rgb=rgb*(1-L)+dark*L
    return Image.fromarray((np.dstack([np.clip(rgb,0,1),a])*255+.5).astype(np.uint8),'RGBA')


def rim(im, wide, col=(26, 19, 34)):
    """The picture cut to what is on it, with a line `wide` px outside its edge."""
    b=im.getbbox(); p=int(wide+8)
    on=Image.new('RGBA',(b[2]-b[0]+2*p,b[3]-b[1]+2*p)); on.paste(im.crop(b),(p,p))
    a=np.asarray(on.getchannel('A')); d=near(a>128,int(wide+6))
    r=np.zeros(a.shape+(4,),np.uint8); r[...,:3]=col; r[...,3]=(np.clip(wide-d+.5,0,1)*255).astype(np.uint8)
    r=Image.fromarray(r,'RGBA'); r.alpha_composite(on); return r
