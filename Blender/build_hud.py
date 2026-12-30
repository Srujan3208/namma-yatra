"""Draws every control sprite (4x supersampled) into Assets/Resources/Hud. Run from the project folder."""
from PIL import Image, ImageDraw
import math
OUT='Assets/Resources/Hud/'; K=4
def new(w,h): im=Image.new('RGBA',(w*K,h*K)); return im,ImageDraw.Draw(im)
def S(*v): return [x*K for x in v]
def save(n,im): im.resize((im.width//K,im.height//K),Image.LANCZOS).save(OUT+n+'.png')
W=(255,255,255,255); Y=(255,190,25,255)
def round_btn(n,icon):
    im,d=new(92,92); d.ellipse(S(2,2,90,90),fill=(14,18,20,205),outline=(150,160,165,255),width=3*K); icon(d); save(n,im)
round_btn('horn',lambda d:(d.polygon(S(30,40,62,30,62,62,30,52),fill=W),d.rectangle(S(22,39,31,53),fill=W),d.ellipse(S(58,28,68,64),fill=W),d.rectangle(S(34,52,41,68),fill=W)))
def lamp(d):
    d.pieslice(S(34,26,74,66),-90,90,fill=W)
    for y in (30,39,48,57): d.line(S(18,y,40,y),fill=W,width=4*K)
round_btn('light',lamp)
round_btn('camera',lambda d:(d.rounded_rectangle(S(22,32,70,66),6*K,fill=W),d.rectangle(S(36,25,56,34),fill=W),d.ellipse(S(35,37,57,59),fill=(14,18,20,255)),d.ellipse(S(40,42,52,54),fill=W)))
round_btn('map',lambda d:(d.line(S(22,66,36,56,56,66,70,56),fill=W,width=4*K,joint='curve'),d.ellipse(S(36,22,58,44),outline=W,width=5*K),d.line(S(47,44,47,56),fill=W,width=4*K)))
round_btn('pause',lambda d:(d.rectangle(S(33,28,42,64),fill=W),d.rectangle(S(50,28,59,64),fill=W)))
# steering wheel with stitched rim, three spokes and hub
im,d=new(320,320)
d.ellipse(S(4,4,316,316),fill=(16,16,18,255)); d.ellipse(S(14,14,306,306),outline=(70,70,76,255),width=4*K); d.ellipse(S(38,38,282,282),fill=(0,0,0,0))
for a in (178,2,90):
    x,y=160+132*math.cos(math.radians(a)),160+132*math.sin(math.radians(a))
    d.line(S(160,165,x,y),fill=(22,22,25,255),width=34*K); d.line(S(160,158,x,y-7),fill=(62,62,68,255),width=3*K)
for a in range(0,360,4):
    c,s=math.cos(math.radians(a)),math.sin(math.radians(a))
    d.line(S(160+145*c,160+145*s,160+149*c,160+149*s),fill=(120,120,124,255),width=K)
d.ellipse(S(92,96,228,232),fill=(30,30,33,255),outline=(80,80,86,255),width=4*K); d.ellipse(S(140,145,180,185),fill=(20,20,22,255),outline=(95,95,100,255),width=3*K)
save('wheel',im)
def pedal(n,w,h):
    im,d=new(w,h); d.rounded_rectangle(S(2,2,w-2,h-2),22*K,fill=(205,208,212,255),outline=(100,104,108,255),width=5*K)
    d.rounded_rectangle(S(9,8,w-9,h-12),17*K,outline=(245,247,250,255),width=3*K)
    for y in range(24,h-20,24): d.rounded_rectangle(S(20,y,w-20,y+10),5*K,fill=(45,48,52,255))
    save(n,im)
pedal('brake',122,132); pedal('gas',116,214)
im,d=new(230,200); d.ellipse(S(8,8,222,222),fill=(12,16,18,225),outline=(120,128,132,255),width=4*K)
for i in range(21):
    a=math.radians(150+i*12); c,s=math.cos(a),math.sin(a); r=82 if i%5==0 else 90
    d.line(S(115+r*c,115+s*r,115+98*c,115+98*s),fill=(230,60,40,255) if i>16 else W,width=(4 if i%5==0 else 2)*K)
save('dial',im)
im,d=new(8,86); d.polygon(S(4,0,7,80,1,80),fill=(255,80,40,255)); save('needle',im)
im,d=new(80,190); d.rounded_rectangle(S(2,2,78,188),36*K,fill=(14,18,20,215),outline=(140,148,152,255),width=3*K); save('gearbox',im)
im,d=new(64,64); d.ellipse(S(2,2,62,62),fill=(70,200,60,110),outline=(130,255,90,255),width=3*K); save('knob',im)
im,d=new(64,64); d.rounded_rectangle(S(0,0,64,64),24*K,fill=(14,18,20,205)); save('pill',im)
