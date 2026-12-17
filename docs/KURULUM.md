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

## MCP Sunucusuna Bağlanma

MCP ucu `http://localhost:5131/mcp` adresindedir (Streamable HTTP) ve **üye (Uye)** hesabına ait bir Bearer anahtarı ister. Admin ve veteriner hesapları bu uçta 403 alır.

1. Uygulamayı `dotnet run --project PatiVet --launch-profile http` ile başlatın ve siteden bir üye hesabı oluşturup evcil hayvan ekleyin.
2. 8 saat geçerli erişim anahtarını alın; yanıttaki `accessToken` değerini kopyalayın:

   ```bash
   curl -X POST http://localhost:5131/api/auth/token -H "Content-Type: application/json" -d '{"email":"uye@example.com","password":"sifreniz"}'
   ```

3. **MCP Inspector:** `npx @modelcontextprotocol/inspector` komutunu çalıştırın, taşıma türü olarak *Streamable HTTP* seçin, URL'yi girin ve `Authorization` başlığına `Bearer <accessToken>` yazın.
4. **Claude Desktop:** `claude_desktop_config.json` dosyasına ekleyin (Node.js gerekir):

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

| Araç | Parametreler | Açıklama |
|------|--------------|----------|
| `hizmetleri_listele` | — | Randevu alınabilecek hizmetler ve kimlikleri |
| `uygun_saatler` | `hizmetId`, `tarih` | Müsait hekimler ve boş saatler |
| `asi_takvimi` | `hayvanAdi` | Üyenin kendi hayvanının aşı geçmişi ve sıradaki dozları |
| `randevu_olustur` | `hayvanAdi`, `hizmetId`, `veterinerId`, `tarih`, `saat`, `notlar?`, `hayvanId?` | `Bekliyor` durumunda randevu; çakışmada neden ve öneriler |

Erişim anahtarını depoya eklemeyin.

## Notlar

- Veritabanı SQLite'tır (`PatiVet/pativet.db`) ve depoya eklenmez.
- Model değişikliği içeren bir güncellemeden sonra `dotnet ef database update --project PatiVet` komutunu tekrar çalıştırın.
