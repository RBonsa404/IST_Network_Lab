# Habillage de l'installateur : bandeau de gauche et vignette, à plusieurs tailles pour les écrans agrandis.
from PIL import Image, ImageDraw, ImageFilter
I='E:/IST_Network_Lab/Unity/Assets/Identite/'; J='E:/IST_Network_Lab/Identite/'
def lo(f): return Image.open(f).convert('RGBA')
def fond(w,h):
    im=Image.new('RGB',(w,h)); p=im.load()
    for y in range(h):
        t=y/h; c=tuple(int(a+(b-a)*t) for a,b in zip((18,52,128),(6,12,34)))
        for x in range(w): p[x,y]=c
    return im.convert('RGBA')
def mettre(b,im,cx,cy,w,h):
    k=min(w/im.width,h/im.height); im=im.resize((round(im.width*k),round(im.height*k)),Image.LANCZOS); b.alpha_composite(im,(round(cx-im.width/2),round(cy-im.height/2)))
def carte(b,x0,y0,x1,y1,r): d=Image.new('RGBA',b.size,(0,0,0,0)); ImageDraw.Draw(d).rounded_rectangle((x0,y0,x1,y1),r,fill=(255,255,255,255)); b.alpha_composite(d)
def bandeau(w,h):
    S=3; W,H=w*S,h*S; b=fond(W,H); d=Image.new('RGBA',b.size,(0,0,0,0)); g=ImageDraw.Draw(d)
    # cordons qui descendent vers les logos, comme sur l'icône du jeu
    for i,x in enumerate((.20,.40,.60,.80)): c=(255,176,46,70) if i%2==0 else (92,190,255,70); g.line([(W*x,H*.30),(W*x,H*.42)],fill=c,width=max(2,W//60)); g.ellipse((W*x-W*.022,H*.42-W*.022,W*x+W*.022,H*.42+W*.022),fill=c[:3]+(130,))
    b.alpha_composite(d); mettre(b,lo(J+'icone.png'),W/2,H*.17,W*.56,H*.27)
    carte(b,W*.10,H*.455,W*.90,H*.655,W*.05); mettre(b,lo(I+'logo_club.png'),W/2,H*.555,W*.72,H*.18)
    carte(b,W*.10,H*.675,W*.90,H*.785,W*.05); mettre(b,lo(I+'logo_ist.png'),W/2,H*.73,W*.70,H*.09)
    mettre(b,lo(I+'logo_dedsec.png'),W/2,H*.892,W*.62,H*.175); return b.convert('RGB').resize((w,h),Image.LANCZOS)
for k in (100,125,150,200,250): bandeau(164*k//100,314*k//100).save(f'images/bandeau_{k}.png'); ic=lo(J+'icone.png').resize((58*k//100,)*2,Image.LANCZOS); ic.save(f'images/vignette_{k}.png')
bandeau(410,785).save(r'rendus/s2.jpg')
