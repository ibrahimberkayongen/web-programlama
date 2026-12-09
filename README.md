# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci No:** b231210040
- **Ad Soyad:** İbrahim Berkay Öngen
- **Ders Grubu:** 2A
- **GitHub:** https://github.com/ibrahimberkayongen/web-programlama

## İçindekiler

1. [Proje hakkında](#proje-hakkında)
2. [Kurulum ve çalıştırma](#kurulum-ve-çalıştırma)
3. [Demo hesapları](#demo-hesapları)
4. [Veri modeli (ER diyagramı)](#veri-modeli-er-diyagramı)
5. [Roller ve yetkiler](#roller-ve-yetkiler)
6. [Ekran görüntüleri](#ekran-görüntüleri)
7. [REST API](#rest-api)
8. [MCP sunucusu](#mcp-sunucusu)
9. [CSRF koruması ve SameSite](#csrf-koruması-ve-samesite)
10. [Hizmet-ciro raporu: GroupBy'ın SQL karşılığı](#hizmet-ciro-raporu-groupbyın-sql-karşılığı)
11. [Testler](#testler)
12. [Proje yapısı](#proje-yapısı)

## Proje hakkında

ASP.NET Core MVC (.NET 10) ile geliştirilmiş bir veteriner kliniği randevu ve hasta takip sistemi.

- **Klinik yönetimi:** hizmetler (süre ve ücret), uzmanlık alanları, haftalık çalışma saatleri, veteriner hekimler ve hekimlerin haftalık müsaitlik aralıkları.
- **Üyeler:** evcil hayvan kaydı (fotoğraf yükleme dahil), aşı geçmişi ve yaklaşan dozlar.
- **Randevu:** hizmet ve gün seçilir, uygun hekimler ve boş saatler listelenir (jQuery ile `/api/uygun-saatler`). Randevu *Bekliyor* durumunda açılır; hekim onaylar ya da reddeder, randevuyu muayene notuyla tamamlar; üye iptal edebilir. Çakışma, klinik saatleri ve hekim müsaitliği servis katmanında denetlenir.
- **Admin paneli:** özet kartlar, bugünün randevuları ve hizmet başına randevu/ciro raporu (`GroupBy`, jQuery ile `/api/raporlar/hizmet-ciro`).
- **REST API:** DTO'lar, ProblemDetails hataları, OpenAPI belgesi ve Scalar test arayüzü.
- **MCP sunucusu:** Uygulamanın işlevleri (hayvanlarım, aşı takvimi, uygun saatler, randevu oluşturma ve iptal) bir yapay zekâ asistanının çağırabileceği araçlar olarak `/mcp` adresinde sunulur. Kimlik doğrulama kullanıcı başına üretilen MCP anahtarıyla (Bearer) yapılır.

**Teknolojiler:** .NET 10 (SDK 10.0.401), ASP.NET Core MVC, Entity Framework Core 10 (Code First), PostgreSQL 18 (Npgsql 10.0.4), ASP.NET Core Identity, ModelContextProtocol.AspNetCore 2.4.1, Microsoft.AspNetCore.OpenApi 10 + Scalar 3.4.3, Bootstrap 5, jQuery, xUnit.

**Mimari kararlar:**

- Controller'lar `AppDbContext`'e doğrudan erişmez. Bütün iş kuralları `Services/` altındaki servislerdedir.
- Her servis metodu ilk parametre olarak `KullaniciBaglami` (kullanıcı id, Admin mi, Veteriner mi) alır ve `Sonuc`/`Sonuc<T>` döner. Böylece MVC, REST API ve MCP aynı kuralları ve aynı yetki filtrelerini kullanır.
- `Sonuc` hatası API'de ProblemDetails'e çevrilir: Bulunamadı → 404, Geçersiz → 400, Çakışma → 409, Yetkisiz → 403.
- Admin ekranları `Areas/Admin` altındadır ve `[Authorize(Roles = "Admin")]` ile korunur.

## Kurulum ve çalıştırma

Gereksinimler: .NET SDK 10.0.401 veya daha yeni bir 10.0 sürümü, PostgreSQL (18 ile denendi).

```powershell
git clone https://github.com/ibrahimberkayongen/web-programlama.git
cd web-programlama

# Bağlantı dizesi repoda tutulmaz, user-secrets'a yazılır. <şifre> yerine kendi PostgreSQL şifrenizi yazın.
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=vetklinik;Username=postgres;Password=<şifre>" --project src/VetKlinik

dotnet run --project src/VetKlinik --launch-profile http
```

Uygulama http://localhost:5075 adresinde açılır. Açılışta sırasıyla şunlar olur:

1. **Migration'lar otomatik uygulanır** (`Database.MigrateAsync`). Bu yüzden `dotnet ef database update` komutunu çalıştırmak gerekmez; veritabanı yoksa oluşturulur.
2. **Zorunlu seed** (`Data/SeedData.cs`) çalışır: roller (Admin, Veteriner, Uye), admin hesabı ve haftalık çalışma saatleri eklenir.
3. **Demo verisi** (`Data/DemoVerisi.cs`) eklenir. Bu adım yalnızca Development ortamında ve yalnızca bir kez çalışır: `@demo.local` uzantılı bir kullanıcı varsa atlanır. İçeriği:
   - 3 hekim ve müsaitlikleri, 5 hizmet
   - 3 üye ve 6 evcil hayvan, aşı kayıtları
   - Son 35 gün ile önümüzdeki 21 gün arasında her durumdan yaklaşık 40 randevu: tamamlananlar muayene notlu, ayrıca iptal edilen, reddedilen, bekleyen ve onaylanan randevular

   Amaç, sunumda panelin ve raporun dolu görünmesidir. Tarihler demo verisinin eklendiği güne göre hesaplanır. Testler ayrı bir veritabanında (`vetklinik_test`) çalışır ve demo verisini hiç kullanmaz.

OpenAPI belgesi `/openapi/v1.json`, Scalar arayüzü `/scalar` adresindedir (yalnızca Development).

> Admin parolası ödev gereği `sau` olduğu için Identity parola kuralları gevşetilmiştir: en az 3 karakter, rakam, büyük harf ya da özel karakter şartı yok. Herkese açık kayıt formu ise en az 6 karakter ister.

## Demo hesapları

Bu hesaplar yalnızca yerel geliştirme ortamı içindir.

| Rol | E-posta | Parola |
|---|---|---|
| Admin | `b231210040@sakarya.edu.tr` | `sau` |
| Veteriner | `elif@demo.local`, `murat@demo.local`, `zeynep@demo.local` | `demo123` |
| Üye | `ayse@demo.local` (Boncuk, Duman), `mehmet@demo.local` (Karamel, Fındık), `can@demo.local` (Zeytin, Limon) | `demo123` |

Herkese açık **Kayıt Ol** sayfasından açılan hesaplar her zaman *Üye* rolündedir. Veteriner hesaplarını yalnızca Admin açabilir.

## Veri modeli (ER diyagramı)

```mermaid
erDiagram
    Kullanici ||--o| Veteriner : "hekim profili"
    Kullanici ||--o{ EvcilHayvan : "sahibi"
    Kullanici ||--o{ McpAnahtari : "anahtarları"
    Veteriner }o--o{ UzmanlikAlani : "VeterinerUzmanliklari"
    Veteriner }o--o{ Hizmet : "VeterinerHizmetleri"
    Veteriner ||--o{ MusaitlikAraligi : "müsaitlik"
    Veteriner ||--o{ Randevu : "verir"
    Veteriner |o--o{ AsiKaydi : "uygular"
    EvcilHayvan ||--o{ AsiKaydi : "aşıları"
    EvcilHayvan ||--o{ Randevu : "randevuları"
    Hizmet ||--o{ Randevu : "hizmet"
    Randevu ||--o| MuayeneNotu : "muayene notu"

    Kullanici {
        string Id PK
        string Email
        string AdSoyad
        string PhoneNumber
    }
    Veteriner {
        int Id PK
        string KullaniciId FK "benzersiz"
        string Unvan
        string Biyografi
    }
    UzmanlikAlani {
        int Id PK
        string Ad "benzersiz"
    }
    Hizmet {
        int Id PK
        string Ad "benzersiz"
        string Aciklama
        int SureDakika
        decimal Ucret
        bool AktifMi
    }
    KlinikCalismaSaati {
        int Id PK
        DayOfWeek Gun "benzersiz"
        TimeOnly Acilis
        TimeOnly Kapanis
        bool KapaliMi
    }
    MusaitlikAraligi {
        int Id PK
        int VeterinerId FK
        DayOfWeek Gun
        TimeOnly Baslangic
        TimeOnly Bitis
    }
    EvcilHayvan {
        int Id PK
        string SahipId FK
        string Ad
        string Tur
        string Irk
        DateOnly DogumTarihi
        decimal Kilo
        string FotografYolu
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK "boş olabilir"
        string AsiAdi
        DateOnly YapilmaTarihi
        DateOnly SonrakiDozTarihi
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        DateTime Baslangic
        DateTime Bitis
        decimal Ucret
        string Durum
        string RedNedeni
        DateTime OlusturmaTarihi
    }
    MuayeneNotu {
        int Id PK
        int RandevuId FK "benzersiz"
        string Teshis
        string Tedavi
        string Notlar
        DateTime OlusturmaTarihi
    }
    McpAnahtari {
        int Id PK
        string KullaniciId FK
        string AnahtarHash "SHA-256, benzersiz"
        string Onek
        DateTime OlusturmaTarihi
        DateTime SonKullanim
        bool IptalMi
    }
```

Diyagramla ilgili notlar:

- **Kullanıcı:** `Kullanici`, Identity'nin `IdentityUser` sınıfından türer. Roller Identity'nin `AspNetRoles` ve `AspNetUserRoles` tablolarındadır.
- **Randevu durumu:** `Durum` alanı `Bekliyor`, `Onaylandi`, `Reddedildi`, `Tamamlandi` ya da `IptalEdildi` değerini alır ve veritabanında metin olarak saklanır.
- **Kopyalanan alanlar:** `Bitis` ve `Ucret` randevu alınırken hizmetten kopyalanır. Hizmetin fiyatı sonradan değişse bile geçmiş ciro değişmez.
- **Silme kuralları:** Randevusu olan hayvan, hekim ya da hizmet silinemez (`Restrict`); hizmet bunun yerine pasifleştirilir. Hayvan silinince aşı kayıtları da silinir (`Cascade`). Hekim silinirse aşı kaydındaki hekim alanı boşaltılır (`SetNull`).
- **Zaman:** Tüm zamanlar kliniğin yerel saatidir ve `timestamp without time zone` kolonlarında tutulur.

## Roller ve yetkiler

| | Admin | Veteriner | Üye |
|---|---|---|---|
| Hizmet, uzmanlık, çalışma saatleri | yönetir | okur | okur |
| Veteriner hesapları | açar, düzenler, siler | kendi profili ve müsaitliği | listeyi okur |
| Evcil hayvan | tümü | randevusu olan hastalarını okur | yalnızca kendi hayvanları |
| Aşı kaydı | tümü | hastaları için ekler/düzenler | kendi hayvanlarınınkini okur |
| Randevu | tümü | kendi randevularını onaylar, reddeder, tamamlar | alır, görür, iptal eder |
| Muayene notu | tümü | kendi randevularına yazar | kendi hayvanlarınınkini okur |
| Raporlar ve admin paneli | ✔ | – | – |
| MCP anahtarı | kendi anahtarları | kendi anahtarları | kendi anahtarları |

Sahiplik kuralları servislerdeki sorguların içinde uygulanır, örneğin `Where(h => baglam.AdminMi || h.SahipId == baglam.KullaniciId)`. Başkasına ait bir kayda id ile erişmeye çalışan kullanıcı 404 alır.

Kimlik doğrulama şemaları:

| Yol | Kabul edilen kimlik |
|---|---|
| MVC sayfaları | Identity cookie |
| `/api/*` | Cookie **ya da** `Authorization: Bearer <MCP anahtarı>`. Bunu bir policy scheme seçer. Giriş yoksa yönlendirme yapılmaz, 401 ProblemDetails döner |
| `/mcp` | Yalnızca `Authorization: Bearer <MCP anahtarı>`. Cookie ile 401 döner |

MCP anahtarı **MCP Anahtarlarım** sayfasında oluşturulur. Biçimi `vk_` + 32 rastgele baytın Base64Url karşılığıdır. Veritabanında yalnızca SHA-256 hash'i ve ilk 8 karakteri saklanır. Ham anahtar yalnızca bir kez gösterilir. Bir kullanıcının en fazla 5 etkin anahtarı olabilir; iptal edilen anahtar hemen geçersiz olur.

## Ekran görüntüleri

**Ana sayfa** (ziyaretçi görünümü; giriş yapan kullanıcı rolüne göre kısa yollar görür)

![Ana sayfa](ekran-goruntuleri/00-ana-sayfa.png)

| | |
|---|---|
| **Klinik bilgileri** (herkese açık) ![Klinik](ekran-goruntuleri/01-klinik.png) | **Veterinerler** (uzmanlık ve hizmete göre filtre) ![Veterinerler](ekran-goruntuleri/02-veterinerler.png) |
| **Evcil hayvan detayı ve aşı takvimi** (üye) ![Evcil hayvan](ekran-goruntuleri/03-evcil-hayvan-detay.png) | **Randevu al:** uygun hekim ve saatler jQuery ile `/api/uygun-saatler`'den gelir ![Randevu al](ekran-goruntuleri/04-randevu-al.png) |
| **Randevularım** (üye) ![Randevularım](ekran-goruntuleri/05-randevularim.png) | **Hekimin randevuları** ![Hekim](ekran-goruntuleri/06-hekim-randevulari.png) |
| **Admin paneli** ![Admin paneli](ekran-goruntuleri/07-admin-panel.png) | **Hizmet ve ciro raporu:** jQuery ile `/api/raporlar/hizmet-ciro`'dan gelir ![Rapor](ekran-goruntuleri/08-admin-rapor.png) |
| **Scalar** (OpenAPI test arayüzü, Bearer kutusu) ![Scalar](ekran-goruntuleri/09-scalar.png) | |

## REST API

Bütün uçlar DTO döndürür; JSON alan adları camelCase'tir. Hatalar [ProblemDetails](https://www.rfc-editor.org/rfc/rfc9457) biçimindedir.

| Uç | Açıklama | Yetki |
|---|---|---|
| `GET /api/veterinerler?uzmanlikId=&hizmetId=` | Filtreli hekim listesi | Herkes |
| `GET /api/veterinerler/{id}` | Hekim detayı, yoksa 404 | Herkes |
| `GET /api/hizmetler` | Aktif hizmetler | Herkes |
| `GET /api/uygun-saatler?hizmetId=&tarih=&veterinerId=` | Uygun hekimler ve saatler | Giriş yapmış kullanıcı |
| `GET /api/evcil-hayvanlar/{id}/asilar` | `{ gecmis: [...], yaklasan: [...] }` | Sahip, ilgili hekim, Admin |
| `GET /api/randevular?durum=&baslangic=&bitis=` | Rolüne göre filtrelenmiş randevular | Giriş yapmış kullanıcı |
| `GET /api/randevular/{id}` | Randevu detayı | Giriş yapmış kullanıcı (kendi kaydı) |
| `POST /api/randevular` | 201 + `Location`; hata olursa 400/404/409 | Üye, Admin |
| `POST /api/randevular/{id}/onayla` | 200; hata olursa 400/404 | Admin, Veteriner |
| `POST /api/randevular/{id}/reddet` | 200; gövde: `{ "redNedeni": "…" }` | Admin, Veteriner |
| `POST /api/randevular/{id}/iptal` | 200; hata olursa 400/404 | Üye, Admin |
| `GET /api/raporlar/hizmet-ciro?baslangic=&bitis=` | Hizmet başına randevu sayısı ve ciro | Admin |

Aşağıdaki örnekler `ayse@demo.local` hesabıyla uygulama çalışırken alınmış gerçek yanıtlardır; bazı yanıtlar kısaltılmıştır. PowerShell'de `curl` yerine `curl.exe` yazın.

**Hizmet listesi (anonim):**

```http
GET /api/hizmetler

200 OK
[{"id":4,"ad":"Aşılama","aciklama":"Karma ve kuduz aşıları","sureDakika":20,"ucret":350.00},
 {"id":5,"ad":"Diş Temizliği","aciklama":"Diş taşı temizliği ve ağız bakımı","sureDakika":60,"ucret":1200.00}, …]
```

**Uygun saatler:**

```http
GET /api/uygun-saatler?hizmetId=4&tarih=2026-12-09

200 OK
[{"veterinerId":3,"adSoyad":"Elif Kaya","unvan":"Vet. Hek.",
  "saatler":["2026-12-09T09:00:00","2026-12-09T09:15:00", …]}, …]
```

**Randevu oluşturma (Bearer):**

```powershell
'{"evcilHayvanId":5,"hizmetId":4,"veterinerId":3,"baslangic":"2026-12-09T10:30:00"}' | Set-Content randevu.json
curl.exe -X POST http://localhost:5075/api/randevular `
  -H "Authorization: Bearer vk_…" -H "Content-Type: application/json" `
  --data "@randevu.json"
```

```http
201 Created
Location: http://localhost:5075/api/randevular/52
{"id":52,"evcilHayvanId":5,"evcilHayvan":"Boncuk","veterinerId":3,"veteriner":"Elif Kaya","hizmetId":4,
 "hizmet":"Aşılama","baslangic":"2026-12-09T10:30:00","bitis":"2026-12-09T10:50:00","ucret":350.00,
 "durum":"Bekliyor","redNedeni":null,"muayeneNotu":null}
```

**Aynı istek cookie ile ve antiforgery başlığı olmadan** (gerekçesi [aşağıda](#csrf-koruması-ve-samesite)):

```http
400 Bad Request
{"type":"https://tools.ietf.org/html/rfc9110#section-15.5.1","title":"Geçersiz istek","status":400,
 "detail":"Oturum çereziyle yapılan API isteklerinde RequestVerificationToken başlığı zorunludur. Alternatif: Authorization: Bearer <MCP anahtarı>."}
```

**İptal (Bearer):** `POST /api/randevular/52/iptal` → `200 OK`, gövdede `"durum":"IptalEdildi"`.

### Scalar'da Bearer kullanımı

OpenAPI belgesine bir document transformer ile `Bearer` güvenlik şeması eklenmiştir (`Program.cs`). Kullanmak için:

1. **MCP Anahtarlarım** sayfasından bir anahtar oluşturun.
2. `/scalar` sayfasındaki **Authentication → Bearer Token** kutusuna anahtarı yapıştırın.
3. POST uçlarını **Test Request** ile deneyin. Scalar her isteğe `Authorization: Bearer …` başlığını ekler.

GET uçları anahtarsız da çalışır: tarayıcıda giriş yapılmışsa cookie kullanılır, herkese açık uçlar ise kimlik istemez.

## MCP sunucusu

Sunucu, `ModelContextProtocol.AspNetCore` paketiyle aynı uygulamanın içinde `/mcp` adresinde Streamable HTTP taşımasıyla (stateless) çalışır. Araç sınıfları `Mcp/` klasöründedir. Araçlar yalnızca `KullaniciBaglami` oluşturur, ilgili servisi çağırır ve sonucu Türkçe metne çevirir. Hata durumunda exception fırlatmazlar, servisin mesajını metin olarak döndürürler. Bu yüzden MCP, web arayüzüyle aynı yetki ve randevu kurallarına tabidir.

| Araç | Davranış | Tür |
|---|---|---|
| `evcil_hayvanlarim()` | Çağıranın hayvanları (ad, tür, ırk, yaş) | okuma |
| `uygun_saatler(hizmetId, tarih)` | Boş hekimler ve saatler; ayrıca aktif hizmetler (id + ad) | okuma |
| `asi_takvimi(hayvanAdi, hayvanId?)` | Geçmiş ve yaklaşan aşılar | okuma |
| `randevu_olustur(hayvanAdi, hizmetId, veterinerId, baslangic, hayvanId?)` | *Bekliyor* durumunda randevu açar; saat doluysa nedenini ve en yakın boş saati bildirir | yazma |
| `randevu_iptal(randevuId)` | Çağıranın kendi randevusunu iptal eder | yazma |

Hayvan adı yalnızca çağıranın kendi hayvanları içinde aranır; büyük/küçük harf duyarsızdır ve Türkçe kurallara uyar (`İ/i`). Aynı adda birden fazla hayvan varsa adaylar `hayvanId` ile listelenir ve hangisinin kastedildiği sorulur.

**Bağlanma:**

1. **MCP Anahtarlarım** sayfasında bir anahtar oluşturun.
2. MCP istemcisinde sunucu adresi olarak `http://localhost:5075/mcp` girin. Taşıma türü Streamable HTTP olmalı.
3. Başlık olarak `Authorization: Bearer vk_…` ekleyin.

Aşağıdaki JSON-RPC örnekleri gerçek çağrılardan alınmıştır. Her istek `Accept: application/json, text/event-stream` başlığı taşımalıdır; yanıt SSE biçiminde (`event: message` / `data: …`) döner.

**`initialize`:**

```json
→ {"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},
   "clientInfo":{"name":"readme-ornek","version":"1.0"}}}
← {"result":{"protocolVersion":"2025-06-18","capabilities":{"logging":{},"tools":{}},
   "serverInfo":{"name":"VetKlinik","version":"1.0.0.0"}},"id":1,"jsonrpc":"2.0"}
```

**`tools/list`** (ilk araç gösteriliyor):

```json
→ {"jsonrpc":"2.0","id":2,"method":"tools/list"}
← {"result":{"tools":[{"name":"evcil_hayvanlarim",
   "description":"Giriş yapan kullanıcının kendi evcil hayvanlarını listeler: ad, tür, ırk ve yaş.",
   "inputSchema":{"type":"object","properties":{}},"annotations":{"readOnlyHint":true}},
   {"name":"asi_takvimi", …}, {"name":"uygun_saatler", …}, {"name":"randevu_olustur", …}, {"name":"randevu_iptal", …}]},
   "id":2,"jsonrpc":"2.0"}
```

**`tools/call`:**

```json
→ {"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"evcil_hayvanlarim","arguments":{}}}
← {"result":{"content":[{"type":"text","text":"Evcil hayvanlarınız:\n- Boncuk: Kedi, Tekir, 2 yaşında\n- Duman: Kedi, British Shorthair, 4 yaşında"}]},"id":3,"jsonrpc":"2.0"}

→ {"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"name":"asi_takvimi","arguments":{"hayvanAdi":"Boncuk"}}}
← {"result":{"content":[{"type":"text","text":"Boncuk aşı takvimi\n\nYaklaşan dozlar:\n- Karma (FVRCP): 23.12.2026\n- Kuduz: 10.08.2027\n\nGeçmiş:\n- Kuduz: 10.08.2026 (sonraki doz 10.08.2027)\n- Karma (FVRCP): 23.12.2025 (sonraki doz 23.12.2026)"}]},"id":4,"jsonrpc":"2.0"}
```

Anahtar gönderilmezse ya da anahtar iptal edilmişse sunucu `401` ve ProblemDetails (`"title":"Giriş yapılmamış"`) döner.

## CSRF koruması ve SameSite

**MVC formları:** Tüm POST action'larında `[ValidateAntiForgeryToken]` var. Form tag helper'ı gizli `__RequestVerificationToken` alanını kendisi ekler.

**`/api` uçları:** Uygulamanın kendi middleware'i (`Auth/ApiAntiforgery.cs`) şu kuralı uygular:

| İstek | Antiforgery başlığı |
|---|---|
| Cookie ile gelen `POST`/`PUT`/`PATCH`/`DELETE` | **Zorunlu:** `RequestVerificationToken` başlığı. Yoksa ya da geçersizse 400 ProblemDetails döner |
| `Authorization: Bearer <MCP anahtarı>` ile gelen yazma istekleri | Gerekmez |
| `GET`/`HEAD`/`OPTIONS` istekleri | Gerekmez |

Bu kuralların gerekçeleri:

- **Cookie ile yazma isteği:** Tarayıcı oturum cookie'sini isteğe kendiliğinden ekler. Bu yüzden başka bir sitedeki form ya da script, kullanıcının adına `/api/randevular/5/iptal` gibi bir istek gönderebilir (CSRF). Antiforgery token'ı ise yalnızca bizim sayfalarımızda bulunur. Saldırgan site bu token'ı okuyamaz, dolayısıyla isteği tamamlayamaz.
- **Bearer ile yazma isteği:** Tarayıcı `Authorization` başlığını başka bir siteden gelen isteğe kendiliğinden eklemez. Anahtarı bilmeyen bir saldırgan bu isteği yapamaz, bu yüzden CSRF riski yoktur. MCP istemcileri, Scalar ve betikler bu yolu kullanır.
- **GET istekleri:** GET istekleri veri değiştirmez. CORS açık olmadığından başka bir site bu isteklerin yanıtını da okuyamaz.

**SameSite:** Identity cookie'si şu şekilde gelir: `Set-Cookie: .AspNetCore.Identity.Application=…; path=/; samesite=lax; httponly`.

- **`Lax` davranışı:** Tarayıcı bu cookie'yi başka bir siteden gelen `POST`, `fetch` ya da iframe isteklerine eklemez. Yalnızca üst düzey `GET` gezinmelerinde (bir bağlantıya tıklama gibi) gönderir. Bu, CSRF'e karşı ikinci bir savunma katmanıdır.
- **Tek başına yeterli değil:** SameSite eski tarayıcılarda desteklenmeyebilir. Ayrıca aynı site sayılan alt alan adlarından gelen saldırıları engellemez. Bu nedenle token denetimi asıl korumadır, SameSite ise ek katmandır.
- **`HttpOnly`:** Bu bayrak sayesinde cookie JavaScript'ten okunamaz; bir XSS açığı olsa bile oturum çalınamaz.

## Hizmet-ciro raporu: GroupBy'ın SQL karşılığı

Spec'teki rapor tanımı:

- Sayıma yalnızca *Onaylandı* ve *Tamamlandı* durumundaki randevular girer.
- Ciro, *Tamamlandı* randevuların `Ucret` toplamıdır.

`Services/RaporService.cs` bu tanımı tek bir LINQ sorgusuyla hesaplar:

```csharp
var satirlar = await db.Randevular.AsNoTracking()
    .Where(r => r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi)
    .Where(r => alt == null || r.Baslangic >= alt)
    .Where(r => ust == null || r.Baslangic < ust)
    .GroupBy(r => new { r.HizmetId, r.Hizmet.Ad })
    .Select(g => new HizmetCiroSatiri(
        g.Key.HizmetId,
        g.Key.Ad,
        g.Count(),
        g.Count(r => r.Durum == RandevuDurumu.Onaylandi),
        g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
        g.Sum(r => r.Durum == RandevuDurumu.Tamamlandi ? r.Ucret : 0m)))
    .ToListAsync();
```

EF Core bu sorguyu PostgreSQL'e tek bir `GROUP BY` sorgusu olarak çevirir. Aşağıdaki SQL, uygulama logundan alınmıştır:

```sql
SELECT r."HizmetId", h."Ad", count(*)::int,
       count(*) FILTER (WHERE r."Durum" = 'Onaylandi')::int,
       count(*) FILTER (WHERE r."Durum" = 'Tamamlandi')::int,
       COALESCE(sum(CASE
           WHEN r."Durum" = 'Tamamlandi' THEN r."Ucret"
           ELSE 0.0
       END), 0.0)
FROM "Randevular" AS r
INNER JOIN "Hizmetler" AS h ON r."HizmetId" = h."Id"
WHERE r."Durum" IN ('Onaylandi', 'Tamamlandi') AND r."Baslangic" >= @alt AND r."Baslangic" < @ust
GROUP BY r."HizmetId", h."Ad"
```

LINQ ifadeleri SQL'e şöyle çevrilir:

| LINQ | SQL | Açıklama |
|---|---|---|
| `g.Count(koşul)` | `count(*) FILTER (WHERE …)` | PostgreSQL'in koşullu toplama söz dizimi |
| `g.Sum(koşul ? Ucret : 0)` | `sum(CASE WHEN … THEN … ELSE 0 END)` | Koşullu toplam |
| — | `COALESCE(…, 0.0)` | Grupta hiç satır yoksa `sum` NULL döner; `COALESCE` bunu 0'a çevirir |

Gruplama, sayma ve toplama veritabanında yapılır. Belleğe randevu satırları değil, yalnızca hizmet başına birer özet satır gelir. Sıralama (ciro azalan, ad artan) bu küçük sonuç listesi üzerinde yapılır.

Admin panelindeki "Bu ayın cirosu" kartı da aynı metodu ayın ilk ve son günüyle çağırır. Böylece panel ve rapor her zaman aynı sonucu verir.

## Testler

```powershell
dotnet test --disable-build-servers
```

Testler xUnit ile yazıldı; toplam **62** test var. Gerçek PostgreSQL üzerinde, ayrı bir `vetklinik_test` veritabanında çalışırlar:

- Bağlantı dizesi user-secrets'tan okunur; yalnızca veritabanı adı değiştirilir.
- Veritabanı her test oturumunun başında silinip migration'larla yeniden kurulur.

Kapsanan konular:

- **Randevu oluşturma:**
  - geçmiş saat, kapalı gün, klinik saatleri ve hekim müsaitliği
  - pasif hizmet ve hekimin vermediği hizmet
  - çakışma ve en yakın boş saat önerisi; bitişik randevular çakışma sayılmaz
  - aynı hayvanın başka hekimle çakışan randevusu
  - aynı saate eş zamanlı gelen iki istekten yalnızca birinin başarılı olması
  - bitiş saati ve ücretin hizmetten kopyalanması
- **Durum geçişleri:** onay, red, iptal ve tamamlama, rol ve sahiplik kontrolleri
- **Uygun saatler** hesaplaması (15 dakikalık adımlar, dolu ve geçmiş saatler)
- **Sahiplik filtreleri**, rol bazlı listeleme ve silme kısıtları (randevusu olan kayıt silinemez)
- **MCP anahtarı:** oluşturma, hash'leme, 5 anahtar sınırı, iptal
- **Hizmet-ciro raporu ve panel özeti**

## Proje yapısı

```text
src/VetKlinik/
  Areas/Admin/        Admin paneli, rapor sayfası, hizmet/uzmanlık/çalışma saati/veteriner yönetimi
  Auth/               KullaniciBaglami, roller, MCP anahtarı şeması, API antiforgery middleware'i
  Controllers/        MVC controller'ları
  Controllers/Api/    REST API controller'ları ve Sonuc → ProblemDetails çevirisi
  Data/               AppDbContext, migration'lar, SeedData, DemoVerisi
  Dtos/               API çıktıları
  Mcp/                MCP araçları
  Models/             Entity sınıfları
  Services/           İş kuralları (tüm katmanların ortak kullandığı servisler)
  ViewModels/, Views/ MVC görünümleri
  wwwroot/js/         randevu-al.js ve hizmet-ciro.js (jQuery), Türkçe doğrulama düzeltmesi
tests/VetKlinik.Tests/  xUnit testleri
ekran-goruntuleri/      README görselleri
```
