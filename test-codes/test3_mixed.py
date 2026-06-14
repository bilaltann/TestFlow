from typing import List, Dict


def ortalama_hesapla(notlar: List[float]) -> float:
    """
    Not ortalamasini hesaplar.
    """
    if not notlar:
        return 0.0
    
    toplam = sum(notlar)
    return round(toplam / len(notlar), 2)


def gecenleri_bul(ogrenciler: List[Dict]) -> List[str]:
    # 60 ve uzeri alanlari gecmis sayar
    gecenler = []
    
    for o in ogrenciler:
        isim = o.get("isim")
        notlar = o.get("notlar")
        
        if isim is None or notlar is None:
            continue
        
        ort = ortalama_hesapla(notlar)
        if ort >= 60:
            gecenler.append(isim)
    
    return gecenler


def raporu_olustur(ogrenciler: List[Dict]) -> List[Dict]:
    """
    Tum ogrenciler icin rapor hazirlar.
    Returns liste of dict with name, average, status
    """
    rapor = []
    
    for o in ogrenciler:
        isim = o.get("isim")
        notlar = o.get("notlar")
        
        if isim is None or notlar is None:
            continue
        
        ort = ortalama_hesapla(notlar)
        durum = "Gecti" if ort >= 60 else "Kaldi"
        
        rapor.append({
            "isim": isim,
            "ortalama": ort,
            "durum": durum
        })
    
    return rapor


# Test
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
