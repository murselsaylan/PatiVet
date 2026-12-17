# PatiVet — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası:** G231210055
- **Adı Soyadı:** Mürsel Saylan
- **Ders Grubu:** 2-A
- **GitHub Bağlantısı:** https://github.com/murselsaylan/PatiVet

---

## Proje Hakkında

**PatiVet**, 2026-2027 Güz Dönemi Web Programlama dersi kapsamında **ASP.NET Core MVC** kullanılarak geliştirilen bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir.

Uygulama; veteriner kliniğinin sunduğu hizmetleri, veteriner hekimlerin uzmanlık alanları ve müsaitlik saatlerini, evcil hayvanların muayene ve aşı geçmişlerini, hayvan sahiplerinin randevu süreçlerini yönetmeyi amaçlar. Ayrıca sistem, iş kurallarını dış dünyaya açan bir **REST API** ve yapay zekâ asistanlarının doğrudan sorgu ve işlem yapabilmesini sağlayan bir **MCP (Model Context Protocol)** sunucusu barındıracaktır.

## Planlanan Temel Özellikler

- **Klinik ve Hizmet Yönetimi:** Klinik çalışma saatleri, hizmet türleri (muayene, aşı, kısırlaştırma, diş temizliği, bakım vb.), hizmet süreleri ve ücret tanımlamaları.
- **Veteriner Hekim Yönetimi:** Hekim profilleri, uzmanlık alanları, verebildiği hizmetler ve müsaitlik saatleri.
- **Hayvan Sahibi & Evcil Hayvan Takibi:** Evcil hayvan profilleri (tür, ırk, doğum tarihi, kilo, fotoğraf), aşı kayıtları (yapılan ve yaklaşan dozlar) ve hekim muayene notları.
- **Randevu Sistemi:** Hizmet süresi ve hekim müsaitliğine göre çakışma kontrollü randevu oluşturma, onay/red mekanizması (`Bekliyor`, `Onaylandı`, `Reddedildi`, `Tamamlandı`).
- **Rol Bazlı Yetkilendirme:** Admin, Veteriner ve Üye (Hayvan Sahibi) rolleri ile güvenli erişim ve veri izolasyonu.
- **REST API & Raporlama:** LINQ sorgularıyla filtreleme yapan, DTO döndüren ve uygun HTTP durum kodlarını kullanan raporlama/sorgulama uçları.
- **MCP Sunucusu:** `ModelContextProtocol.AspNetCore` ile en az 3 araç (ör. uygun saatleri listeleme, aşı takvimi sorgulama, randevu oluşturma) üzerinden yapay zekâ asistanı entegrasyonu.

## Kullanılacak Teknolojiler

- ASP.NET Core MVC (.NET 10 LTS), C#
- Entity Framework Core (Code First, Migration) & LINQ
- ASP.NET Core Identity
- SQL Server / SQLite
- ModelContextProtocol.AspNetCore (MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

## Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    Clinic ||--o{ ClinicService : "sunar"
    Clinic ||--o{ Veterinarian : "istihdam eder"
    Veterinarian ||--o{ VeterinarianService : "verir"
    ClinicService ||--o{ VeterinarianService : "atanır"
    Veterinarian ||--o{ VeterinarianAvailability : "müsaitlik"
    Pet ||--o{ VaccinationRecord : "aşı geçmişi"
    Veterinarian ||--o{ VaccinationRecord : "uygular"
    Pet ||--o{ Appointment : "randevu alır"
    Veterinarian ||--o{ Appointment : "muayene eder"
    ClinicService ||--o{ Appointment : "kapsar"
```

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
- [ ] **Faz 10b:** Son testler ve final `README.md` raporu

