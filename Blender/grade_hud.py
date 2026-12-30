"""Colour grade, sun rays and the control sprites over Blender/hero.png."""
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import numpy as np
src=open('/home/claude/c2.py').read() if False else None
W,H=1672,941
a=np.asarray(Image.open('Blender/hero.png').convert('RGB').resize((W,H),Image.LANCZOS)).astype(float)/255
yy,xx=np.mgrid[0:H,0:W]
glow=np.asarray(Image.fromarray((np.clip(a-.7,0,1)*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(16))).astype(float)/255
sx,sy=W*.74,-40; ang=np.arctan2(yy-sy,xx-sx); dist=np.hypot(xx-sx,yy-sy)
rays=(np.clip(np.sin(ang*31)*.6+np.sin(ang*67+1)*.4,0,1)**2)*np.exp(-dist/520)
a=a+glow*.3+rays[...,None]*np.array((.18,.16,.12))+np.exp(-dist/230)[...,None]*np.array((.2,.17,.12))
a=np.clip((a-.42)*1.18+.37,0,1); l=(a@[.2126,.7152,.0722])[...,None]; a=l+(a-l)*1.15
a*=np.array((.9,1,1.04))*(1-l)+np.array((1.09,1,.88))*l; a*=(1-.75*((xx/W-.5)**2+(yy/H-.5)**2))[...,None]
im=Image.fromarray((np.clip(a,0,1)*255).astype(np.uint8)).convert('RGBA'); d=ImageDraw.Draw(im,'RGBA')
def put(n,x,y,w,h):
    s=Image.open('Assets/Resources/Hud/'+n+'.png').convert('RGBA').resize((round(w),round(h)),Image.LANCZOS); im.alpha_composite(s,(round(x-w/2),round(y-h/2)))
def text(s,x,y,z,c='white'): d.text((x,y),s,font=ImageFont.truetype('DejaVuSans-BoldOblique.ttf',z),anchor='mm',fill=c)
for q in [('title',213,55,378,74),('route',839.5,51,467,86),('weather',1359,40.5,120,43),('time',1499.5,40.5,139,43),('horn',56,357,88,88),('light',56,459,88,88),
          ('camera',1627,328,86,86),('map',1627,428,86,86),('pause',1628.5,51,73,72),('brake',1448,840,118,94),('gas',1584,811.5,104,173),('gear',1628,576.5,82,165),('cluster',858.5,865.5,463,151),('wheel',233,764,308,308)]:
    put('ref_'+q[0],*q[1:])
d.rounded_rectangle((632,53,1046,61),4,fill=(90,90,90)); d.rounded_rectangle((632,53,776,61),4,fill=(255,190,25))
text('12.4 km / 36.3 km',839,80,17); text('10:26 AM',1513,41,17); text('32',850,850,40)
for s,y,c in (('D',531,(130,240,60)),('N',576,'white'),('R',621,'white')): text(s,1635,y,27,c)
d.rounded_rectangle((55,120,245,270),12,fill=(10,16,18,200)); d.line([(150,262),(148,225),(162,195),(185,170),(215,135)],fill=(235,235,235),width=7,joint='curve'); d.polygon([(150,205),(139,232),(150,225),(161,232)],fill=(255,190,25))
d.rounded_rectangle((1281,121,1611,271),14,fill=(10,16,18,190))
for k,s_ in enumerate(('Trip Objective','✓ Pick passenger – Someshwara','○ Reach Agumbe','○ Drop at Sringeri Temple','₹216   ★ Lv.7   Fuel 75%')):
    d.text((1296,140+k*27),s_,font=ImageFont.truetype('DejaVuSans-Bold.ttf',17),fill=(255,192,25) if k==4 else 'white',anchor='lm')
im=im.convert('RGB'); im.save('/mnt/user-data/outputs/namma-yatra-v12-preview.png')
