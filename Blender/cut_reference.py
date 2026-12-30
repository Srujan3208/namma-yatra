"""Cuts the controls and signboard out of the 1672x941 reference picture. Usage: python3 cut_reference.py ref.png"""
from PIL import Image, ImageDraw
import sys
ref=Image.open(sys.argv[1]).convert('RGB'); assert ref.size==(1672,941); OUT='Assets/Resources/Hud/'
DARK=(14,17,19)
clean=ref.copy(); d=ImageDraw.Draw(clean)
d.rectangle((622,48,1056,66),fill=DARK)                          # progress bar (redrawn live)
d.rectangle((700,70,990,90),fill=DARK)                           # distance text
d.rectangle((1470,31,1560,52),fill=DARK)                         # clock text
d.ellipse((810,826,890,867),fill=DARK)                           # speed number only, km/h stays
for y in (531,576,621): d.rectangle((1620,y-17,1652,y+17),fill=DARK)  # D N R
def cut(name,box,shape):
    x0,y0,x1,y1=box; w,h=x1-x0,y1-y0; k=4
    m=Image.new('L',(w*k,h*k)); md=ImageDraw.Draw(m)
    shape(md,lambda *v:[(a-(x0 if i%2==0 else y0))*k for i,a in enumerate(v)],k)
    part=clean.crop(box).convert('RGBA'); part.putalpha(m.resize((w,h),Image.LANCZOS)); part.save(OUT+'ref_'+name+'.png')
def rounded(box,r): cut_box=box; return lambda m,P,k: m.rounded_rectangle(P(*cut_box),r*k,fill=255)
def circle(name,cx,cy,r): cut(name,(cx-r,cy-r,cx+r,cy+r),lambda m,P,k:m.ellipse(P(cx-r,cy-r,cx+r,cy+r),fill=255))
for n,b,r in [('title',(24,18,402,92),36),('route',(606,8,1073,94),24),('weather',(1299,19,1419,62),21),('time',(1430,19,1569,62),21),
              ('pause',(1592,15,1665,87),18),('gear',(1587,494,1669,659),38),('brake',(1389,793,1507,887),22),('gas',(1532,725,1636,898),26)]:
    cut(n,b,rounded(b,r))
circle('horn',56,357,44); circle('light',56,459,44); circle('camera',1627,328,43); circle('map',1627,428,43)
def wheel(m,P,k):                                                 # rim, three spokes and hub only
    m.ellipse(P(79,610,386,917),fill=255); m.ellipse(P(106,637,359,890),fill=0)
    m.polygon(P(108,742,185,728,280,728,357,742,357,772,285,778,252,810,248,890,218,890,214,810,180,778,108,772),fill=255)
    m.ellipse(P(165,696,300,831),fill=255)
cut('wheel',(79,610,387,918),wheel)
def cluster(m,P,k):
    m.rounded_rectangle(P(627,845,1090,907),30*k,fill=255); m.ellipse(P(771,790,927,946),fill=255)
cut('cluster',(627,790,1090,941),cluster)
ref.crop((251,259,461,432)).save(OUT+'ref_sign.png')
