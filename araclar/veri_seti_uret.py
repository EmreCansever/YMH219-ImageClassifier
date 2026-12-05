"""
YMH219-ImageClassifier için sentetik geometrik şekil veri seti üretici.

Her görsel 128x128 piksel; rastgele arka plan rengi + gürültü, rastgele renk, boyut,
konum ve dönme açısıyla bir daire, kare veya üçgen içerir. Şekillerin bir kısmı içi boş
(yalnızca kenar çizgisi) çizilir. Sabit tohum (seed) sayesinde her çalıştırmada aynı veri üretilir.

Kullanım:  python araclar/veri_seti_uret.py
Çıktı:     veri-seti/egitim/<kategori>/*.jpg  ve  veri-seti/test/<kategori>/*.jpg
"""
import math
import os
import random

from PIL import Image, ImageDraw, ImageFilter

BOYUT = 128
KATEGORILER = ["daire", "kare", "ucgen"]
EGITIM_ADEDI = 60
TEST_ADEDI = 10

KOK = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "veri-seti")


def rastgele_renk(rnd, acik=None):
    if acik is True:
        return tuple(rnd.randint(170, 255) for _ in range(3))
    if acik is False:
        return tuple(rnd.randint(0, 120) for _ in range(3))
    return tuple(rnd.randint(0, 255) for _ in range(3))


def kose_noktalari(merkez, yaricap, kenar_sayisi, aci):
    cx, cy = merkez
    return [
        (cx + yaricap * math.cos(aci + 2 * math.pi * i / kenar_sayisi),
         cy + yaricap * math.sin(aci + 2 * math.pi * i / kenar_sayisi))
        for i in range(kenar_sayisi)
    ]


def gorsel_uret(kategori, rnd):
    acik_arka_plan = rnd.random() < 0.5
    arka = rastgele_renk(rnd, acik=acik_arka_plan)
    on = rastgele_renk(rnd, acik=not acik_arka_plan)

    img = Image.new("RGB", (BOYUT, BOYUT), arka)
    piksel = img.load()
    for _ in range(BOYUT * BOYUT // 6):
        x, y = rnd.randrange(BOYUT), rnd.randrange(BOYUT)
        r, g, b = piksel[x, y]
        d = rnd.randint(-25, 25)
        piksel[x, y] = (max(0, min(255, r + d)), max(0, min(255, g + d)), max(0, min(255, b + d)))

    ciz = ImageDraw.Draw(img)
    yaricap = rnd.randint(22, 46)
    pay = yaricap + 4
    merkez = (rnd.randint(pay, BOYUT - pay), rnd.randint(pay, BOYUT - pay))
    aci = rnd.uniform(0, 2 * math.pi)
    ici_bos = rnd.random() < 0.3
    kalinlik = rnd.randint(3, 6)

    if kategori == "daire":
        kutu = [merkez[0] - yaricap, merkez[1] - yaricap, merkez[0] + yaricap, merkez[1] + yaricap]
        if ici_bos:
            ciz.ellipse(kutu, outline=on, width=kalinlik)
        else:
            ciz.ellipse(kutu, fill=on)
    else:
        noktalar = kose_noktalari(merkez, yaricap, 4 if kategori == "kare" else 3, aci)
        if ici_bos:
            ciz.line(noktalar + [noktalar[0]], fill=on, width=kalinlik, joint="curve")
        else:
            ciz.polygon(noktalar, fill=on)

    if rnd.random() < 0.3:
        img = img.filter(ImageFilter.GaussianBlur(rnd.uniform(0.5, 1.2)))
    return img


def main():
    rnd = random.Random(219)
    for bolum, adet in (("egitim", EGITIM_ADEDI), ("test", TEST_ADEDI)):
        for kategori in KATEGORILER:
            klasor = os.path.join(KOK, bolum, kategori)
            os.makedirs(klasor, exist_ok=True)
            for i in range(1, adet + 1):
                gorsel_uret(kategori, rnd).save(os.path.join(klasor, f"{kategori}_{i:03d}.jpg"), quality=90)
    print("Veri seti üretildi:", os.path.normpath(KOK))


if __name__ == "__main__":
    main()
