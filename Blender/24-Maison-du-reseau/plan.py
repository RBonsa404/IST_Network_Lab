# -*- coding: utf-8 -*-
"""Plan de la Maison du Réseau : une seule source pour le document, le modèle et les niveaux. Mètres ; x vers l'est, y vers le sud ; cotes à l'axe des murs."""
import json, math, os, sys
from collections import deque
L, P, H = 36.0, 18.0, 3.6           # longueur, profondeur, hauteur d'étage (sol à sol)
ME, MI = .30, .20                   # murs extérieurs et intérieurs
YN, YS = 7.5, 10.5                  # couloir entre ces deux axes
C = ("Escalier", 12, 0, 15.2, YN, "circ"), ("Ascenseur", 15.2, 4.9, 17.6, YN, "circ"), ("Gaine courants forts", 15.2, 0, 17.6, 2.5, "tech"), ("Gaine courants faibles", 15.2, 2.5, 17.6, 4.9, "tech")
ETAGES = [
 ("Rez-de-chaussée", "0", [("Couloir", 0, YN, L, YS, "circ"), *C,
   ("Cafétéria", 0, 0, 7, YN, "vie"), ("Sanitaires", 7, 0, 12, YN, "vie"), ("Répartiteur RDC", 17.6, 0, 21.2, YN, "tech"), ("Arrivée opérateurs", 21.2, 0, 25.2, YN, "tech"), ("Énergie", 25.2, 0, 30.4, YN, "tech"), ("Magasin", 30.4, 0, L, YN, "serv"),
   ("Salle polyvalente", 0, YS, 12, P, "cours"), ("Hall", 12, YS, 21, P, "circ"), ("Poste de sécurité", 21, YS, 24.6, P, "serv"), ("Atelier de câblage", 24.6, YS, L, P, "tp")]),
 ("Premier étage", "1", [("Couloir", 0, YN, L, YS, "circ"), *C,
   ("Bureau du Club", 0, 0, 6, YN, "serv"), ("Salle de réunion", 6, 0, 12, YN, "serv"), ("Répartiteur étage 1", 17.6, 0, 21.2, YN, "tech"), ("Sas", 21.2, 0, 23.8, YN, "tech"), ("Salle serveurs", 23.8, 0, L, YN, "tech"),
   ("Labo réseau A", 0, YS, 10.5, P, "tp"), ("Labo réseau B", 10.5, YS, 21, P, "tp"), ("Salle de supervision", 21, YS, 30, P, "tp"), ("Salle de crise", 30, YS, L, P, "serv")]),
 ("Deuxième étage", "2", [("Couloir", 0, YN, L, YS, "circ"), *C,
   ("Salle TP 1", 0, 0, 12, YN, "tp"), ("Répartiteur étage 2", 17.6, 0, 21.2, YN, "tech"), ("Salle de cours", 21.2, 0, 31, YN, "cours"), ("Sanitaires", 31, 0, L, YN, "vie"),
   ("Salle TP 2", 0, YS, 12, P, "tp"), ("Labo sans-fil et voix", 12, YS, 21, P, "tp"), ("Plateau entreprise", 21, YS, L, P, "tp")]),
]
# portes : étage, pièce A, pièce B, centre, sens (h : mur est-ouest), largeur ; B « dehors » : sortie
S = lambda a, x, w=.9, b="Couloir": (a, b, x, YS, "h", w)
N = lambda a, x, w=.9, b="Couloir": (a, b, x, YN, "h", w)
COMMUN = [N("Escalier", 13.6, 1.4), N("Ascenseur", 16.4, 1.1), ("Couloir", "dehors", L, 9, "v", 1.4)]
def gaines(rep): return [N(rep, 19.4), (rep, "Gaine courants forts", 17.6, 1.25, "v", .9), (rep, "Gaine courants faibles", 17.6, 3.7, "v", .9)]
PORTES = [
 COMMUN + gaines("Répartiteur RDC") + [N("Cafétéria", 3.5, 1.4), N("Sanitaires", 9.5), N("Arrivée opérateurs", 23.2), N("Énergie", 27.8, 1.4), N("Magasin", 33.2, 1.4), S("Salle polyvalente", 3, 1.4), S("Salle polyvalente", 9, 1.4), S("Hall", 16.5, 6.0), S("Poste de sécurité", 22.8), S("Atelier de câblage", 30.3, 1.4), ("Hall", "dehors", 16.5, P, "h", 2.8)],
 COMMUN + gaines("Répartiteur étage 1") + [N("Bureau du Club", 3), N("Salle de réunion", 9), N("Sas", 22.5, 1.4), ("Sas", "Salle serveurs", 23.8, 5.6, "v", 1.4), S("Labo réseau A", 8.7, 1.4), S("Labo réseau B", 12.3, 1.4), S("Salle de supervision", 22.6, 1.4), S("Salle de crise", 33)],
 COMMUN + gaines("Répartiteur étage 2") + [N("Salle TP 1", 10.5, 1.4), N("Salle de cours", 22.6, 1.4), N("Sanitaires", 33.5), S("Salle TP 2", 10.5, 1.4), S("Labo sans-fil et voix", 13.5, 1.4), S("Plateau entreprise", 22.6, 1.4)],
]
VITRES = [(1, "Salle serveurs", 25.0, 34.6, YN), (1, "Salle de supervision", 24.4, 29.6, YS), (0, "Poste de sécurité", 21, 11.6, 13.8), (1, "Labo réseau A", 1.0, 7.4, YS), (1, "Labo réseau B", 13.6, 20.0, YS)]
SANS_FENETRE = {"Salle serveurs", "Sas", "Gaine courants forts", "Gaine courants faibles", "Ascenseur", "Énergie", "Arrivée opérateurs"} | {"Répartiteur RDC", "Répartiteur étage 1", "Répartiteur étage 2"}
# prises réseau par pièce (deux par poste ou par usage), et points d'accès Wi-Fi au plafond
PRISES = {"Cafétéria": 4, "Salle polyvalente": 12, "Hall": 4, "Poste de sécurité": 8, "Atelier de câblage": 24, "Magasin": 4, "Énergie": 2, "Bureau du Club": 8, "Salle de réunion": 6, "Labo réseau A": 24, "Labo réseau B": 24, "Salle de supervision": 24, "Salle de crise": 8, "Salle TP 1": 26, "Salle TP 2": 26, "Salle de cours": 8, "Labo sans-fil et voix": 24, "Plateau entreprise": 36}
POSTES = {"Atelier de câblage": 12, "Labo réseau A": 12, "Labo réseau B": 12, "Salle de supervision": 6, "Salle TP 1": 24, "Salle TP 2": 24, "Labo sans-fil et voix": 12, "Plateau entreprise": 16, "Bureau du Club": 4}

def interieur(r):
    n, a, b, c, d, t = r; return (a + (ME if a == 0 else MI / 2), b + (ME if b == 0 else MI / 2), c - (ME if c == L else MI / 2), d - (ME if d == P else MI / 2))
def surface(r): a, b, c, d = interieur(r); return (c - a) * (d - b)

def controle():
    ok = True
    def V(n, bon, t):
        nonlocal ok; ok &= bool(bon); print("PLAN", n, t, "OK" if bon else "ECART")
    for e, (nom, k, R) in enumerate(ETAGES):
        aire = sum((c - a) * (d - b) for _, a, b, c, d, _ in R); V(nom + ", pavage", abs(aire - L * P) < 1e-6, f"{aire:.2f} m² sur {L * P:.2f}")
        ch = [(x[0], y[0]) for i, x in enumerate(R) for y in R[i + 1:] if min(x[3], y[3]) - max(x[1], y[1]) > 1e-6 and min(x[4], y[4]) - max(x[2], y[2]) > 1e-6]; V(nom + ", chevauchements", not ch, ch or 0)
        D = {r[0]: r for r in R}; mal = []
        for a, b, x, y, s, w in PORTES[e]:
            for q in (a, b):
                if q == "dehors": continue
                _, x0, y0, x1, y1, _ = D[q]; bon = (s == "h" and min(abs(y - y0), abs(y - y1)) < 1e-6 and x0 + .15 <= x - w / 2 and x + w / 2 <= x1 - .15) or (s == "v" and min(abs(x - x0), abs(x - x1)) < 1e-6 and y0 + .15 <= y - w / 2 and y + w / 2 <= y1 - .15)
                if not bon: mal.append((a, b, q))
        V(nom + ", portes dans leurs murs", not mal, mal or len(PORTES[e]))
        vu = {"Couloir"}; f = deque(vu)
        while f:
            q = f.popleft()
            for a, b, *_ in PORTES[e]:
                for u, v in ((a, b), (b, a)):
                    if u == q and v not in vu: vu.add(v); f.append(v)
        V(nom + ", pièces accessibles", all(r[0] in vu for r in R), [r[0] for r in R if r[0] not in vu] or len(R))
        rep = next(r for r in R if r[0].startswith("Répartiteur")); rx, ry = (rep[1] + rep[3]) / 2, 3.0; pire = max((max(abs(x - rx) + abs(y - ry) for x in (r[1], r[3]) for y in (r[2], r[4])) + 2 * 3.0 + 3, r[0]) for r in R if r[0] in PRISES) # montées, descentes et 3 m de mou
        V(nom + ", câble le plus long", pire[0] <= 90, f"{pire[0]:.1f} m vers {pire[1]} (limite 90)"); V(nom + ", prises", True, sum(PRISES.get(r[0], 0) for r in R))
        if e: V(nom + ", répartiteur au-dessus du précédent", rep[1:5] == next(r for r in ETAGES[e - 1][2] if r[0].startswith("Répartiteur"))[1:5], "aligné")
        sort = [9 - 9 + x for x in (0,)]; loin = max(min(abs(cx - 13.6), abs(cx - L)) for r in R for cx in (r[1], r[3])) + 7.5; V(nom + ", chemin vers une sortie", loin <= 40, f"{loin:.1f} m au plus")
    a = sum(surface(r) for _, _, R in ETAGES for r in R); print(f"PLAN total {a:.0f} m² utiles, {sum(PRISES.values())} prises, {sum(POSTES.values())} postes"); print("PLAN CONTROLE", "OK" if ok else "ECART"); return ok

def ecrire(f):
    json.dump(dict(L=L, P=P, H=H, murExt=ME, murInt=MI, etages=[dict(nom=n, k=k, pieces=[dict(nom=r[0], axe=r[1:5], dedans=interieur(r), type=r[5], m2=round(surface(r), 1), prises=PRISES.get(r[0], 0), postes=POSTES.get(r[0], 0)) for r in R], portes=PORTES[e]) for e, (n, k, R) in enumerate(ETAGES)], vitres=VITRES, sansFenetre=sorted(SANS_FENETRE)), open(f, "w", encoding="utf8"), ensure_ascii=False, indent=1)

def dessiner(dossier):
    from PIL import Image, ImageDraw, ImageFont
    E = 50; F = lambda s, g=False: ImageFont.truetype("C:/Windows/Fonts/" + ("segoeuib.ttf" if g else "segoeui.ttf"), s); T = dict(circ="#F2F0EA", tech="#FBE3C4", tp="#D5E6F7", cours="#DDEFD9", serv="#ECE4F4", vie="#F7F3D6"); M = "#1D2A3A"
    for e, (nom, k, R) in enumerate(ETAGES):
        W, Hh = int((L + 2.4) * E), int((P + 5.4) * E); im = Image.new("RGB", (W, Hh), "white"); d = ImageDraw.Draw(im); X = lambda x: (x + 1.2) * E; Y = lambda y: (y + 2.4) * E
        d.text((X(0), 14), f"Maison du Réseau : {nom.lower()}", font=F(38, True), fill=M); d.text((X(L) - 330, 24), "échelle : 1 carreau = 1 m", font=F(22), fill="#667")
        d.rectangle([X(0), Y(0), X(L), Y(P)], fill=M)
        for r in R:
            a, b, c, dd = interieur(r); d.rectangle([X(a), Y(b), X(c), Y(dd)], fill=T[r[5]])
            for gx in range(math.ceil(a), int(c) + 1): d.line([X(gx), Y(b), X(gx), Y(dd)], fill="#E3E3E0" if r[5] == "circ" else "#FFFFFF", width=1)
            for gy in range(math.ceil(b), int(dd) + 1): d.line([X(a), Y(gy), X(c), Y(gy)], fill="#E3E3E0" if r[5] == "circ" else "#FFFFFF", width=1)
        for r in R: # fenêtres
            a, b, c, dd = interieur(r)
            if r[0] in SANS_FENETRE or r[0] == "Couloir": continue
            for y, au in ((0, r[2] == 0), (P - ME, r[4] == P)):
                if not au: continue
                n = max(1, round((c - a) / 3)); 
                for i in range(n):
                    xc = a + (c - a) * (i + .5) / n
                    if r[0] == "Hall" and abs(xc - 16.5) < 2: continue
                    d.rectangle([X(xc - .8), Y(y), X(xc + .8), Y(y + ME)], fill="#9CC9E8", outline=M)
        for q, n, x0, x1, y in VITRES:
            if q != e: continue
            if n == "Poste de sécurité": d.rectangle([X(21 - .1), Y(x1), X(21 + .1), Y(y)], fill="#6FB6E3")
            else: d.rectangle([X(x0), Y(y - .1), X(x1), Y(y + .1)], fill="#6FB6E3")
        for a, b, x, y, s, w in PORTES[e]:
            ep = ME if b == "dehors" else MI; yy = P - ME / 2 if (s == "h" and y == P) else y; xx = L - ME / 2 if (s == "v" and x == L) else x
            d.rectangle([X(xx - w / 2), Y(yy - ep / 2), X(xx + w / 2), Y(yy + ep / 2)] if s == "h" else [X(xx - ep / 2), Y(yy - w / 2), X(xx + ep / 2), Y(yy + w / 2)], fill="#E08A2E")
        for a, x in (("Escalier", 0),):
            r = next(q for q in R if q[0] == a); a0, b0, c0, d0 = interieur(r)
            for i in range(11): y = b0 + 1.4 + i * .3; d.line([X(a0), Y(y), X(c0), Y(y)], fill="#999", width=2)
            d.line([X((a0 + c0) / 2), Y(b0 + 1.4), X((a0 + c0) / 2), Y(b0 + 4.4)], fill=M, width=4)
        for r in R:
            a, b, c, dd = interieur(r); w = (c - a) * E; t = r[0]; s = 25
            def coupe(t, f):
                l, cur = [], ""
                for m in t.split():
                    if d.textlength((cur + " " + m).strip(), font=f) > w - 12 and cur: l.append(cur); cur = m
                    else: cur = (cur + " " + m).strip()
                return l + [cur]
            while s > 14 and max(d.textlength(x, font=F(s, True)) for x in coupe(t, F(s, True))) > w - 12: s -= 1
            li = [(x, F(s, True), M) for x in coupe(t, F(s, True))] + [(f"{surface(r):.0f} m²", F(max(15, s - 5)), "#445")] + ([(f"{POSTES[t]} postes", F(max(15, s - 5)), "#1F5E99")] if t in POSTES else []); h = sum(f.size + 6 for _, f, _ in li); y = Y((b + dd) / 2 if t != "Escalier" else dd - .9) - h / 2
            if t == "Couloir": y = Y(9) - h / 2
            cx = X((a + c) / 2) if t != "Couloir" else X(4)
            for x, f, col in li: d.text((cx - d.textlength(x, font=f) / 2, y), x, font=f, fill=col); y += f.size + 6
        for x in range(0, 37, 6): d.line([X(x), Y(-.55), X(x), Y(-.2)], fill="#667", width=2); d.text((X(x) - 14, Y(-.95)), f"{x} m", font=F(20), fill="#667")
        yb = Y(P + .55); x = X(0)
        for n, t in (("Circulations", "circ"), ("Locaux techniques", "tech"), ("Travaux pratiques", "tp"), ("Cours", "cours"), ("Bureaux et services", "serv"), ("Vie du bâtiment", "vie")): d.rectangle([x, yb, x + 26, yb + 26], fill=T[t], outline=M); d.text((x + 34, yb - 3), n, font=F(22), fill=M); x += 60 + d.textlength(n, font=F(22))
        for n, c in (("Porte", "#E08A2E"), ("Vitrage", "#6FB6E3")): d.rectangle([x, yb, x + 26, yb + 26], fill=c); d.text((x + 34, yb - 3), n, font=F(22), fill=M); x += 60 + d.textlength(n, font=F(22))
        d.text((X(0), yb + 44), "Escalier de secours extérieur au bout est du couloir. Entrée principale au sud, par le hall." if e == 0 else "Escalier de secours extérieur au bout est du couloir. Gaines et répartiteur à l'aplomb des autres étages.", font=F(21), fill="#556"); im.save(os.path.join(dossier, f"maison-etage-{k}.png"))

if __name__ == "__main__":
    bon = controle(); ici = os.path.dirname(os.path.abspath(__file__)); ecrire(ici + "/plan.json"); dessiner(r"rendus"); sys.exit(0 if bon else 1)
