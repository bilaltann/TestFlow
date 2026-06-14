# TestFlow - Frontend (Angular UI)

TestFlow platformunun kullanıcı arayüzü, modern **Angular (v21)** framework'ü kullanılarak Single Page Application (SPA) mimarisiyle geliştirilmiştir.

---

## 🎨 Özellikler ve Yetenekler

- **Çift Tema Desteği (Aydınlık / Karanlık Mod):** CSS değişkenleri (`variables.css`) aracılığıyla dinamik tema değişimi desteklenir.
- **Entegre Kod Editörü:** Öğrencilerin kodlarını tarayıcı üzerinde yazıp test edebilecekleri bir editör bileşeni barındırır.
- **Dinamik Test İlerlemesi:** Kod çalıştırma sırasında başarı oranını (geçen test/toplam test) anlık olarak gösteren animasyonlu ilerleme çubuğu (progress bar) bulunur.
- **Yapay Zeka ve Benzerlik Raporları:** İntihal tespit sonuçları (Dolos & Jaccard/Cosine/LCS/GST karşılaştırmaları) ve CodeBERT yapay zeka tespit skorları grafiksel/tablosal olarak sunulur.
- **Rol Tabanlı Arayüz:** Öğretmen ve Öğrenciler için ayrı yetki sınırlarına göre dinamik dashboard ekranları sağlanır.

---

## 🛠️ Kurulum ve Çalıştırma

### Geliştirme Sunucusu (Development Server)
1. Gerekli paketleri indirin:
   ```bash
   npm install
   ```
2. Geliştirme sunucusunu başlatın:
   ```bash
   ng serve
   ```
3. Tarayıcınızdan `http://localhost:4200/` adresine gidin. Dosyalarda değişiklik yaptığınızda uygulama otomatik olarak yenilenecektir.

### Prodüksiyon Derlemesi (Build for Production)
Projenizi derleyip prodüksiyona hazır hale getirmek için:
```bash
ng build
```
Derleme çıktıları `dist/` klasöründe toplanacaktır.

---

## ⚙️ Yapılandırma & Backend Bağlantısı

Uygulamanın Backend API bağlantısı servis sınıfları içinde tanımlanmıştır. 
Varsayılan olarak `https://localhost:7049` adresindeki API'ye istek atmaktadır.
- **Auth Service:** `src/app/services/auth.service.ts` -> JWT Token yönetimi, giriş/kayıt işlemleri.
- **Submission Service:** `src/app/services/submission.ts` -> Kod teslim etme, test sonuçlarını alma ve CodeBERT analiz isteği gönderme.
- **Dolos Service:** `src/app/services/dolos.ts` -> Benzerlik analiz raporlarını listeleme.
- **Assignment Service:** `src/app/services/assignment.ts` -> Ödev listesi ve detay yönetimi.

JWT Token yetkilendirmesi, her API isteğinde tarayıcı yerel depolama alanındaki (`localStorage`) anahtarı otomatik olarak HTTP header'ına ekleyen interseptör yapısıyla yönetilmektedir.

---

## 📂 Proje Yapısı

```text
TestFlow-UI/
├── src/
│   ├── app/
│   │   ├── components/       # Küçük ve tekrar kullanılabilir UI bileşenleri (formlar, navbar vb.)
│   │   │   └── submission-form/   # Kod teslim formu ve test sonuç gösterimi
│   │   ├── pages/            # Sayfa seviyesindeki ana bileşenler (login, register, dashboard)
│   │   ├── services/         # Backend API ile haberleşen servis dosyaları (Auth, Submission, Dolos)
│   │   ├── app.routes.ts     # Yönlendirme (Routing) tanımları ve yetkilendirme (Guards)
│   │   └── app.config.ts     # Global modüller ve provider ayarları
│   ├── assets/               # Resimler, logolar ve statik varlıklar
│   ├── index.html            # Ana HTML giriş noktası
│   └── styles.css            # Global CSS ve stil sistemi (Karanlık/Aydınlık tema değişkenleri)
├── angular.json              # Angular CLI yapılandırması
├── package.json              # Bağımlılık paketleri ve npm betikleri
└── tsconfig.json             # TypeScript konfigürasyonu
```
