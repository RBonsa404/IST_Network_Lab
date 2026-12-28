"""Variante du quartier où la Maison du Réseau (36 x 18 m, plan x 0 à 36, y 22,5 à 40,5, son hall tourné vers la cour) remplace l'ancien bâtiment de cours. Le mur sud passe de 40 à 44 : la rue garde 6 m.
blender -b --python quartier_maison.py"""
s=open('E:/IST_Network_Lab/Blender/21-Quartier/quartier.py',encoding='utf8').read()
def r(a,b,n=1):
    global s; assert s.count(a)==n,(a,s.count(a)); s=s.replace(a,b)
r("X0,X1,Y0,Y1=-20,42,-8,40","X0,X1,Y0,Y1=-20,42,-8,44")
r("cours(1,37,25,34,6,3,'enduit_creme','enduit_bleu')\nboite(C,'beton',1,37.5,23.6,24.9,SOL-.1,SOL+.15,'b')","""boite(C,'beton',-1.2,37.2,21.3,41.7,SOL-.1,-.012,'b')                                    # trottoir de propreté de la Maison
boite(C,'beton',-5.0,-1.2,31.0,37.0,SOL-.1,-.012,'b')                                      # pied de l'escalier de secours
boite(C,'beton',18.2,22.2,18.21,21.3,SOL-.1,SOL+.04,'b'); boite(C,'beton',-9.5,-7.5,13.8,33.0,SOL-.1,SOL+.025,'b'); boite(C,'beton',-7.5,-5.0,31.0,33.0,SOL-.1,SOL+.025,'b')""")
r("(4,24.95,3.0,'b'),(16,24.95,3.0,'b'),(28,24.95,3.0,'b'),","(9,22.5,3.1,'n'),(27,22.5,3.1,'n'),(6,40.5,3.1,'s'),(18,40.5,3.1,'s'),(30,40.5,3.1,'s'),(0,31.5,3.1,'o'),")
r("(12,37.5,2,.7),(30,37.6,0,.7),","(-12.5,30,2,1.0),(-9.5,38,0,.95),")
r("(9,21.1,0,.68),(21.5,21.1,1,.62),(32.5,18.5,2,1.0)","(29.5,12,1,.9)")
for x in ("'/quartier.blend'","'/export/quartier.json'","'/export/quartier.fbx'"): r(x,x.replace('quartier','quartier_maison'))
exec(s)
