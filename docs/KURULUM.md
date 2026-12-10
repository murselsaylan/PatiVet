# PatiVet — Kurulum ve Çalıştırma

## Gereksinimler

- .NET SDK 9.0
- `dotnet-ef` aracı (depoda `.config/dotnet-tools.json` ile tanımlı)

## Adımlar

```bash
git clone https://github.com/murselsaylan/PatiVet.git
cd PatiVet
dotnet tool restore
dotnet ef database update --project PatiVet
dotnet run --project PatiVet
```

Uygulama ilk çalıştırıldığında roller, admin kullanıcısı ve örnek veriler (klinik, hizmetler, veteriner hekimler) otomatik olarak oluşturulur.

## Varsayılan Hesaplar

| Rol   | E-posta                     | Şifre |
|-------|-----------------------------|-------|
| Admin | G231210055@sakarya.edu.tr   | sau   |

Yeni üye (hayvan sahibi) hesabı **Kayıt Ol** sayfasından oluşturulabilir.

## Notlar

- Veritabanı SQLite'tır (`PatiVet/pativet.db`) ve depoya eklenmez.
- Model değişikliği içeren bir güncellemeden sonra `dotnet ef database update --project PatiVet` komutunu tekrar çalıştırın.
