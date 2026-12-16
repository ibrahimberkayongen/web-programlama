# Öngen Veteriner Kliniği — Randevu ve Hasta Takip Sistemi

- **Öğrenci No:** b231210040
- **Ad Soyad:** İbrahim Berkay Öngen
- **Ders Grubu:** 2A
- **GitHub:** https://github.com/ibrahimberkayongen/web-programlama

## Proje hakkında

Web Programlama dersi için ASP.NET Core MVC (.NET 10) ile yaptığım bir veteriner kliniği uygulaması. Klinik hayali: Serdivan'da "Öngen Veteriner Kliniği" (ad `appsettings.json` içindeki `Klinik:Ad` ayarından geliyor). Kısaca neler var:

- Klinik tarafı: hizmetler (süre ve ücretiyle), uzmanlık alanları, haftalık çalışma saatleri, veterinerler ve her veterinerin hangi gün hangi saatlerde müsait olduğu.
- Üyeler evcil hayvanlarını kaydedebiliyor (fotoğraf da yüklenebiliyor), aşı geçmişini ve yaklaşan dozları görebiliyor.
- Randevu: hizmet ve gün seçiliyor, o gün boş olan hekimler ve saatler jQuery ile `/api/uygun-saatler`'den geliyor. Saat seçilince altta hayvan, hizmet, hekim, saat ve ücret özeti çıkıyor, randevu "Randevuyu onayla" ile gönderiliyor. Randevu önce *Bekliyor* durumunda açılıyor, hekim onaylıyor ya da reddediyor, muayeneden sonra notla tamamlıyor. Üye de isterse iptal edebiliyor. Onay bekleyen bir randevunun günü ve saati detay sayfasındaki "Tarihi değiştir" ile değiştirilebiliyor (aynı hizmeti veren başka bir hekime de geçilebiliyor). Bunu yaparken oluşturmadaki kontrollerin aynısı çalışıyor; tek fark, randevunun kendi eski saati çakışma hesabına katılmıyor. Çakışma, klinik saatleri ve hekim müsaitliği kontrolleri servis katmanında.
- Admin paneli: ilgili sayfaya götüren özet kartları, bugünün randevuları, hızlı işlemler ve hizmet başına randevu/ciro raporu (`GroupBy`, jQuery ile `/api/raporlar/hizmet-ciro`; hızlı dönem düğmeleri, özet kutuları ve çubuk grafik).
- REST API (DTO'lar, ProblemDetails hataları, OpenAPI + Scalar).
- MCP sunucusu: hayvanlarım, aşı takvimi, uygun saatler, randevu oluşturma ve iptal işlemlerini bir yapay zekâ asistanı `/mcp` üzerinden araç olarak çağırabiliyor. Giriş kullanıcıya özel MCP anahtarıyla (Bearer) yapılıyor.

Kullandıklarım: .NET 10 (SDK 10.0.401), ASP.NET Core MVC, EF Core 10 (Code First), PostgreSQL 18 (Npgsql 10.0.4), ASP.NET Core Identity, ModelContextProtocol.AspNetCore 2.4.1, Microsoft.AspNetCore.OpenApi 10 + Scalar 3.4.3, Bootstrap 5, jQuery. Yazı tipi Plus Jakarta Sans (Google Fonts).

Birkaç tasarım kararı:

- Controller'lar `AppDbContext`'e doğrudan erişmiyor, iş kuralları `Services/` altındaki servislerde. MVC, REST API ve MCP aynı servisleri çağırdığı için kurallar tek yerde duruyor.
- Servis metotları ilk parametre olarak `KullaniciBaglami` (kullanıcı id, Admin mi, Veteriner mi) alıyor ve `Sonuc`/`Sonuc<T>` döndürüyor. API tarafında bu sonuç ProblemDetails'e çevriliyor: Bulunamadı → 404, Geçersiz → 400, Çakışma → 409, Yetkisiz → 403.
- Admin ekranları `Areas/Admin` altında, `[Authorize(Roles = "Admin")]` ile korunuyor.
- Arayüzde Bootstrap'ın hazır görünümünü kullanmak istemedim. `wwwroot/css/site.css` içinde Bootstrap değişkenlerini kendi renklerimle ezdim: ana renk adaçayı yeşili, zemin kırık beyaz, terakota sadece ana eylem düğmelerinde ("Randevu al", "Randevuyu onayla"). Terakotanın tonunu beyaz yazıyla okunabilir kontrastta (4.5:1 üstü) seçtim. Paneller hafif gölgeli, köşeler 12px (düğme ve kutularda 8px); fiyat, saat ve tarihlerde rakamlar hizalı dursun diye `tabular-nums` kullanıyorum. Yazı tipi Google Fonts'tan Plus Jakarta Sans, internet yoksa Segoe UI'a düşüyor.
- Emoji ya da ikon fontu yok: tüm ikonlar tek bir SVG dosyasında (`wwwroot/img/ikonlar.svg`) `<symbol>` olarak duruyor. Görünümlerde `@Ikon.Svg("takvim")` diye çağırıyorum (`Gorunum/Ikon.cs`), JavaScript de aynı `<svg><use>` işaretlemesini üretiyor. Logo da bu dosyadaki pati ikonu.
- Tekrar eden parçalar partial view: hizmet kartı (`_HizmetKarti`: süre rozeti, fiyat, "Randevu al" kısayolu) ana sayfada, Klinik sayfasında ve hekim detayında; hekim kartı (`_HekimKarti`: baş harfli avatar, uzmanlık etiketleri) ana sayfada ve Veterinerler listesinde kullanılıyor. Ücretler her yerde aynı biçimde (`₺350,00`) yazılıyor.
- Ana sayfa bir tanıtım başlığı, illüstrasyon üstünde çalışma saati/telefon/adres kartı, hizmet kartları ve hekim kartlarıyla açılıyor. Üst menüde giriş yapan kullanıcı için bir profil menüsü var (Profilim, MCP Anahtarlarım, Admin Paneli, Çıkış); altta üç sütunlu bir footer.
- Randevu alırken saatler sabah ve öğleden sonra diye ayrılıyor; saat düğmesi önce saati seçiyor, randevu ancak alttaki özet çubuğunda "Randevuyu onayla" ile gönderiliyor. JavaScript kapalıysa her saat düğmesi kendi formunu doğrudan gönderiyor, yani sayfa JS olmadan da çalışıyor.
- Randevu listesinde her satırda "Detay" düğmesi var. Veteriner kendi randevularını gördüğü için ona "Veteriner" sütunu gösterilmiyor; onay bekleyen satırlar vurgulanıyor ve "İncele / işlem yap" düğmesi çıkıyor. Evcil hayvan detayında fotoğraf yoksa türe göre (kedi/köpek/diğer) ikon ve doğum tarihinden hesaplanan yaş gösteriliyor.
- Admin ekranlarının kendi düzeni (`Areas/Admin/Views/Shared/_AdminLayout.cshtml`) var: sol tarafta ikonlu, sabit bir yönetim menüsü (aktif sayfa vurgulu), mobilde üste geçen yatay menü.

## Kurulum ve çalıştırma

.NET SDK 10.0.401 (ya da daha yeni bir 10.0) ve PostgreSQL gerekiyor. Ben PostgreSQL 18 ile denedim.

```powershell
git clone https://github.com/ibrahimberkayongen/web-programlama.git
cd web-programlama

# Bağlantı dizesini repoya koymadım, user-secrets'ta duruyor. <şifre> yerine kendi PostgreSQL şifrenizi yazın.
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=vetklinik;Username=postgres;Password=<şifre>" --project src/VetKlinik

dotnet run --project src/VetKlinik --launch-profile http
```

Uygulama http://localhost:5075 adresinde açılıyor. Açılırken:

1. Migration'lar kendiliğinden uygulanıyor (`Database.MigrateAsync`), yani `dotnet ef database update` çalıştırmaya gerek yok. Veritabanı yoksa oluşturuluyor.
2. `Data/SeedData.cs` rolleri (Admin, Veteriner, Uye), admin hesabını ve çalışma saatlerini ekliyor.
3. `Data/DemoVerisi.cs` demo verisini ekliyor. Bu sadece Development ortamında ve bir kere çalışıyor (`@demo.local` uzantılı kullanıcı varsa atlıyor). İçinde 3 hekim ve müsaitlikleri, 5 hizmet, 3 üye, 6 evcil hayvan, aşı kayıtları ve son 35 gün ile önümüzdeki 21 gün arasına dağılmış yaklaşık 40 randevu var. Randevuların her durumdan olmasına dikkat ettim ki sunumda panel ve rapor boş görünmesin. Tarihler verinin eklendiği güne göre hesaplanıyor.

OpenAPI belgesi `/openapi/v1.json`, Scalar arayüzü `/scalar` adresinde (sadece Development'ta açık).

> Not: Admin şifresi ödevde `sau` olarak istendiği için Identity'nin şifre kurallarını gevşettim (en az 3 karakter, rakam/büyük harf/özel karakter şartı yok). Herkese açık kayıt formunda ise en az 6 karakter isteniyor.

## Demo hesapları

Bunlar sadece yerelde denemek için.

| Rol | Ad | Ayrıntı | E-posta | Şifre |
|---|---|---|---|---|
| Admin | Yönetici | tüm yetkiler | `b231210040@sakarya.edu.tr` | `sau` |
| Veteriner | Elif Kaya | Dahiliye | `elif@demo.local` | `demo123` |
| Veteriner | Murat Demir | Cerrahi | `murat@demo.local` | `demo123` |
| Veteriner | Zeynep Aydın | Dermatoloji | `zeynep@demo.local` | `demo123` |
| Üye | Ayşe Yılmaz | Boncuk, Duman | `ayse@demo.local` | `demo123` |
| Üye | Mehmet Şahin | Karamel, Fındık | `mehmet@demo.local` | `demo123` |
| Üye | Can Öztürk | Zeytin, Limon | `can@demo.local` | `demo123` |

Admin hesabı `appsettings.json` içindeki `Admin:Email` / `Admin:Sifre` ayarlarından, uygulama her açıldığında oluşturuluyor. Veteriner ve üye hesapları `Data/DemoVerisi.cs`'ten geliyor; bunlar yalnızca Development ortamında ve veritabanında `@demo.local` uzantılı kullanıcı yoksa ekleniyor.

Kayıt Ol sayfasından açılan hesaplar hep *Üye* oluyor. Veteriner hesabını sadece Admin açabiliyor. Yetki kontrolünü denemek için `ayse@demo.local` ile girip adres çubuğunda Mehmet'in hayvanının ya da randevusunun id'sini açmak yeterli: 404 dönüyor.

## Veri modeli (ER diyagramı)

Diyagramda tablolar veritabanındaki adlarıyla ve PostgreSQL tipleriyle gösteriliyor, yani Valentina Studio'da (ya da pgAdmin'de) görünenle aynı. Çoka çok ilişkiler EF Core'un oluşturduğu ara tablolarla (`VeterinerUzmanliklari`, `VeterinerHizmetleri`) çizildi.

```mermaid
erDiagram
    AspNetUsers ||--o{ AspNetUserRoles : "rolleri"
    AspNetRoles ||--o{ AspNetUserRoles : "kullanıcıları"
    AspNetUsers ||--o| Veterinerler : "hekim profili"
    AspNetUsers ||--o{ EvcilHayvanlar : "sahibi"
    AspNetUsers ||--o{ McpAnahtarlari : "anahtarları"
    Veterinerler ||--o{ VeterinerUzmanliklari : ""
    UzmanlikAlanlari ||--o{ VeterinerUzmanliklari : ""
    Veterinerler ||--o{ VeterinerHizmetleri : ""
    Hizmetler ||--o{ VeterinerHizmetleri : ""
    Veterinerler ||--o{ MusaitlikAraliklari : "müsaitlik"
    Veterinerler ||--o{ Randevular : "verir"
    Veterinerler |o--o{ AsiKayitlari : "uygular"
    EvcilHayvanlar ||--o{ AsiKayitlari : "aşıları"
    EvcilHayvanlar ||--o{ Randevular : "randevuları"
    Hizmetler ||--o{ Randevular : "hizmet"
    Randevular ||--o| MuayeneNotlari : "muayene notu"

    AspNetUsers {
        text Id PK
        varchar(256) Email
        varchar(256) UserName UK
        varchar(100) AdSoyad
        text PhoneNumber
        text PasswordHash
    }
    AspNetRoles {
        text Id PK
        varchar(256) Name
        varchar(256) NormalizedName UK
    }
    AspNetUserRoles {
        text UserId PK, FK
        text RoleId PK, FK
    }
    Veterinerler {
        integer Id PK
        text KullaniciId FK, UK
        varchar(50) Unvan
        varchar(1000) Biyografi
    }
    UzmanlikAlanlari {
        integer Id PK
        varchar(100) Ad UK
    }
    VeterinerUzmanliklari {
        integer UzmanliklarId PK, FK
        integer VeterinerlerId PK, FK
    }
    Hizmetler {
        integer Id PK
        varchar(100) Ad UK
        varchar(500) Aciklama
        integer SureDakika
        numeric Ucret "10,2"
        boolean AktifMi
    }
    VeterinerHizmetleri {
        integer HizmetlerId PK, FK
        integer VeterinerlerId PK, FK
    }
    KlinikCalismaSaatleri {
        integer Id PK
        integer Gun UK "0 = Pazar"
        time Acilis
        time Kapanis
        boolean KapaliMi
    }
    MusaitlikAraliklari {
        integer Id PK
        integer VeterinerId FK
        integer Gun
        time Baslangic
        time Bitis
    }
    EvcilHayvanlar {
        integer Id PK
        text SahipId FK
        varchar(50) Ad
        varchar(30) Tur
        varchar(50) Irk
        date DogumTarihi
        numeric Kilo "6,2"
        varchar(200) FotografYolu
    }
    AsiKayitlari {
        integer Id PK
        integer EvcilHayvanId FK
        integer VeterinerId FK "boş olabilir"
        varchar(100) AsiAdi
        date YapilmaTarihi
        date SonrakiDozTarihi
    }
    Randevular {
        integer Id PK
        integer EvcilHayvanId FK
        integer VeterinerId FK
        integer HizmetId FK
        timestamp Baslangic
        timestamp Bitis
        numeric Ucret "10,2"
        varchar(20) Durum
        varchar(300) RedNedeni
        timestamp OlusturmaTarihi
    }
    MuayeneNotlari {
        integer Id PK
        integer RandevuId FK, UK
        varchar(500) Teshis
        varchar(1000) Tedavi
        varchar(2000) Notlar
        timestamp OlusturmaTarihi
    }
    McpAnahtarlari {
        integer Id PK
        text KullaniciId FK
        varchar(64) AnahtarHash UK "SHA-256"
        varchar(12) Onek
        timestamp OlusturmaTarihi
        timestamp SonKullanim
        boolean IptalMi
    }
```

Diyagramda görünmeyen birkaç şey:

- `AspNetUsers` tablosu koddaki `Kullanici` sınıfı; Identity'nin `IdentityUser` sınıfından türüyor. Diyagramda bu tablonun sadece işime yarayan kolonları var. Identity'nin eklediği diğer kolonlar (`SecurityStamp`, `LockoutEnd`, `NormalizedEmail` vb.), kullanmadığım `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens`, `AspNetRoleClaims` tabloları ve EF'in `__EFMigrationsHistory` tablosu Valentina'da görünüyor ama diyagrama koymadım.
- Koddaki sınıf adları tekil (`Randevu`, `Hizmet`), tablo adları çoğul (`Randevular`, `Hizmetler`). Tablo adları `AppDbContext`'teki `DbSet` adlarından geliyor.
- Randevunun `Durum` alanı `Bekliyor`, `Onaylandi`, `Reddedildi`, `Tamamlandi` veya `IptalEdildi` olabiliyor, veritabanında metin olarak tutuluyor.
- `Bitis` ve `Ucret` randevu alınırken hizmetten kopyalanıyor. Böylece hizmetin fiyatı sonradan değişse de eski ciro bozulmuyor.
- Randevusu olan hayvan, hekim ya da hizmet silinemiyor (`Restrict`). Hizmet silinmek yerine pasif yapılıyor. Hayvan silinince aşı kayıtları da gidiyor (`Cascade`), hekim silinirse aşı kaydındaki hekim alanı boşalıyor (`SetNull`).
- Bütün saatler kliniğin yerel saati, `timestamp without time zone` kolonlarında.

## Roller ve yetkiler

| | Admin | Veteriner | Üye |
|---|---|---|---|
| Hizmet, uzmanlık, çalışma saatleri | yönetir | okur | okur |
| Veteriner hesapları | açar, düzenler, siler | kendi profili ve müsaitliği | listeyi okur |
| Evcil hayvan | hepsi | randevusu olan hastaları | sadece kendi hayvanları |
| Aşı kaydı | hepsi | hastalarına ekler/düzenler | kendi hayvanlarınınkini okur |
| Randevu | hepsi | kendi randevularını onaylar, reddeder, tamamlar | alır, görür, tarihini değiştirir, iptal eder |
| Muayene notu | hepsi | kendi randevularına yazar | kendi hayvanlarınınkini okur |
| Raporlar ve admin paneli | ✔ | – | – |
| MCP anahtarı | kendi anahtarları | kendi anahtarları | kendi anahtarları |

Sahiplik kontrolünü servislerdeki sorgunun içinde yapıyorum, mesela `Where(h => baglam.AdminMi || h.SahipId == baglam.KullaniciId)`. Başkasının kaydını id ile açmaya çalışan kullanıcı 404 alıyor.

Kimlik doğrulama yola göre değişiyor: MVC sayfaları Identity cookie'si ile çalışıyor. `/api/*` uçları cookie ya da `Authorization: Bearer <MCP anahtarı>` kabul ediyor; hangisinin kullanılacağına bir policy scheme karar veriyor ve giriş yoksa yönlendirme yerine 401 ProblemDetails dönüyor. `/mcp` ise sadece Bearer kabul ediyor, cookie ile gelince 401 veriyor.

MCP anahtarı MCP Anahtarlarım sayfasından oluşturuluyor. Anahtar `vk_` + 32 rastgele baytın Base64Url hali. Veritabanına sadece SHA-256 hash'ini ve ilk 8 karakterini kaydediyorum, ham anahtar kullanıcıya bir kez gösteriliyor. Bir kullanıcının en fazla 5 aktif anahtarı olabiliyor, iptal edilen anahtar hemen geçersiz oluyor.

## Ekran görüntüleri

Ana sayfa (ziyaretçi olarak; giriş yapınca rolüne göre farklı butonlar çıkıyor):

![Ana sayfa](ekran-goruntuleri/00-ana-sayfa.png)

| | |
|---|---|
| Klinik bilgileri ![Klinik](ekran-goruntuleri/01-klinik.png) | Veterinerler, uzmanlık ve hizmete göre filtreli ![Veterinerler](ekran-goruntuleri/02-veterinerler.png) |
| Evcil hayvan detayı ve aşılar (üye) ![Evcil hayvan](ekran-goruntuleri/03-evcil-hayvan-detay.png) | Randevu al: saatler jQuery ile `/api/uygun-saatler`'den geliyor, seçilen saatin özeti altta ![Randevu al](ekran-goruntuleri/04-randevu-al.png) |
| Randevularım (üye) ![Randevularım](ekran-goruntuleri/05-randevularim.png) | Hekimin randevuları: bekleyenler vurgulu, "İncele / işlem yap" düğmesiyle ![Hekim](ekran-goruntuleri/06-hekim-randevulari.png) |
| Admin paneli: tıklanabilir özet kartları ve hızlı işlemler ![Admin paneli](ekran-goruntuleri/07-admin-panel.png) | Hizmet ve ciro raporu, jQuery ile `/api/raporlar/hizmet-ciro`'dan; hızlı dönem, özet kutuları, çubuk grafik ![Rapor](ekran-goruntuleri/08-admin-rapor.png) |
| Scalar (Bearer kutusuyla) ![Scalar](ekran-goruntuleri/09-scalar.png) | MCP Inspector: `tools/list` ve `asi_takvimi` çağrısı ![MCP Inspector](ekran-goruntuleri/10-mcp-inspector.png) |

## REST API

Uçların hepsi DTO döndürüyor, JSON alan adları camelCase. Hatalar [ProblemDetails](https://www.rfc-editor.org/rfc/rfc9457) biçiminde.

| Uç | Ne yapıyor | Kim kullanabilir |
|---|---|---|
| `GET /api/veterinerler?uzmanlikId=&hizmetId=` | Filtreli hekim listesi | Herkes |
| `GET /api/veterinerler/{id}` | Hekim detayı, yoksa 404 | Herkes |
| `GET /api/hizmetler` | Aktif hizmetler | Herkes |
| `GET /api/uygun-saatler?hizmetId=&tarih=&veterinerId=` | Uygun hekimler ve saatler | Giriş yapmış kullanıcı |
| `GET /api/evcil-hayvanlar/{id}/asilar` | `{ gecmis: [...], yaklasan: [...] }` | Sahibi, ilgili hekim, Admin |
| `GET /api/randevular?durum=&baslangic=&bitis=` | Role göre filtrelenmiş randevular | Giriş yapmış kullanıcı |
| `GET /api/randevular/{id}` | Randevu detayı | Giriş yapmış kullanıcı (kendi kaydı) |
| `POST /api/randevular` | 201 + `Location`; hata varsa 400/404/409 | Üye, Admin |
| `POST /api/randevular/{id}/onayla` | 200; hata varsa 400/404 | Admin, Veteriner |
| `POST /api/randevular/{id}/reddet` | 200; gövde: `{ "redNedeni": "…" }` | Admin, Veteriner |
| `POST /api/randevular/{id}/iptal` | 200; hata varsa 400/404 | Üye, Admin |
| `GET /api/raporlar/hizmet-ciro?baslangic=&bitis=` | Hizmet başına randevu sayısı ve ciro | Admin |

Aşağıdaki örnekleri uygulama çalışırken `ayse@demo.local` hesabıyla aldım, bazılarını kısalttım. PowerShell'de `curl` yerine `curl.exe` yazmak gerekiyor.

Hizmet listesi (giriş yapmadan):

```http
GET /api/hizmetler

200 OK
[{"id":4,"ad":"Aşılama","aciklama":"Karma ve kuduz aşıları","sureDakika":20,"ucret":350.00},
 {"id":5,"ad":"Diş Temizliği","aciklama":"Diş taşı temizliği ve ağız bakımı","sureDakika":60,"ucret":1200.00}, …]
```

Uygun saatler:

```http
GET /api/uygun-saatler?hizmetId=4&tarih=2026-12-09

200 OK
[{"veterinerId":3,"adSoyad":"Elif Kaya","unvan":"Vet. Hek.",
  "saatler":["2026-12-09T09:00:00","2026-12-09T09:15:00", …]}, …]
```

Randevu oluşturma (Bearer ile):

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

Aynı istek cookie ile ama antiforgery başlığı olmadan gönderilirse reddediliyor (neden böyle yaptığımı [CSRF kısmında](#csrf-koruması-ve-samesite) yazdım):

```http
400 Bad Request
{"type":"https://tools.ietf.org/html/rfc9110#section-15.5.1","title":"Geçersiz istek","status":400,
 "detail":"Oturum çereziyle yapılan API isteklerinde RequestVerificationToken başlığı zorunludur. Alternatif: Authorization: Bearer <MCP anahtarı>."}
```

İptal (Bearer ile): `POST /api/randevular/52/iptal` → `200 OK`, gövdede `"durum":"IptalEdildi"`.

### Scalar'da Bearer kullanımı

OpenAPI belgesine `Program.cs` içinde bir document transformer ile `Bearer` güvenlik şeması ekledim. Denemek için MCP Anahtarlarım sayfasından bir anahtar oluşturup `/scalar` sayfasındaki Authentication → Bearer Token kutusuna yapıştırmak yeterli. Sonra POST uçları Test Request ile denenebiliyor, Scalar her isteğe `Authorization: Bearer …` ekliyor. GET uçları anahtarsız da çalışıyor (tarayıcıda giriş yapılmışsa cookie kullanılıyor, herkese açık uçlar zaten kimlik istemiyor).

## MCP sunucusu

MCP sunucusu `ModelContextProtocol.AspNetCore` paketiyle aynı uygulamanın içinde, `/mcp` adresinde Streamable HTTP (stateless) olarak çalışıyor. Araç sınıfları `Mcp/` klasöründe. Araçlar kendi başına iş yapmıyor: `KullaniciBaglami` oluşturup ilgili servisi çağırıyor ve sonucu Türkçe metne çeviriyor. Hata olunca exception atmak yerine servisin mesajını metin olarak döndürüyor. Bu sayede MCP de web arayüzüyle aynı yetki ve randevu kurallarına tabi.

| Araç | Ne yapıyor | Tür |
|---|---|---|
| `evcil_hayvanlarim()` | Çağıranın hayvanları (ad, tür, ırk, yaş) | okuma |
| `uygun_saatler(hizmetId, tarih)` | Boş hekimler ve saatler, yanında aktif hizmetler (id + ad) | okuma |
| `asi_takvimi(hayvanAdi, hayvanId?)` | Geçmiş ve yaklaşan aşılar | okuma |
| `randevu_olustur(hayvanAdi, hizmetId, veterinerId, baslangic, hayvanId?)` | *Bekliyor* durumunda randevu açar; saat doluysa nedenini ve en yakın boş saati söyler | yazma |
| `randevu_iptal(randevuId)` | Çağıranın kendi randevusunu iptal eder | yazma |

Hayvan adı sadece çağıranın kendi hayvanları içinde aranıyor, büyük/küçük harfe bakmıyor ve Türkçe `İ/i` dönüşümünü doğru yapıyor. Aynı isimde iki hayvan varsa ikisini `hayvanId` ile listeleyip hangisi olduğunu soruyor.

Bağlanmak için MCP Anahtarlarım sayfasından anahtar oluşturup, MCP istemcisinde adres olarak `http://localhost:5075/mcp` (Streamable HTTP) girmek ve `Authorization: Bearer vk_…` başlığını eklemek gerekiyor.

Aşağıdaki görüntü MCP Inspector'dan (`npx @modelcontextprotocol/inspector`). Önce `tools/list` ile beş araç listelendi, sonra `asi_takvimi` aracı `hayvanAdi: Boncuk` ile çağrıldı. Sağdaki Tool Result kutusunda aracın döndürdüğü aşı takvimi, alttaki History panelinde `initialize → tools/list → tools/call` sırası görünüyor. Anahtar Custom Headers kutusunda maskeli duruyor ve görüntü alındıktan sonra iptal edildi.

![MCP Inspector](ekran-goruntuleri/10-mcp-inspector.png)

Aşağıdaki JSON-RPC örnekleri gerçek çağrılardan. Her istekte `Accept: application/json, text/event-stream` başlığı olmalı, yanıt SSE biçiminde (`event: message` / `data: …`) geliyor.

`initialize`:

```json
→ {"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},
   "clientInfo":{"name":"readme-ornek","version":"1.0"}}}
← {"result":{"protocolVersion":"2025-06-18","capabilities":{"logging":{},"tools":{}},
   "serverInfo":{"name":"VetKlinik","version":"1.0.0.0"}},"id":1,"jsonrpc":"2.0"}
```

`tools/list` (sadece ilk araç açık yazıldı):

```json
→ {"jsonrpc":"2.0","id":2,"method":"tools/list"}
← {"result":{"tools":[{"name":"evcil_hayvanlarim",
   "description":"Giriş yapan kullanıcının kendi evcil hayvanlarını listeler: ad, tür, ırk ve yaş.",
   "inputSchema":{"type":"object","properties":{}},"annotations":{"readOnlyHint":true}},
   {"name":"asi_takvimi", …}, {"name":"uygun_saatler", …}, {"name":"randevu_olustur", …}, {"name":"randevu_iptal", …}]},
   "id":2,"jsonrpc":"2.0"}
```

`tools/call`:

```json
→ {"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"evcil_hayvanlarim","arguments":{}}}
← {"result":{"content":[{"type":"text","text":"Evcil hayvanlarınız:\n- Boncuk: Kedi, Tekir, 2 yaşında\n- Duman: Kedi, British Shorthair, 4 yaşında"}]},"id":3,"jsonrpc":"2.0"}

→ {"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"name":"asi_takvimi","arguments":{"hayvanAdi":"Boncuk"}}}
← {"result":{"content":[{"type":"text","text":"Boncuk aşı takvimi\n\nYaklaşan dozlar:\n- Karma (FVRCP): 23.12.2026\n- Kuduz: 10.08.2027\n\nGeçmiş:\n- Kuduz: 10.08.2026 (sonraki doz 10.08.2027)\n- Karma (FVRCP): 23.12.2025 (sonraki doz 23.12.2026)"}]},"id":4,"jsonrpc":"2.0"}
```

Anahtar yoksa ya da iptal edilmişse sunucu `401` ve ProblemDetails (`"title":"Giriş yapılmamış"`) dönüyor.

## CSRF koruması ve SameSite

MVC formlarında sorun yok: bütün POST action'larında `[ValidateAntiForgeryToken]` var, form tag helper'ı gizli `__RequestVerificationToken` alanını kendisi ekliyor.

`/api` uçları için `Auth/ApiAntiforgery.cs` içinde küçük bir middleware yazdım. Kuralı şu:

- Cookie ile gelen `POST`/`PUT`/`PATCH`/`DELETE` isteklerinde `RequestVerificationToken` başlığı zorunlu, yoksa ya da yanlışsa 400 ProblemDetails dönüyor.
- `Authorization: Bearer <MCP anahtarı>` ile gelen yazma isteklerinde gerekmiyor.
- `GET`/`HEAD`/`OPTIONS` isteklerinde gerekmiyor.

Neden böyle: tarayıcı oturum cookie'sini isteğe kendiliğinden ekliyor, yani başka bir sitedeki bir form ya da script kullanıcının adına `/api/randevular/5/iptal` gibi bir istek atabilir (CSRF). Antiforgery token'ı ise sadece bizim sayfalarımızda var ve saldırgan site onu okuyamıyor. Bearer'da bu risk yok, çünkü tarayıcı `Authorization` başlığını başka bir siteden gelen isteğe kendisi eklemiyor; anahtarı bilmeyen biri isteği yapamıyor. MCP istemcileri, Scalar ve betikler bu yolu kullanıyor. GET'ler veri değiştirmiyor, CORS da açık olmadığı için başka bir site yanıtı okuyamıyor.

SameSite tarafında Identity cookie'si şöyle geliyor: `Set-Cookie: .AspNetCore.Identity.Application=…; path=/; samesite=lax; httponly`. `Lax` olduğu için tarayıcı bu cookie'yi başka siteden gelen `POST`, `fetch` veya iframe isteklerine eklemiyor, sadece bir linke tıklamak gibi üst düzey `GET` gezinmelerinde gönderiyor. Bu ikinci bir koruma oluyor ama tek başına yetmiyor: eski tarayıcılarda olmayabilir ve aynı site sayılan alt alan adlarından gelen saldırıyı durdurmuyor. O yüzden asıl koruma token kontrolü. `HttpOnly` da cookie'nin JavaScript'ten okunmasını engelliyor, XSS olsa bile oturum çalınamıyor.

## Hizmet-ciro raporu: GroupBy'ın SQL karşılığı

Raporda sayıma sadece *Onaylandı* ve *Tamamlandı* randevular giriyor, ciro da *Tamamlandı* olanların `Ucret` toplamı. `Services/RaporService.cs` bunu tek bir LINQ sorgusuyla hesaplıyor:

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

EF Core bunu tek bir `GROUP BY` sorgusuna çeviriyor. Uygulama logundan aldığım SQL:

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

`g.Count(koşul)` PostgreSQL'in `count(*) FILTER (WHERE …)` söz dizimine, `g.Sum(koşul ? Ucret : 0)` ise `sum(CASE WHEN … THEN … ELSE 0 END)` ifadesine dönüşüyor. Grupta hiç satır yoksa `sum` NULL döndüğü için EF bir de `COALESCE(…, 0.0)` ekliyor. Yani gruplama, sayma ve toplama veritabanında yapılıyor, belleğe sadece hizmet başına birer özet satır geliyor. Sıralamayı (ciro azalan, ad artan) bu küçük liste üzerinde yapıyorum.

Admin panelindeki "Bu ayın cirosu" da aynı metodu ayın ilk ve son günüyle çağırıyor, böylece panel ve rapor hep aynı rakamı gösteriyor.

## Proje yapısı

```text
src/VetKlinik/
  Areas/Admin/        Admin paneli, rapor, hizmet/uzmanlık/çalışma saati/veteriner yönetimi
  Auth/               KullaniciBaglami, roller, MCP anahtarı şeması, API antiforgery middleware'i
  Controllers/        MVC controller'ları
  Controllers/Api/    REST API controller'ları, Sonuc → ProblemDetails
  Data/               AppDbContext, migration'lar, SeedData, DemoVerisi
  Dtos/               API çıktıları
  Gorunum/            Görünüm yardımcıları: Ikon.Svg, yaş metni ve tür ikonu
  Mcp/                MCP araçları
  Models/             Entity sınıfları
  Services/           İş kuralları (hepsinin ortak kullandığı servisler)
  ViewModels/, Views/ MVC görünümleri (ortak kartlar Views/Shared/_HizmetKarti, _HekimKarti)
  wwwroot/css/        site.css (tema)
  wwwroot/img/        ikonlar.svg (sitenin tek ikon dosyası)
  wwwroot/js/         randevu-al.js (saatler + onay çubuğu), hizmet-ciro.js (rapor + grafik), Türkçe doğrulama düzeltmesi
ekran-goruntuleri/      README'deki görseller
```
