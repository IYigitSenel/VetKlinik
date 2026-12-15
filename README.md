# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Öğrenci No** | b251210370 |
| **Ad Soyad** | İlhan Yiğit Şenel |
| **Ders** | Web Programlama |
| **Ders Grubu** | 1A |
| **GitHub** | [IYigitSenel/VetKlinik](https://github.com/IYigitSenel/VetKlinik) |

Bir veteriner kliniğinin hizmetlerini, veterinerlerini, hayvan sahiplerini, hayvanlarını, aşı kayıtlarını ve
randevularını yöneten bir web uygulaması. Aynı iş kuralları üç yoldan kullanılabilir: **web arayüzü (MVC)**,
**REST API** ve **MCP sunucusu** (yapay zekâ istemcileri için). Üçü de aynı servis katmanını paylaşır.

## İçindekiler

1. [Özellikler](#özellikler) ve [ekran görüntüleri](#ekran-görüntüleri)
2. [Kullanılan teknolojiler](#kullanılan-teknolojiler)
3. [Mimari](#mimari)
4. [Veritabanı ve ER diyagramı](#veritabanı-ve-er-diyagramı)
5. [Kurulum ve çalıştırma](#kurulum-ve-çalıştırma)
6. [Roller ve demo hesaplar](#roller-ve-demo-hesaplar)
7. [Randevu kuralları](#randevu-kuralları)
8. [Güvenlik önlemleri](#güvenlik-önlemleri)
9. [REST API](#rest-api)
10. [MCP sunucusu](#mcp-sunucusu)
11. [Ödev gereksinimleri karşılığı](#ödev-gereksinimleri-karşılığı)
12. [Bilinen sınırlamalar](#bilinen-sınırlamalar)

---

## Özellikler

- **Klinik yönetimi:** klinik bilgileri ve çalışma saatleri, hizmetler (süre ve ücretiyle), veterinerler
  (uzmanlık ve **verebildiği hizmetler**) ve veterinerlerin haftalık müsaitlik saatleri.
- **Yönetim paneli:** özet sayılar, onay bekleyen randevular ve hizmet bazında ciro.
- **Hayvan sahibi ve hayvan:** sahip, hayvan (tür, ırk, doğum tarihi, kilo) ve aşı kayıtları (bir sonraki aşı tarihiyle).
- **Randevu sistemi:** üyeler müsait saatlere randevu alır; sistem çalışma saatlerini ve çakışmaları kontrol eder.
  Randevular **Bekliyor → Onaylandı / Reddedildi** durumlarından geçer.
- **Muayene notu:** veteriner, kendi onayladığı randevuya muayene notu yazar; hayvanın sahibi notu okur.
- **Üç rol:** Admin, Veteriner, Üye. Her rol yalnızca kendi yetkisindeki sayfaları ve kayıtları görür.
- **Ana sayfa:** klinik bilgisi, hizmetler, veterinerler ve giriş yapan kullanıcıya özel özet kartlar.
- **REST API + LINQ raporları:** DTO'larla, doğru HTTP durum kodlarıyla.
- **MCP sunucusu:** yapay zekâ istemcileri (ör. Claude) API anahtarıyla bağlanıp klinikle konuşabilir.

### Rollere göre yapılabilenler

| İşlem | Admin | Veteriner | Üye |
|---|:---:|:---:|:---:|
| Hizmet, veteriner ve çalışma saati yönetimi (ekle, düzenle, sil) | ✔ | | |
| Klinik bilgileri ve yönetim paneli | ✔ | | |
| Hayvanları görme | hepsi | hepsi | yalnızca kendi |
| Hayvan ekleme, düzenleme, silme | ✔ | | ✔ (kendi) |
| Aşı kaydı ekleme, düzenleme, silme | ✔ | ✔ | |
| Aşıları görme | hepsi | hepsi | yalnızca kendi hayvanının |
| Randevu alma | ✔ | | ✔ (kendi hayvanı için) |
| Randevuları görme | hepsi | kendisine gelenler | kendi hayvanlarının |
| Randevu düzenleme | ✔ (notu olmayan) | | ✔ (bekleyen) |
| Randevu silme / iptal | ✔ | | ✔ (geçmiş onaylı ve notlu olanlar hariç) |
| Randevu onaylama / reddetme | ✔ | ✔ (kendisine gelenler) | |
| Muayene notu yazma | | ✔ (kendi randevusu) | |
| Muayene notunu okuma | ✔ | ✔ | ✔ (kendi hayvanının) |
| LINQ raporları (hizmet, veteriner, günlük) | ✔ | | |
| Yaklaşan aşılar raporu | hepsi | hepsi | yalnızca kendi hayvanlarının |

## Ekran görüntüleri

**Ana sayfa**

![Ana sayfa](docs/screenshots/ana-sayfa.png)

**Giriş**

![Giriş sayfası](docs/screenshots/giris.png)

**Üye: hayvanlarım**

![Hayvanlarım](docs/screenshots/hayvanlarim.png)

**Üye: randevu alma**

![Randevu alma formu](docs/screenshots/randevu-al.png)

**Üye: randevu listesi (bekleyen randevu düzenlenebilir ve silinebilir)**

![Üye randevu listesi](docs/screenshots/randevularim.png)

**Veteriner: bekleyen randevuları onaylama / reddetme**

![Veteriner randevu listesi](docs/screenshots/veteriner-randevular.png)

**Veteriner: onaylı randevuya muayene notu**

![Muayene notu](docs/screenshots/muayene-notu.png)

**Admin: yönetim paneli**

![Yönetim paneli](docs/screenshots/admin-panel.png)

**Admin: veterinerler ve verdikleri hizmetler**

![Veterinerler](docs/screenshots/admin-veterinerler.png)

**Admin: veterinerin çalışma saatleri**

![Çalışma saatleri](docs/screenshots/calisma-saatleri.png)

**Admin: hizmet yönetimi**

![Hizmet yönetimi](docs/screenshots/admin-hizmetler.png)

## Kullanılan teknolojiler

- **C# / .NET 10**, **ASP.NET Core MVC** (Razor görünümleri)
- **Entity Framework Core 10** (Code First, migration, `HasData` ile seed) ve **SQLite**
- **ASP.NET Core Identity** (kullanıcı, rol, şifre özeti, çerez kimlik doğrulama)
- **Bootstrap 5.3** ve **Bootstrap Icons** (CDN), jQuery Validation (istemci tarafı doğrulama)
- **ModelContextProtocol.AspNetCore** (resmî C# MCP SDK'sı)

## Mimari

```
Tarayıcı ──► MVC Controller'lar ──┐
                                   ├──►  Servis katmanı (Randevu, Aşı)  ──►  KlinikDbContext (EF Core)  ──►  SQLite
REST istemcisi ──► API Controller'lar ┤        iş kuralları burada
                                   │
MCP istemcisi ──► MCP araçları ───┘
```

- **Servis katmanı** ([`Services/`](src/VetKlinik.Web/Services)): müsait saat hesabı, çakışma kontrolü, durum geçişleri,
  düzenleme/silme kuralları, muayene notu ve aşı takvimi tek yerde durur. Web, API ve MCP aynı kodu çağırır; kural bir kez yazılır, üç yerde geçerli olur.
- **Görünürlük kuralları** ([`Data/*SorguExtensions.cs`](src/VetKlinik.Web/Data)): "bu kullanıcı hangi kayıtları görebilir?"
  sorusu IQueryable uzantılarıyla tek yerde cevaplanır. Listeler, detaylar, API ve MCP aynı sorguyu kullanır.
- **DTO'lar** ([`Dtos/`](src/VetKlinik.Web/Dtos)): API entity'leri doğrudan dönmez; iç alanlar dışarı sızmaz.

### Klasör yapısı

```
src/VetKlinik.Web/
├── Controllers/        MVC controller'ları (Account, Admin, Klinik, Hizmet, Veteriner, Musaitlik, Hayvan, Asi, Randevu, Home)
│   └── Api/            REST API controller'ları
├── Data/               KlinikDbContext, IdentitySeed, görünürlük sorgu uzantıları
├── Dtos/               API veri aktarım nesneleri
├── Guvenlik/           API anahtarı kimlik doğrulaması
├── Mcp/                MCP araçları
├── Migrations/         EF Core migration'ları
├── Models/             Entity sınıfları
├── Services/           İş kuralları (randevu ve aşı servisleri)
├── ViewModels/         Form ve sayfa modelleri
└── Views/              Razor görünümleri
```

## Veritabanı ve ER diyagramı

```mermaid
erDiagram
    Klinik ||--o{ Veteriner : "çalıştırır"
    Klinik ||--o{ Hizmet : "sunar"
    Veteriner ||--o{ MusaitlikSaati : "çalışma saati"
    Veteriner ||--o{ Randevu : "karşılar"
    Veteriner ||--o{ VeterinerHizmet : "verir"
    Hizmet ||--o{ VeterinerHizmet : "verilir"
    Hizmet ||--o{ Randevu : "için alınır"
    Sahip ||--o{ Hayvan : "sahiptir"
    Hayvan ||--o{ Asi : "aşılanır"
    Hayvan ||--o{ Randevu : "randevu alır"
    Randevu ||--o| MuayeneNotu : "not yazılır"
    AspNetUsers |o..o| Sahip : "KullaniciId (mantıksal)"
    AspNetUsers |o..o| Veteriner : "KullaniciId (mantıksal)"
    AspNetUsers ||..o| ApiAnahtari : "KullaniciId (mantıksal)"

    Klinik {
        int Id PK
        string Ad
        string Adres
        string Telefon
        time AcilisSaati
        time KapanisSaati
    }
    VeterinerHizmet {
        int VeterinerId PK
        int HizmetId PK
    }
    Veteriner {
        int Id PK
        string AdSoyad
        string Uzmanlik
        string KullaniciId "Identity kullanıcısı"
        int KlinikId FK
    }
    MusaitlikSaati {
        int Id PK
        int Gun "DayOfWeek"
        time Baslangic
        time Bitis
        int VeterinerId FK
    }
    Hizmet {
        int Id PK
        string Ad
        int SureDakika
        decimal Fiyat
        int KlinikId FK
    }
    Sahip {
        int Id PK
        string AdSoyad
        string Telefon
        string Eposta
        string KullaniciId "Identity kullanıcısı"
    }
    Hayvan {
        int Id PK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        double Kilo
        int SahipId FK
    }
    Asi {
        int Id PK
        string Ad
        date UygulamaTarihi
        date SonrakiTarih
        int HayvanId FK
    }
    Randevu {
        int Id PK
        datetime Baslangic
        datetime Bitis
        int Durum "Bekliyor, Onaylandi, Reddedildi"
        decimal Ucret "alındığı andaki ücret"
        int HayvanId FK
        int VeterinerId FK
        int HizmetId FK
    }
    MuayeneNotu {
        int Id PK
        string Not
        datetime Tarih
        int RandevuId FK "benzersiz"
    }
    ApiAnahtari {
        int Id PK
        string KullaniciId UK
        string AnahtarOzeti UK "SHA-256"
        datetime OlusturmaTarihi
    }
    AspNetUsers {
        string Id PK
        string Email
        string PasswordHash
    }
```

**İlişkiler hakkında notlar**

- `Randevu → Veteriner` ve `Randevu → Hizmet` ilişkilerinde silme davranışı **Restrict**'tir: randevusu olan
  bir veteriner ya da hizmet silinemez, arayüz bunu kullanıcıya hata mesajı olarak gösterir.
- `Randevu ↔ MuayeneNotu` birebirdir (bir randevunun en fazla bir notu olur).
- `Veteriner ↔ Hizmet` çoktan çoğadır (`VeterinerHizmet` ara tablosu): bir hekime yalnızca verdiği hizmet için
  randevu alınabilir.
- `Randevu.Ucret` randevu alındığı anda hizmetten kopyalanır; fiyat sonradan değişse de eski kayıt ve ciro değişmez.
- `KullaniciId` alanları Identity kullanıcısına **mantıksal** bağdır (veritabanı yabancı anahtarı değildir);
  bir kullanıcının hangi sahip/veteriner kaydına karşılık geldiğini gösterir.
- `ApiAnahtari` tablosunda anahtarın kendisi değil yalnızca **SHA-256 özeti** saklanır.
- Identity'nin kendi tabloları (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles` vb.) diyagramda yalnızca ilgili
  kullanıcı tablosuyla gösterilmiştir.

**Seed verisi** (`HasData` ile migration'da): 1 klinik ("Pati Veteriner Kliniği"), 2 veteriner, 3 hizmet
(genel muayene, aşı uygulaması, tırnak ve tüy bakımı), klinik saatleri (09:00–18:00), veterinerlerin verdiği
hizmetler (Dr. Ahmet Onur Bal: üçü de, Dr. Yiğit Şenel: muayene ve aşı) ve çalışma saatleri
(Dr. Ahmet Onur Bal: pazartesi 09:00–17:00, Dr. Yiğit Şenel: salı 10:00–18:00).

## Kurulum ve çalıştırma

**Gereksinim:** [.NET 10 SDK](https://dotnet.microsoft.com/download). Veritabanı için ayrı bir kurulum gerekmez (SQLite).

```powershell
git clone https://github.com/IYigitSenel/VetKlinik.git
cd VetKlinik
dotnet run --project src/VetKlinik.Web
```

Uygulama `http://localhost:5000` adresinde açılır. İlk açılışta:

1. Veritabanı (`src/VetKlinik.Web/vetklinik.db`) otomatik oluşturulur ve migration'lar uygulanır (seed verisi dahil).
2. Roller (Admin, Veteriner, Üye) ve demo hesaplar oluşturulur.

Başka bir port için: `dotnet run --project src/VetKlinik.Web --urls http://localhost:5050`

Veritabanını sıfırlamak için uygulamayı durdurup `src/VetKlinik.Web/vetklinik.db` (ve varsa `-shm`, `-wal` uzantılı
dosyalarını) silmek yeterlidir; sonraki açılışta yeniden oluşturulur. Veritabanı dosyası `.gitignore` ile repoya girmez.

Yeni migration eklemek için (geliştirici): `dotnet ef migrations add AdiniVer --project src/VetKlinik.Web`

## Roller ve demo hesaplar

| Rol | E-posta | Şifre |
|---|---|---|
| **Admin** | `b251210370@sakarya.edu.tr` | `sau` (ödev gereği) |
| **Veteriner** | `ahmet.bal@vetklinik.com` | `sau` |
| **Veteriner** | `yigit.senel@vetklinik.com` | `sau` |
| **Üye** | "Kayıt ol" sayfasından kendiniz oluşturun | |

Kayıt olan herkes otomatik olarak **Üye** rolünü alır ve kendisine bağlı bir "Sahip" kaydı oluşturulur.
Demo şifreleri yalnızca geliştirme ve değerlendirme içindir; gerçek bir ortamda kullanılmamalıdır
(şifre kuralları ödevdeki `sau` şifresi nedeniyle bilerek gevşetilmiştir).

**Hızlı deneme akışı:**

1. Üye olarak kayıt ol, **Hayvanlarım**'dan bir hayvan ekle.
2. **Randevu al** sayfasında veteriner (Ahmet Onur Bal → pazartesi), hizmet ve gün seç, **Müsait saatleri göster** ile saat seç.
3. Çıkış yapıp `ahmet.bal@vetklinik.com` ile gir, **Randevular**'dan randevuyu onayla, **Detay**'dan muayene notu yaz.
4. Üye hesabına dönüp randevunun durumunu ve notu gör.

## Randevu kuralları

Kurallar [`RandevuServisi`](src/VetKlinik.Web/Services/RandevuServisi.cs) içindedir:

- Geçmiş bir zamana randevu alınamaz.
- Seçilen veteriner o hizmeti **veriyor** olmalıdır.
- Randevu, veterinerin o güne ait **çalışma saatleri** ile **klinik çalışma saatlerinin** kesişimine tamamen
  sığmalıdır (başlangıç + hizmet süresi ≤ kapanış).
- **Düzenleme:** üye yalnızca bekleyen randevusunu değiştirir; admin onaylı olanı da değiştirebilir. Değişen randevu
  yeniden **Bekliyor** olur. Muayene notu yazılmış randevu değiştirilemez.
- **Silme (iptal):** üye kendi randevusunu iptal edebilir; geçmişteki onaylı ve muayene notu olan kayıtlar korunur.
  Admin her randevuyu silebilir.
- **Çakışma kontrolü:** aynı veterinerin (ve aynı hayvanın) reddedilmemiş bir randevusuyla zaman aralığı
  kesişmemelidir. Kesişme koşulu: `yeniBaşlangıç < eskiBitiş && yeniBitiş > eskiBaşlangıç`.
  Ardışık randevular (10:00–10:30, sonra 10:30–11:00) serbesttir.
- **Reddedilen** randevular yer kaplamaz; o saat tekrar alınabilir.
- Karar bir kez verilir: yalnızca **Bekliyor** durumundaki randevu onaylanır ya da reddedilir.
- Muayene notu yalnızca **Onaylandı** durumundaki randevuya yazılır (en fazla 2000 karakter, randevu başına tek not).

## Güvenlik önlemleri

| Tehdit | Önlem |
|---|---|
| Yetkisiz sayfa erişimi | `[Authorize(Roles = ...)]` ile rol bazlı yetkilendirme |
| **IDOR** (adres çubuğunda başkasının kaydının id'sini yazmak) | Tüm sorgular görünürlük uzantılarından geçer; yetkisiz kayıt için 404 döner |
| **Overposting** (formda olmayan alanı göndermek) | `[Bind]` ile izin verilen alan listesi; sahip, durum gibi alanlar sunucuda belirlenir |
| **CSRF** | Tüm POST formlarında anti-forgery token (`[ValidateAntiForgeryToken]`) |
| Geçersiz veri | Sunucu tarafı doğrulama (Data Annotations + iş kuralları) ve istemci tarafı doğrulama |
| Açık yönlendirme (open redirect) | Giriş sonrası yalnızca yerel `returnUrl` kabul edilir |
| Kullanıcı sayımı (account enumeration) | Hatalı girişte genel mesaj: "E-posta veya şifre hatalı." |
| Şifrelerin saklanması | Identity ile tuzlu özet (hash); düz metin saklanmaz |
| API anahtarının sızması | Veritabanında yalnızca SHA-256 özeti tutulur; anahtar bir kez gösterilir |
| Eşzamanlı çakışma | Servis katmanında çakışma kontrolü (bkz. [sınırlamalar](#bilinen-sınırlamalar)) |

## REST API

Taban adres: `http://localhost:5000/api`. JSON döner, enum değerleri metindir (`"Bekliyor"`).

**Kimlik doğrulama:** Web'e giriş yaptıktan sonra menüdeki **API anahtarı** sayfasından anahtar üretilir
(`vk_...`). İsteklere `Authorization: Bearer vk_...` başlığı eklenir; istek anahtarın sahibi kullanıcı olarak,
onun rolüyle çalışır. Tarayıcı oturum çerezi de geçerlidir.

| Yöntem | Adres | Yetki | Açıklama |
|---|---|---|---|
| GET | `/api/hizmetler?arama=` | herkese açık | Hizmet listesi (isteğe bağlı arama) |
| GET | `/api/hizmetler/{id}` | herkese açık | Tek hizmet |
| GET | `/api/veterinerler` | herkese açık | Veterinerler ve çalışma saatleri |
| GET | `/api/veterinerler/{id}` | herkese açık | Tek veteriner |
| GET | `/api/veterinerler/uygun?hizmetId=&tarih=` | herkese açık | Seçilen tarih ve hizmet için uygun hekimler ve saatleri |
| GET | `/api/hayvanlar/{id}/asilar` | giriş yapmış | Hayvanın aşı geçmişi ve sonraki dozları |
| GET | `/api/veterinerler/{id}/musait-saatler?hizmetId=&tarih=` | herkese açık | Seçilen gündeki boş saatler |
| GET | `/api/randevular?durum=&baslangic=&bitis=` | giriş yapmış | Görebildiği randevular (filtreli) |
| GET | `/api/randevular/{id}` | giriş yapmış | Tek randevu |
| POST | `/api/randevular` | Admin, Üye | Randevu oluşturur |
| PUT | `/api/randevular/{id}` | Admin, Üye | Randevuyu günceller |
| DELETE | `/api/randevular/{id}` | Admin, Üye | Randevuyu siler |
| PATCH | `/api/randevular/{id}/durum` | Admin, Veteriner | Onaylar / reddeder |
| GET | `/api/raporlar/hizmetler` | Admin | Hizmet başına randevu sayıları ve onaylanan tutar |
| GET | `/api/raporlar/veterinerler` | Admin | Veteriner başına dağılım, not sayısı, onay oranı |
| GET | `/api/raporlar/gunluk?baslangic=&bitis=` | Admin | Günlere göre gruplu randevu sayıları |
| GET | `/api/raporlar/yaklasan-asilar?gun=30` | giriş yapmış | Önümüzdeki N günde aşısı gelen hayvanlar |

**HTTP durum kodları**

| Kod | Ne zaman |
|---|---|
| 200 OK | Başarılı okuma / güncelleme |
| 201 Created | Randevu oluşturuldu (`Location` başlığı yeni kaydın adresini verir) |
| 204 No Content | Randevu silindi |
| 400 Bad Request | Eksik ya da geçersiz veri, geçmiş tarih, mesai dışı saat |
| 401 Unauthorized | Giriş yapılmamış ya da API anahtarı geçersiz (giriş sayfasına yönlendirme yapılmaz) |
| 403 Forbidden | Giriş var ama rol yetersiz |
| 404 Not Found | Kayıt yok **ya da kullanıcının görme yetkisi yok** |
| 409 Conflict | Saat dolu (çakışma) ya da randevunun durumu bu işleme uygun değil |

**Örnek istekler**

```powershell
# Müsait saatler (anahtar gerekmez)
curl "http://localhost:5000/api/veterinerler/1/musait-saatler?hizmetId=1&tarih=2026-12-14"

# Randevu oluşturma (anahtar gerekir)
curl -X POST http://localhost:5000/api/randevular `
  -H "Authorization: Bearer vk_ANAHTARIN" -H "Content-Type: application/json" `
  -d '{ "hayvanId": 1, "veterinerId": 1, "hizmetId": 1, "baslangic": "2026-12-14T10:00" }'
```

**Örnek istek ve cevap**

```http
POST /api/randevular HTTP/1.1
Host: localhost:5000
Authorization: Bearer vk_ANAHTARIN
Content-Type: application/json

{ "hayvanId": 1, "veterinerId": 1, "hizmetId": 1, "baslangic": "2026-12-21T11:30" }
```

```http
HTTP/1.1 201 Created
Location: http://localhost:5000/api/randevular/1
Content-Type: application/json; charset=utf-8

{
  "id": 1,
  "baslangic": "2026-12-21T11:30:00",
  "bitis": "2026-12-21T12:00:00",
  "durum": "Bekliyor",
  "hayvanId": 1,
  "hayvanAdi": "Pamuk",
  "veterinerId": 1,
  "veterinerAdi": "Dr. Ahmet Onur Bal",
  "hizmetId": 1,
  "hizmetAdi": "Genel muayene",
  "muayeneNotuVar": false,
  "ucret": 400.0
}
```

Aynı istek ikinci kez gönderilirse:

```http
HTTP/1.1 409 Conflict
Content-Type: application/json; charset=utf-8

{ "hata": "Veterinerin bu saatte başka bir randevusu var." }
```

**LINQ raporları** ([`RaporlarApiController`](src/VetKlinik.Web/Controllers/Api/RaporlarApiController.cs)):
alt sorgulu sayımlar (`Count` + koşul), `GroupBy` ile günlük gruplama, `SelectMany` ile aşı sorgusu,
`Where` / `OrderBy` / `Select` projeksiyonları. Sayım ve gruplama işlemleri SQL'e çevrilerek veritabanında yapılır.

## MCP sunucusu

Model Context Protocol sunucusu aynı uygulamanın içinde, `http://localhost:5000/mcp` adresinde çalışır
(Streamable HTTP, oturumsuz). Araçlar [`Mcp/VetKlinikAraclari.cs`](src/VetKlinik.Web/Mcp/VetKlinikAraclari.cs)
içindedir ve web ile **aynı servis katmanını** kullanır.

**Yetkilendirme:** İstemci, REST API ile aynı `Authorization: Bearer vk_...` başlığıyla bağlanır; araçlar anahtarın
sahibi kullanıcı adına, onun rolüyle çalışır. Rolü yetmeyen araçlar istemciye **hiç listelenmez**
(ör. Üye, `randevu_durumunu_guncelle` aracını göremez) ve zorla çağrılsa da reddedilir.

| Araç | Yetki | Ne yapar |
|---|---|---|
| `hizmetleri_listele` | giriş yapmış | Hizmetler, süre ve fiyatlar |
| `veterinerleri_listele` | giriş yapmış | Veterinerler ve çalışma saatleri |
| `musait_saatleri_getir` | giriş yapmış | Veteriner, hizmet ve güne göre boş saatler |
| `uygun_saatler` | giriş yapmış | Hizmet ve güne göre boş olan tüm hekimler ve saatleri |
| `asi_takvimi` | giriş yapmış | Hayvanın geçmiş aşıları ve sonraki doz tarihleri (üye yalnızca kendi hayvanı) |
| `hayvanlari_listele` | giriş yapmış | Kullanıcının görebildiği hayvanlar |
| `randevulari_listele` | giriş yapmış | Kullanıcının görebildiği randevular (durum filtresiyle) |
| `randevu_olustur` | Admin, Üye | Çakışma ve mesai kontrollü randevu oluşturur |
| `randevu_durumunu_guncelle` | Admin, Veteriner | Bekleyen randevuyu onaylar / reddeder |

**Claude Code ile bağlanma** (sunucu çalışırken, web arayüzünden üretilen anahtarla):

```powershell
claude mcp add -s user --transport http vetklinik http://localhost:5000/mcp --header "Authorization: Bearer vk_ANAHTARIN"
claude mcp list
```

Ardından örneğin şunlar sorulabilir: "Hizmetleri listele", "Pazartesi Dr. Ahmet'in boş saatleri neler?",
"Pamuk'un bir sonraki aşısı ne zaman?", "Pamuk için pazartesi 11:00'e genel muayene randevusu al".

### MCP istemcisinden çağrılar (Claude Code)

Aşağıdaki görüntüler bir **Üye** hesabının API anahtarıyla bağlanılarak alınmıştır.

**Araç listesi.** Üye rolü 8 araç görür; yalnızca Admin ve Veterinere açık olan `randevu_durumunu_guncelle`
listede yoktur.

![MCP araç listesi](docs/screenshots/mcp-araclar.png)

**Veri okuma: `asi_takvimi`.** İlk soruda istenen hayvan bu hesapta olmadığı için sunucu veri döndürmez
(üye yalnızca kendi hayvanlarını görür); ikinci soruda kendi hayvanının sonraki aşı tarihi gelir.

![Aşı takvimi sorgusu](docs/screenshots/mcp-asi-takvimi.png)

**Veri yazma: `randevu_olustur`.** Asistan uygun saatleri kontrol eder ve randevuyu **Bekliyor** durumunda oluşturur.

![MCP ile randevu oluşturma](docs/screenshots/mcp-randevu-olustur.png)


## Ödev gereksinimleri karşılığı

| Gereksinim | Karşılığı |
|---|---|
| Klinik çalışma saatleri ve hizmetler (süre, ücret) | `Klinik`, `Hizmet`; Klinik bilgileri sayfası, Hizmet CRUD |
| Veteriner, uzmanlık, verebildiği hizmetler, müsaitlik | Veteriner CRUD, `VeterinerHizmet`, Çalışma saatleri CRUD |
| Sahip, hayvan, aşı, muayene notu | Üyelik, Hayvan ve Aşı CRUD, randevu detayında muayene notu |
| Randevu CRUD, çakışma kontrolü, onay mekanizması | `RandevuServisi`; ekleme, görüntüleme, düzenleme, silme; Bekliyor / Onaylandı / Reddedildi |
| Randevuda hizmet, süre, ücret, hekim, hayvan, zaman | `Randevu` (`Ucret`, `Baslangic`, `Bitis`, ilişkiler) |
| Admin paneli, üye kayıt sayfası | Yönetim paneli, "Kayıt ol" |
| İstemci ve sunucu tarafı doğrulama | jQuery Validation + Data Annotations ve servis kuralları |
| 3 rol (Admin, Veteriner, Üye) | Identity rolleri, `[Authorize(Roles=...)]`, görünürlük sorguları |
| Admin hesabı (`ogrencino@sakarya.edu.tr` / `sau`) | `IdentitySeed` ile açılışta oluşturulur |
| LINQ ile REST API, DTO | `Controllers/Api/`, `Dtos/`, rapor uç noktaları |
| Doğru HTTP durum kodları | 200, 201, 204, 400, 401, 403, 404, 409 (tablo yukarıda) |
| MCP sunucusu (en az 3 araç, en az biri yazan, yetkili, aynı servis katmanı) | 9 araç (2'si veri yazan), API anahtarı ve rol bazlı yetki, `IRandevuServisi` / `IAsiServisi` |
| Migration ve seed verisi | `Migrations/`, `HasData` |
| README raporu, ER diyagramı | Bu dosya |

## Bilinen sınırlamalar

- **Eşzamanlı randevu:** İki kişi tam aynı anda aynı saati almaya çalışırsa, çakışma kontrolü ile kayıt arasında
  çok kısa bir zaman aralığı vardır. Üretim ortamında veritabanı seviyesinde kilit ya da benzersiz kısıt gerekir.
- **Tek klinik varsayımı:** Arayüz tek kliniğe göre tasarlandı (veri modeli birden fazla klinik destekler).
- **Veteriner hesabı oluşturma:** Veteriner giriş hesapları seed ile oluşturulur; arayüzden yeni veteriner
  eklendiğinde ona giriş hesabı bağlama ekranı yoktur.
- **E-posta doğrulaması yok:** Kayıt olan kullanıcının e-postası doğrulanmaz (e-posta servisi kurulmadı).
- **Zaman dilimi:** Randevu saatleri sunucunun yerel saati olarak saklanır.
