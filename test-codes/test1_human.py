def ortalama_hesapla(notlar):
    # verilen notların ortalamasını bulur
    if len(notlar) == 0:
        return 0
    
    toplam = 0
    for n in notlar:
        toplam = toplam + n
    
    sonuc = toplam / len(notlar)
    return sonuc


def gecenleri_bul(ogrenciler):
    # 60 ve uzeri alanlari gecmis sayar
    gecenler = []
    for o in ogrenciler:
        ort = ortalama_hesapla(o["notlar"])
        if ort >= 60:
            gecenler.append(o["isim"])
    
    return gecenler


def raporu_olustur(ogrenciler):
    # tum Ogrenciler icin rapor hazirlar
    rapor = []
    for o in ogrenciler:
        ort = ortalama_hesapla(o["notlar"])
        durum = "Gecti" if ort >= 60 else "Kaldi"
        
        rapor.append({
            "isim": o["isim"],
            "ortalama": ort,
            "durum": durum
        })
    
    return rapor


# ana program
if __name__ == "__main__":
    ogrenci_listesi = [
        {"isim": "Ali", "notlar": [80, 90, 85]},
        {"isim": "Ayse", "notlar": [50, 60, 55]},
        {"isim": "Mehmet", "notlar": [70, 75, 80]}
    ]
    
    print("Gecen Ogrenciler:", gecenleri_bul(ogrenci_listesi))
    print("\nDetayli Rapor:")
    for r in raporu_olustur(ogrenci_listesi):
        print(f"{r['isim']}: {r['ortalama']} - {r['durum']}")
