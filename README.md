# PatiVet — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası:** G231210055
- **Adı Soyadı:** Mürsel Saylan
- **Ders Grubu:** 2-A
- **GitHub Bağlantısı:** https://github.com/murselsaylan/PatiVet

---

## Proje Hakkında

**PatiVet**, 2026-2027 Güz Dönemi Web Programlama dersi kapsamında **ASP.NET Core MVC** kullanılarak geliştirilen bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir.

Uygulama; veteriner kliniğinin sunduğu hizmetleri, veteriner hekimlerin uzmanlık alanları ve müsaitlik saatlerini, evcil hayvanların muayene ve aşı geçmişlerini, hayvan sahiplerinin randevu süreçlerini yönetir. Ayrıca iş kurallarını dış dünyaya açan bir **REST API** ve yapay zekâ asistanlarının doğrudan sorgu ve işlem yapabilmesini sağlayan bir **MCP (Model Context Protocol)** sunucusu barındırır.

MVC denetleyicileri, REST API ve MCP araçları aynı **servis katmanını** (`PatiVet/Services`) kullanır; böylece müsaitlik, hizmet süresi, çakışma kontrolü ve sahiplik kuralları her kanalda birebir aynı şekilde uygulanır.

## Özellikler

- **Klinik ve Hizmet Yönetimi (Admin):** Klinik bilgileri ve çalışma saatleri; hizmet türleri (muayene, aşı, kısırlaştırma, diş temizliği, bakım), hizmet süresi ve ücreti. İstemci (jQuery Unobtrusive) ve sunucu (DataAnnotations) doğrulaması.
- **Veteriner Hekim Yönetimi (Admin):** Hekim profilleri, uzmanlık alanı, `Veteriner` rolündeki kullanıcı hesabıyla eşleştirme, verebildiği hizmetler ve haftalık müsaitlik saatleri.
- **Üye Paneli:** Evcil hayvan CRUD (tür, ırk, doğum tarihi, kilo, fotoğraf yükleme — boyut, uzantı, MIME ve dosya imzası kontrolü), aşı kayıtları (yapılan ve bir sonraki doz tarihi). Başka bir üyenin kaydına URL'deki id değiştirilerek erişilemez (404).
- **Randevu Sistemi:** Hayvan → hizmet → hekim → tarih/saat akışı; hekim müsaitliği, klinik çalışma saatleri, mevcut randevular ve hizmet süresine göre **çakışma kontrolü**, çakışmada açıklayıcı uyarı ve aynı gün için boş saat önerileri. Randevu; hizmet, süre, ücret, hekim, hayvan, tarih/saat ve durum bilgisiyle saklanır.
- **Onay Mekanizması:** `Bekliyor` → `Onaylandı` / `Reddedildi` (red nedeni zorunlu) → `Tamamlandı`. Admin tüm randevuları, hekim yalnızca kendi randevularını yönetir. Tamamlanan randevuya hekim muayene notu yazar. Üye `Randevularım` sayfasından randevularını izler ve iptal edebilir.
- **Rol Bazlı Yetkilendirme:** `Admin`, `Veteriner`, `Uye` rolleri (ASP.NET Core Identity).
- **REST API & Raporlama:** LINQ ile filtreleme yapan, entity yerine DTO döndüren ve uygun HTTP durum kodlarını (200/201/400/401/403/404/409) kullanan uçlar.
- **MCP Sunucusu:** `ModelContextProtocol.AspNetCore` ile Bearer anahtarıyla korunan `/mcp` ucu ve 4 araç (`hizmetleri_listele`, `uygun_saatler`, `asi_takvimi`, `randevu_olustur`).

## Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 9), C#
- Entity Framework Core 9 (Code First, Migration) & LINQ
- SQLite
- ASP.NET Core Identity (çerez + Bearer token)
- ModelContextProtocol.AspNetCore (MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery (Validation Unobtrusive)

## Kurulum ve Çalıştırma

Ayrıntılı adımlar için [docs/KURULUM.md](docs/KURULUM.md) dosyasına bakınız. Kısaca:

```bash
dotnet tool restore
dotnet ef database update --project PatiVet
dotnet run --project PatiVet --launch-profile http
```

Uygulama ilk açılışta rolleri, admin hesabını ve örnek verileri (klinik, 5 hizmet, 2 hekim, müsaitlik saatleri) otomatik oluşturur.

| Rol | E-posta | Şifre |
|-----|---------|-------|
| Admin | `G231210055@sakarya.edu.tr` | `sau` |
| Üye | **Kayıt Ol** sayfasından oluşturulur | — |
| Veteriner | Admin panelinde hekim eklenirken hesap oluşturulur/bağlanır | — |

## Proje Yapısı

```
PatiVet/
├── Areas/Admin/            # Admin paneli: klinik, hizmet, hekim, müsaitlik, randevu yönetimi
├── Controllers/            # Üye (Pets, VaccinationRecords, Appointments), hekim (VetAppointments), hesap
│   └── Api/                # REST API denetleyicileri (/api/...)
├── Data/                   # ApplicationDbContext, DbSeeder, Migrations
├── Mcp/                    # MCP araçları (PatiVetTools)
├── Models/
│   ├── Entities/           # Domain varlıkları
│   ├── Dtos/               # API / MCP veri transfer nesneleri
│   ├── Enums/              # Roller, randevu durumu, Türkçe gün adları
│   └── ViewModels/         # Form ve ekran modelleri
├── Services/               # Ortak iş kuralları (randevu, hekim, aşı, rapor, hayvan sorguları)
└── Views/                  # Razor görünümleri (Bootstrap 5)
```

## Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    ApplicationUser ||--o{ Pet : "sahibidir"
    ApplicationUser ||--o{ Appointment : "talep eder"
    ApplicationUser |o--o| Veterinarian : "hekim hesabı"
    Clinic ||--o{ ClinicService : "sunar"
    Clinic ||--o{ Veterinarian : "istihdam eder"
    Veterinarian ||--o{ VeterinarianService : "verir"
    ClinicService ||--o{ VeterinarianService : "atanır"
    Veterinarian ||--o{ VeterinarianAvailability : "müsaitlik"
    Pet ||--o{ VaccinationRecord : "aşı geçmişi"
    Veterinarian |o--o{ VaccinationRecord : "uygular"
    Pet ||--o{ Appointment : "randevu alır"
    Veterinarian ||--o{ Appointment : "muayene eder"
    ClinicService ||--o{ Appointment : "kapsar"

    ApplicationUser {
        string Id PK
        string Email
        string FirstName
        string LastName
        string PhoneNumber
    }
    Clinic {
        int Id PK
        string Name
        string Address
        string Phone
        time OpeningTime
        time ClosingTime
    }
    ClinicService {
        int Id PK
        int ClinicId FK
        string Name
        int DurationMinutes
        decimal Price
        bool IsActive
    }
    Veterinarian {
        int Id PK
        int ClinicId FK
        string UserId FK
        string FullName
        string Email
        string Specialization
        bool IsActive
    }
    VeterinarianService {
        int VeterinarianId PK, FK
        int ClinicServiceId PK, FK
    }
    VeterinarianAvailability {
        int Id PK
        int VeterinarianId FK
        int DayOfWeek
        time StartTime
        time EndTime
        bool IsAvailable
    }
    Pet {
        int Id PK
        string OwnerId FK
        string Name
        string Species
        string Breed
        date BirthDate
        decimal WeightKg
        string PhotoPath
    }
    VaccinationRecord {
        int Id PK
        int PetId FK
        int VeterinarianId FK
        string VaccineName
        date AdministeredDate
        date NextDueDate
    }
    Appointment {
        int Id PK
        string OwnerId FK
        int PetId FK
        int VeterinarianId FK
        int ClinicServiceId FK
        date AppointmentDate
        time StartTime
        time EndTime
        int DurationMinutes
        decimal Price
        string Status
        string ExaminationNotes
        string RejectionReason
    }
```

## Ekran Görüntüleri

> **TODO:** Aşağıdaki ekran görüntüleri uygulama çalıştırılarak alınmalı ve belirtilen adlarla `docs/screenshots/` klasörüne eklenmelidir. Dosyalar eklendikten sonra her satırdaki yorum işaretleri (`<!--` ve `-->`) kaldırılarak görseller README'de gösterilir.

| # | Ekran | Dosya | Durum |
|---|-------|-------|-------|
| 1 | Ana sayfa (hizmetler ve hekimler) | `docs/screenshots/01-anasayfa.png` | TODO |
| 2 | Giriş / Kayıt sayfası | `docs/screenshots/02-giris-kayit.png` | TODO |
| 3 | Admin — Genel Bakış (dashboard) | `docs/screenshots/03-admin-dashboard.png` | TODO |
| 4 | Admin — Hizmet ekleme formu (doğrulama hatalarıyla) | `docs/screenshots/04-admin-hizmet-form.png` | TODO |
| 5 | Admin — Hekim ve müsaitlik saatleri | `docs/screenshots/05-admin-hekim-musaitlik.png` | TODO |
| 6 | Üye — Evcil hayvanlarım ve aşı kayıtları | `docs/screenshots/06-uye-evcil-hayvanlar.png` | TODO |
| 7 | Üye — Randevu alma ve çakışma uyarısı | `docs/screenshots/07-randevu-cakisma.png` | TODO |
| 8 | Hekim — Randevu onay/red ve muayene notu | `docs/screenshots/08-hekim-randevular.png` | TODO |
| 9 | REST API isteği (Postman / curl) | `docs/screenshots/09-rest-api.png` | TODO |
| 10 | MCP Inspector ile araç çağrısı | `docs/screenshots/10-mcp-inspector.png` | TODO |

<!-- ![Ana sayfa](docs/screenshots/01-anasayfa.png) -->
<!-- ![Giriş / Kayıt](docs/screenshots/02-giris-kayit.png) -->
<!-- ![Admin dashboard](docs/screenshots/03-admin-dashboard.png) -->
<!-- ![Hizmet formu](docs/screenshots/04-admin-hizmet-form.png) -->
<!-- ![Hekim ve müsaitlik](docs/screenshots/05-admin-hekim-musaitlik.png) -->
<!-- ![Evcil hayvanlar](docs/screenshots/06-uye-evcil-hayvanlar.png) -->
<!-- ![Randevu çakışma uyarısı](docs/screenshots/07-randevu-cakisma.png) -->
<!-- ![Hekim randevuları](docs/screenshots/08-hekim-randevular.png) -->
<!-- ![REST API](docs/screenshots/09-rest-api.png) -->

## REST API

Tüm uçlar `/api` altındadır, JSON (camelCase) döndürür ve entity yerine DTO kullanır. Hatalar `application/problem+json` (ProblemDetails) biçimindedir. Site oturum çerezi API'de de geçerlidir; oturum yoksa yönlendirme yerine **401**, rol uygun değilse **403** döner.

| Metot | Uç | Yetki | Açıklama | Durum kodları |
|-------|----|-------|----------|---------------|
| `POST` | `/api/auth/token` | Herkese açık | E-posta/şifre ile 8 saat geçerli Bearer anahtarı (MCP için) | 200, 400, 401 |
| `GET` | `/api/veterinarians?clinicId=&serviceId=&specialization=` | Herkese açık | Aktif hekimler; klinik, hizmet ve uzmanlık alanına göre LINQ filtreleme | 200 |
| `GET` | `/api/veterinarians/{id}` | Herkese açık | Tek hekim ve verdiği hizmetler | 200, 404 |
| `GET` | `/api/veterinarians/available?serviceId=&date=` | Oturum açmış | Hizmeti verebilen ve o gün boş saati olan hekimler + boş saatler | 200, 400, 404 |
| `GET` | `/api/pets/{petId}/vaccinations` | Sahibi / ilgili hekim / Admin | Aşı geçmişi ve sıradaki (veya gecikmiş) dozlar | 200, 404 |
| `GET` | `/api/appointments/{id}` | Uye (yalnızca kendi randevusu) | Randevu detayı | 200, 404 |
| `POST` | `/api/appointments` | Uye | `Bekliyor` durumunda randevu oluşturur | 201, 400, 409 |
| `GET` | `/api/reports/services?from=&to=&clinicId=` | Admin | Hizmet türüne göre randevu sayısı, gelir (tamamlanan) ve beklenen gelir (onaylı) | 200, 400 |

### Örnek İstek / Yanıt

```http
GET /api/veterinarians/available?serviceId=1&date=2026-12-21
Cookie: .AspNetCore.Identity.Application=...
```

```json
HTTP/1.1 200 OK
Content-Type: application/json; charset=utf-8

{
  "service": { "id": 1, "name": "Genel Muayene", "durationMinutes": 30, "price": 750 },
  "date": "2026-12-21",
  "veterinarians": [
    {
      "id": 1,
      "fullName": "Vet. Hek. Ayşe Yılmaz",
      "specialization": "İç Hastalıkları",
      "clinicName": "PatiVet Veteriner Kliniği",
      "availableSlots": ["09:00", "09:15", "09:30", "09:45", "10:00"]
    }
  ]
}
```

Çakışan bir saatle `POST /api/appointments` çağrıldığında kayıt yapılmaz ve **409 Conflict** döner:

```json
{
  "title": "Randevu çakışması",
  "status": 409,
  "detail": "Seçilen saat aralığı (10:00–10:30) Vet. Hek. Ayşe Yılmaz adlı hekimin 10:00–10:30 arasındaki başka bir randevusuyla çakışıyor.",
  "suggestedSlots": ["09:00", "09:15", "10:30", "10:45"]
}
```

## MCP Sunucusu

MCP ucu `http://localhost:5131/mcp` adresindedir (Streamable HTTP, durumsuz mod). Uç, **Uye** rolündeki bir kullanıcıya ait Bearer anahtarı ister; araçlar kullanıcı kimliğini parametre olarak almaz, anahtardan okur ve yalnızca o üyenin verisini döndürür. Araçlar REST API ve MVC ile aynı servis katmanını kullanır.

| Araç | Parametreler | Açıklama |
|------|--------------|----------|
| `hizmetleri_listele` | — | Randevu alınabilecek hizmetler (id, süre, ücret) |
| `uygun_saatler` | `hizmetId`, `tarih` (yyyy-MM-dd) | Hizmet için o gün müsait hekimler ve boş başlangıç saatleri |
| `asi_takvimi` | `hayvanAdi` | Üyenin kendi hayvanının aşı geçmişi ve sıradaki/gecikmiş dozları |
| `randevu_olustur` | `hayvanAdi`, `hizmetId`, `veterinerId`, `tarih`, `saat` (HH:mm), `notlar?`, `hayvanId?` | `Bekliyor` durumunda randevu yazar; çakışmada nedeni ve boş saat önerilerini açıklar |

### Bağlanma

1. Uygulamayı `dotnet run --project PatiVet --launch-profile http` ile başlatın, siteden bir üye hesabı oluşturup evcil hayvan ekleyin.
2. Erişim anahtarı alın ve yanıttaki `accessToken` değerini kopyalayın:

   ```bash
   curl -X POST http://localhost:5131/api/auth/token \
        -H "Content-Type: application/json" \
        -d '{"email":"uye@example.com","password":"sifreniz"}'
   ```

3. **MCP Inspector:** `npx @modelcontextprotocol/inspector` komutunu çalıştırın; taşıma türü *Streamable HTTP*, URL `http://localhost:5131/mcp`, başlık `Authorization: Bearer <accessToken>` olarak girip **Connect** deyin. *Tools* sekmesinden araçları listeleyip çağırabilirsiniz.
4. **Claude Desktop:** `claude_desktop_config.json` dosyasına ekleyin (Node.js gerekir), ardından Claude Desktop'ı yeniden başlatın:

   ```json
   {
     "mcpServers": {
       "pativet": {
         "command": "npx",
         "args": ["-y", "mcp-remote", "http://localhost:5131/mcp", "--header", "Authorization:${PATIVET_AUTH}"],
         "env": { "PATIVET_AUTH": "Bearer <accessToken>" }
       }
     }
   }
   ```

   Örnek istem: *"Pamuk'un aşı takvimini göster ve 21 Aralık için genel muayene randevusu al."*

> **TODO:** MCP Inspector'da `uygun_saatler` veya `randevu_olustur` aracının çağrıldığı ekranın görüntüsünü `docs/screenshots/10-mcp-inspector.png` olarak ekleyin ve aşağıdaki satırın yorum işaretlerini kaldırın.

<!-- ![MCP Inspector](docs/screenshots/10-mcp-inspector.png) -->

Erişim anahtarını depoya eklemeyin.

## 10 Aşamalı Geliştirme Planı

- [x] **Faz 1:** Çözüm ve MVC proje iskeleti, temel domain varlıkları (`Clinic`, `ClinicService`, `Veterinarian`, `VeterinarianService`, `VeterinarianAvailability`, `Pet`, `VaccinationRecord`, `Appointment`) ve roller/enum tanımları
- [x] **Faz 2:** EF Core `ApplicationDbContext`, ASP.NET Core Identity, ilk migration ve Seed Data (Admin, Roller, örnek veriler)
- [x] **Faz 3:** Kimlik doğrulama (Kayıt, Giriş, Çıkış, Erişim Reddedildi) ve Bootstrap 5 temel arayüz/navigasyon
- [x] **Faz 4:** Admin Paneli — Klinik ve Hizmet CRUD + istemci/sunucu doğrulaması
- [x] **Faz 5:** Admin Paneli — Veteriner Hekim, uzmanlık, hizmet eşleştirme ve müsaitlik saatleri CRUD
- [x] **Faz 6:** Üye Paneli — Evcil Hayvan CRUD (fotoğraf yükleme + sahiplik koruması) ve Aşı Kayıtları CRUD
- [x] **Faz 7:** Ortak servis katmanı ve çakışma kontrollü randevu oluşturma akışı
- [x] **Faz 8:** Randevu onay/red mekanizması (Admin & Veteriner) ve hekim muayene notları
- [x] **Faz 9:** REST API ve LINQ tabanlı raporlama uçları (DTO + HTTP durum kodları)
- [x] **Faz 10a:** Yetkilendirmeli MCP Sunucusu (`uygun_saatler`, `asi_takvimi`, `randevu_olustur`)
- [x] **Faz 10b:** Son testler ve final `README.md` raporu
