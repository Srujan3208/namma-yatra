"""Stages 11 (motion blur) and 12 (colour grade), then the labelled contact sheet."""
from PIL import Image, ImageDraw, ImageFont
import numpy as np
B='Blender/'
a=np.asarray(Image.open(B+'stage_10.png').convert('RGB')).astype(float)/255
h,w=a.shape[:2]; yy,xx=np.mgrid[0:h,0:w]; cx,cy=w*.5,h*.4
edge=np.clip(np.hypot((xx-cx)/w,(yy-cy)/h)*1.8-.15,0,1); acc=0
for k in range(10):
    s=1-k*.006*edge
    acc=acc+a[np.clip(cy+(yy-cy)*s,0,h-1).astype(int),np.clip(cx+(xx-cx)*s,0,w-1).astype(int)]
b=acc/10; keep=np.clip(1.6-np.hypot((xx-w*.23)/(w*.14),(yy-h*.72)/(h*.32)),0,1)[...,None]; b=b*(1-keep)+a*keep; Image.fromarray((b*255).astype(np.uint8)).save(B+'stage_11.png')
c=np.clip((b-.42)*1.22+.36,0,1); l=(c@[.2126,.7152,.0722])[...,None]; c=l+(c-l)*1.1
c*=np.array((.9,1,1.06))*(1-l)+np.array((1.09,1,.9))*l; c*=(1-.6*(((xx/w-.5)**2)+((yy/h-.5)**2)))[...,None]
Image.fromarray((np.clip(c,0,1)*255).astype(np.uint8)).save(B+'stage_12.png')
names=['Before','1 Procedural noise','2 Normal maps','3 Roughness maps','4 Ambient occlusion','5 HDRI sky','6 Soft shadows',
 '7 Planar reflection','8 Subsurface scattering','9 Particles (rain)','10 Volumetric light','11 Motion blur','12 Colour grading']
font=ImageFont.truetype('DejaVuSans-Bold.ttf',24)
sheet=Image.new('RGB',(1280,360*7),(12,12,14))
for i,n in enumerate(names):
    im=Image.open(f'{B}stage_{i:02}.png').convert('RGB'); d=ImageDraw.Draw(im); d.rectangle((0,0,640,36),fill=(0,0,0)); d.text((10,5),n,font=font,fill=(255,205,40))
    sheet.paste(im,((i%2)*640,(i//2)*360))
sheet.save('/mnt/user-data/outputs/effects-step-by-step.png')
Image.open(B+'stage_12.png').resize((1280,720)).save('/mnt/user-data/outputs/all-effects-final.png')
