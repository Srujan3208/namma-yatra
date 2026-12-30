from PIL import Image, ImageFilter
import numpy as np
a=np.asarray(Image.open('Blender/hero.png').convert('RGB')).astype(float)/255; h,w=a.shape[:2]; yy,xx=np.mgrid[0:h,0:w]
glow=np.asarray(Image.fromarray((np.clip(a-.65,0,1)*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(14))).astype(float)/255
a=a+glow*1.1+np.exp(-np.hypot(xx-w*.72,yy+h*.05)/(w*.2))[...,None]*np.array((.28,.2,.09))
a=np.clip((a-.45)*1.12+.42,0,1); l=(a@[.2126,.7152,.0722])[...,None]
a*=np.array((.9,1,1.06))*(1-l)+np.array((1.08,1,.9))*l; a*=(1-.7*((xx/w-.5)**2+(yy/h-.5)**2))[...,None]
Image.fromarray((np.clip(a,0,1)*255).astype(np.uint8)).resize((1280,720),Image.LANCZOS).save('/mnt/user-data/outputs/namma-yatra-v8-render.png')
