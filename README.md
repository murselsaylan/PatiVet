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
