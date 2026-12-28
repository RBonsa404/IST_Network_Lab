"""Textures du coffret : palette, grain de peinture texturée, logo, sérigraphie du verre et repères U. Tout est dessiné ici d'après la photo officielle."""
import numpy as np, os
from PIL import Image, ImageDraw, ImageFont
T='E:/IST_Network_Lab/Textures/04-Coffret-Legrand-Linkeo-646202/'; os.makedirs(T, exist_ok=True); F='C:/Windows/Fonts/'
PAL=[((56,62,66),0,.42),((18,18,19),0,.6),((205,207,210),1,.86),((30,30,32),1,.6),((176,180,182),1,.55),((198,232,220),0,.95)]
b=np.zeros((16,256,3),np.uint8); m=np.zeros((16,256,4),np.uint8)
for i,(c,me,li) in enumerate(PAL): b[:,i*16:i*16+16]=c; m[:,i*16:i*16+16]=(me*255,255,255,round(li*255))
Image.fromarray(b).save(T+'coffret_couleur.png'); Image.fromarray(m,'RGBA').save(T+'coffret_masque.png')
N=512; rng=np.random.default_rng(646202); r=np.hypot(np.fft.fftfreq(N)[:,None],np.fft.fftfreq(N)[None]); z=np.real(np.fft.ifft2(np.fft.fft2(rng.standard_normal((N,N)))*np.exp(-((r-.03)/.025)**2))); z/=z.std(); gx=(np.roll(z,-1,1)-np.roll(z,1,1))/2; gy=(np.roll(z,-1,0)-np.roll(z,1,0))/2
c=lambda v:np.clip(128+v*127,0,255).astype(np.uint8); Image.fromarray(np.dstack([c(z*.03),c(-gy*1.6),c(z*.08),c(gx*1.6)]),'RGBA').save(T+'grain_detail.png')
# logo 72 x 28 mm, gris clair
im=Image.new('RGBA',(1440,560),(205,207,208,0)); d=ImageDraw.Draw(im); f=ImageFont.truetype(F+'GOTHICB.TTF' if os.path.exists(F+'GOTHICB.TTF') else F+'arialbd.ttf',420); x0,y0,x1,y1=d.textbbox((0,0),'legrand',font=f); q=Image.new('L',(x1-x0+16,y1-y0+16),0); ImageDraw.Draw(q).text((8-x0,8-y0),'legrand',font=f,fill=255,stroke_width=5,stroke_fill=255); q=q.resize((1420,480),Image.LANCZOS); im.paste((205,207,208,255),(10,40),q); im.save(T+'logo.png')
# sérigraphie du verre : 544,6 x 545,6 mm, barrettes grises de 1,9 mm ; colonnes relevées sur la photo redressée (x depuis le flanc gauche)
E=7; W,H=round(544.6*E),round(545.6*E); im=Image.new('RGBA',(W,H),(96,97,95,0)); d=ImageDraw.Draw(im); ru=np.random.default_rng(7)
for x in (53,56,58.7,77.4,80,88.4,90.9,95.6,101,106.7,109.6,115, 475.9,483.7,490,496,502,511.4,513.7,532.6,535.1,537.9):
    y=-ru.uniform(0,20)
    while y<546: l=ru.choice([9,14,21,30,42]); X=(x-29)*E; d.rounded_rectangle((X-.95*E,y*E,X+.95*E,(y+l)*E),radius=.95*E,fill=(96,97,95,255)); y+=l+1.6
t=Image.new('L',(620,150),0); dt=ImageDraw.Draw(t); g=ImageFont.truetype(F+'arial.ttf',34); dt.text((0,0),'TEMPERED GLASS',font=g,fill=255); dt.text((0,48),'EN 12150',font=g,fill=255); t=t.rotate(90,expand=True); im.paste((205,207,205,255),(round((455-29)*E),H-660),t); im.save(T+'serigraphie.png')
# repères U : 19 x 533,4 mm, deux colonnes, depuis le haut et depuis le bas
E=12; W,H=19*E,round(533.4*E); im=Image.new('RGBA',(W,H),(24,24,26,0)); g=ImageFont.truetype(F+'arialbd.ttf',66)
for u in range(12):
    for k,n in enumerate((u+1,12-u)):
        t=Image.new('L',(230,72),0); ImageDraw.Draw(t).text((0,-4),f'{n:02d} U',font=g,fill=255); t=t.rotate(90,expand=True); y=round((u+.5)*44.45*E); im.paste((24,24,26,255),(20+k*110,y-115),t); ImageDraw.Draw(im).rectangle((28+k*110,round(u*44.45*E)-14 if u else 0,80+k*110,round(u*44.45*E)+14),fill=(24,24,26,255))
im.save(T+'reperes.png')
