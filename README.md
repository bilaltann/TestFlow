# TestFlow - Öğrenci Kod Değerlendirme, Analiz ve İntihal Tespit Platformu

TestFlow, eğitim kurumlarında öğrencilerin gönderdiği kod ödevlerini otomatik test etmek, intihal (benzerlik) durumlarını incelemek ve yapay zeka tarafından üretilip üretilmediğini tespit etmek amacıyla geliştirilmiş uçtan uca bir kod değerlendirme ve analiz platformudur.

---

## 🚀 Projenin Amacı ve Mimarisi

### Amacı
TestFlow, öğretmenlerin ödev tanımlamasını, öğrencilerin kod teslim etmesini ve sistemin bu kodları anlık olarak test ederek geri bildirim vermesini sağlar. Platform sadece kod çalıştırmakla kalmaz; akademik dürüstlüğü korumak için iki kritik analiz gerçekleştirir:
1. **İntihal Analizi:** Öğrenci kodlarını kendi aralarında ve farklı benzerlik algoritmalarıyla (Jaccard, Cosine, LCS, GST ve Dockerize Dolos CLI) kıyaslayarak intihal durumlarını raporlar.
2. **Yapay Zeka (AI) Kod Tespiti:** Gönderilen kodun ChatGPT, Copilot gibi yapay zeka araçları tarafından yazılıp yazılmadığını derin öğrenme (CodeBERT) yardımıyla analiz eder.

### Mimari Yapı
Proje, arka planda .NET 8 (C#) ile **Clean Architecture** prensiplerine uygun olarak katmanlı mimaride geliştirilmiştir. Frontend tarafında modern **Angular** kütüphanesi tercih edilmiş, yapay zeka analizi için ise **FastAPI (Python)** entegrasyonu kurulmuştur.

```mermaid
graph TD
    Angular[Angular Frontend :4200] -->|HTTP Requests| WebAPI[ASP.NET Core Web API :7049 / :5177]
    WebAPI -->|Entity Framework| DB[(SQL Server)]
    WebAPI -->|HTTP / Docker| Piston[Piston Code Execution :2000]
    WebAPI -->|Docker Volume| Dolos[Dolos CLI Docker Container]
    WebAPI -->|HTTP| FastAPI[FastAPI - CodeBERT Service :8001]
```

---

## ⚙️ Geliştirme Akışı ve Portlar

Sistem 4 temel servisin bir arada çalışmasıyla ayakta kalır:

| Servis | Teknoloji / Çalışma Ortamı | Varsayılan Adres / Port | Görevi |
| :--- | :--- | :--- | :--- |
| **Frontend UI** | Angular (v21) | `http://localhost:4200` | Kullanıcı arayüzü, Kod Editörü, Raporlama Ekranları |
| **Backend API** | .NET 8 WebAPI | `https://localhost:7049` (Swagger: `/swagger`) | Auth, İş kuralları, veritabanı yönetimi ve servis orkestrasyonu |
| **AI Detector** | Python FastAPI & CodeBERT | `http://localhost:8001` | Pseudo-Perplexity analizi ile yapay zeka kod tespiti |
| **Piston Engine** | Piston (Docker/Local) | `http://localhost:2000` | Öğrenci kodlarını izole bir sandbox ortamında güvenli çalıştırma |

---

## 📂 Klasör Yapısı

```text
TestFlow/
├── TestFlow-UI/                  # Angular tabanlı Frontend uygulaması
├── TestFlow.Domain/              # Core Domain Katmanı (Entitiler, Enums, Sabitler)
├── TestFlow.Application/         # Business Logic, DTOs, Interface tanımları ve Servisler
├── TestFlow.Infrastructure/      # Dış servis entegrasyonları (Dolos, Piston, CodeBERT, DB Context, Repositories)
├── TestFlow.WebAPI/              # API Controller katmanı, JWT Auth yapılandırması
├── TestFlowDbContext/            # Yardımcı veritabanı sınıf kütüphanesi
├── ai-services/
│   └── codebert-detector/        # Python FastAPI + CodeBERT yapay zeka tespit servisi
├── test-codes/                   # Test ve benzerlik analizi için örnek python kodları
├── piston/                       # Piston Kod Çalıştırma Motoru dizini (Opsiyonel / submodule)
├── docker-compose.ai.yml         # AI servislerini ve bağımlılıkları ayağa kaldıran compose dosyası
├── Dockerfile                    # Test çalıştırma konteyner şablonu (pytest tabanlı)
└── TestFlow.sln                  # .NET Solution dosyası
```

---

## 🛠️ Hızlı Başlangıç (Quick Start)

Sistemi lokal ortamınızda çalıştırmak için aşağıdaki adımları sırasıyla uygulayınız:

### Ön Gereksinimler
- **.NET 8 SDK**
- **Node.js** (v18+) ve **Angular CLI**
- **Python 3.10+** (ve pip)
- **Docker Desktop** (Dolos ve CodeBERT servisleri için aktif olmalıdır)
- **MS SQL Server** (LocalDB veya Express)

---

### Adım 1: Depoyu Klonlayın
```bash
git clone https://github.com/bilaltann/TestFlow.git
cd TestFlow
```

### Adım 2: Veritabanını Yapılandırın
1. `TestFlow.WebAPI/appsettings.json` dosyasını açarak `ConnectionStrings:SQLServer` alanını kendi SQL Server adresinize göre güncelleyin:
   ```json
   "ConnectionStrings": {
     "SQLServer": "Server=YOUR_SERVER_NAME;Database=TestFlowDB;Trusted_Connection=True;TrustServerCertificate=True;"
   }
   ```
2. Terminalde ana dizindeyken migration'ları uygulayarak veritabanı şemasını oluşturun:
   ```bash
   dotnet ef database update --project TestFlow.Infrastructure --startup-project TestFlow.WebAPI
   ```

### Adım 3: AI Servisini Çalıştırın (FastAPI + CodeBERT)
Docker yardımıyla CodeBERT modelini barındıran FastAPI servisini ayağa kaldırın:
```bash
docker-compose -f docker-compose.ai.yml up -d --build
```
*Alternatif olarak, `ai-services/codebert-detector` dizinine girip bağımlılıkları kurarak `python app.py` ile manuel de çalıştırabilirsiniz.*

### Adım 4: Piston Kod Çalıştırma Motorunu Başlatın
Piston motoru `.gitignore` kapsamında olduğu için projeyi klonladığınızda `piston` klasörü gelmeyecektir. Piston motorunu lokal ortamınızda `http://localhost:2000` portunda çalıştırmak için iki yöntemden birini seçebilirsiniz:

#### Yöntem A: Docker ile Çalıştırma (Önerilen)
1. Piston konteynerini başlatın:
   ```bash
   docker run -d -p 2000:2000 --name testflow-piston engineer-man/piston
   ```
2. Piston motoruna Python 3.10 çalışma ortamını (run-time) yükleyin:
   ```bash
   curl -X POST http://localhost:2000/api/v2/packages -H "Content-Type: application/json" -d "{\"language\": \"python\", \"version\": \"3.10.0\"}"
   ```

#### Yöntem B: Yerel Klonlama ve Kurulum
1. Piston deposunu doğrudan klonlayın:
   ```bash
   git clone https://github.com/engineer-man/piston.git
   ```
2. Piston'un kendi dokümantasyonundaki adımları izleyerek yerel kurulumunu tamamlayın.


### Adım 5: Backend API'yi Başlatın
```bash
cd TestFlow.WebAPI
dotnet run
```
Servis başarıyla ayağa kalktığında `https://localhost:7049/swagger` adresinden API dokümantasyonuna erişebilirsiniz.

### Adım 6: Frontend'i Başlatın
1. `TestFlow-UI` dizinine geçin:
   ```bash
   cd ../TestFlow-UI
   ```
2. Bağımlılıkları yükleyin ve uygulamayı başlatın:
   ```bash
   npm install
   ng serve
   ```
3. Tarayıcınızdan `http://localhost:4200` adresine giderek platformu kullanmaya başlayabilirsiniz.

---

## 🐳 Dolos Benzerlik Analizörü Kurulumu

Dolos, öğrenciler tarafından yüklenen kodların birbirleriyle olan benzerliğini (intihal oranlarını) tespit etmek için kullanılan güçlü bir analiz aracıdır. TestFlow platformu, Dolos CLI aracını yerel sistemde karmaşık bağımlılık kurulumlarıyla uğraşmamak için **Docker** üzerinden çalıştıracak şekilde entegre etmiştir.

### 1. Docker ile Kurulum (Önerilen ve Varsayılan Yöntem)
Dolos'un Docker üzerinde çalışabilmesi için sisteminizde Docker Desktop uygulamasının açık olması gerekir.

1. Dolos CLI imajını Docker Hub'dan çekin:
   ```bash
   docker pull ghcr.io/dodona-edu/dolos-cli:latest
   ```
2. .NET uygulamasının çalışırken geçici dosyaları (kodların sıkıştırılmış halleri ve rapor çıktıları) yazabileceği bir geçici dizin oluşturun. Varsayılan olarak backend `C:\tmp\dolos` yolunu kullanmaktadır.
   * Windows PowerShell ile hızlıca oluşturmak için:
     ```powershell
     New-Item -Path "C:\tmp\dolos" -ItemType Directory -Force
     ```
3. `TestFlow.WebAPI/appsettings.json` dosyasındaki ayarların doğru olduğunu teyit edin:
   ```json
   "Dolos": {
     "TempPath": "C:\\tmp\\dolos",
     "DockerImage": "ghcr.io/dodona-edu/dolos-cli:latest",
     "TimeoutSeconds": 120
   }
   ```

### 2. NPM ile Yerel (Native) Kurulum (Alternatif)
Eğer sistemi Docker olmadan doğrudan yerel işletim sisteminizde çalıştırmak isterseniz:

1. Node.js yüklü olduğundan emin olun ve global olarak Dolos CLI'yı kurun:
   ```bash
   npm install -g @dodona/dolos
   ```
   *Not: Windows üzerinde yerel kurulum yaparken tree-sitter kütüphanelerinin derlenebilmesi için sisteminizde C++ derleme araçlarının (Visual Studio Build Tools) kurulu olması gerekebilir.*
