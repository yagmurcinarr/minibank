# MiniBank

[![CI](https://github.com/yagmurcinarr/minibank/actions/workflows/ci.yml/badge.svg)](https://github.com/yagmurcinarr/minibank/actions/workflows/ci.yml)

ASP.NET Core Web API ile yazdığım küçük bir bankacılık arka ucu (backend). Müşteri ve hesap açma,
para yatırma/çekme, hesaplar arası transfer ve hesap dökümü içeriyor.

Amacım CRUD'un ötesine geçip bankacılık yazılımlarının asıl zor kısımlarını denemekti:
**aynı anda gelen isteklerde bakiyenin bozulmaması**, **aynı transferin iki kez yapılmaması**
ve **paranın hiçbir durumda yoktan var ya da yok olmaması**.

![Swagger arayüzü](docs/images/swagger.png)

## Teknolojiler

| Alan | Kullanılan |
|---|---|
| Dil / çatı | C# 14, .NET 10, ASP.NET Core Web API |
| Veritabanı | PostgreSQL 16, Entity Framework Core 10 (Npgsql), migration'lar |
| Mimari | Clean Architecture (Domain / Application / Infrastructure / Api) |
| Dokümantasyon | OpenAPI + Swagger UI |
| Test | xUnit, WebApplicationFactory, Testcontainers (gerçek PostgreSQL) |
| CI | GitHub Actions (her push'ta derleme + testler) |
| Ortam | Docker Compose |

## Mimari

```
┌──────────────────────────────────────────────────────────────┐
│ MiniBank.Api            Controller'lar, istek doğrulama,     │
│                         hata → ProblemDetails (RFC 9457)     │
└──────────────┬───────────────────────────────────────────────┘
               ▼
┌──────────────────────────────────────────────────────────────┐
│ MiniBank.Application    Servisler (Account, Transfer,        │
│                         Customer), DTO'lar, repository       │
│                         arayüzleri, idempotency              │
└──────────────┬───────────────────────────────────────────────┘
               ▼
┌──────────────────────────────────────────────────────────────┐
│ MiniBank.Domain         Entity'ler ve iş kuralları           │
│                         (Account, Customer, Transaction)     │
│                         Hiçbir dış kütüphaneye bağımlı değil │
└──────────────────────────────────────────────────────────────┘
               ▲
┌──────────────┴───────────────────────────────────────────────┐
│ MiniBank.Infrastructure EF Core DbContext, repository'ler,   │
│                         transaction + retry (PostgreSQL)     │
└──────────────────────────────────────────────────────────────┘
```

- **İş kuralları Domain'de.** `Balance` dışarıdan değiştirilemez (`private set`); sadece
  `Deposit`, `Withdraw`, `TransferTo` metotlarıyla, kurallar kontrol edilerek değişir.
- **Application veritabanını bilmez.** Sadece `IAccountRepository` gibi arayüzleri bilir;
  EF Core uygulamaları Infrastructure'dadır. Bu sayede servisler sahte repository'lerle test edilebilir.
- **Para her zaman `decimal`**, veritabanında `numeric(18,2)`. Tutar en fazla 2 ondalık basamak içerebilir.
- **Hareketler değiştirilmez.** Her işlem, işlem sonrası bakiyeyle birlikte `transactions` tablosuna yazılır.

## API uçları

| Metot | Uç | Açıklama |
|---|---|---|
| POST | `/api/customers` | Müşteri oluştur |
| GET | `/api/customers/{id}` | Müşteri ve hesapları |
| POST | `/api/accounts` | Hesap aç (numara otomatik: `MB` + 10 rakam) |
| GET | `/api/accounts/{accountNumber}` | Hesap bilgisi ve bakiye |
| POST | `/api/accounts/{accountNumber}/deposit` | Para yatır |
| POST | `/api/accounts/{accountNumber}/withdraw` | Para çek |
| GET | `/api/accounts/{accountNumber}/transactions?page=1&pageSize=20` | Hesap dökümü |
| POST | `/api/transfers` | Transfer (`Idempotency-Key` başlığı desteklenir) |

Hatalar standart ProblemDetails JSON'u olarak döner:

| Durum | Örnek |
|---|---|
| 400 | Geçersiz e-posta, negatif tutar, 3 ondalık basamaklı tutar |
| 404 | Hesap / müşteri bulunamadı |
| 409 | Aynı e-posta, aynı Idempotency-Key farklı istekle |
| 422 | Yetersiz bakiye, kendine transfer, farklı para birimi |

```json
{
  "status": 422,
  "title": "İşlem kurala aykırı",
  "detail": "Yetersiz bakiye. Bakiye: 1000,00, istenen: 5000,00."
}
```

## Eşzamanlılık ve tutarlılık

Bankacılıkta asıl risk, aynı hesaba aynı anda birden fazla isteğin gelmesi.

**1. Satır kilidi.** Para hareketleri açık bir veritabanı transaction'ında çalışır ve hesaplar
`SELECT ... FOR UPDATE` ile kilitlenir. Aynı hesaptan aynı anda iki çekme gelirse ikincisi
birincinin bitmesini bekler ve güncel bakiyeyi görür.

**2. Deadlock önleme.** Transferde iki hesap her zaman hesap numarası sırasıyla kilitlenir.
A→B ve B→A transferleri aynı anda gelse de birbirini döngüsel olarak beklemez.

**3. Yedek güvence: iyimser eşzamanlılık.** `accounts` tablosunda PostgreSQL'in `xmin`
sütunu sürüm numarası olarak kullanılır. Satır okunduktan sonra değiştiyse kayıt reddedilir.

**4. Otomatik tekrar deneme.** Deadlock, sürüm çakışması gibi geçici hatalarda işlem geri alınır
ve kısa, rastgele bir beklemeyle en fazla 3 kez baştan denenir. Yetersiz bakiye gibi iş kuralı
hataları tekrar denenmez.

**5. Idempotency.** İstemci transferde benzersiz bir `Idempotency-Key` gönderir. Ağ hatası
yüzünden aynı istek tekrar gelirse transfer ikinci kez yapılmaz; kaydedilmiş ilk sonuç
`Idempotent-Replayed: true` başlığıyla döner. Anahtar, transferle aynı transaction'da yazılır.

```bash
curl -X POST http://localhost:5080/api/transfers \
  -H "Content-Type: application/json" \
  -H "Idempotency-Key: 6f1c2a9e-0b7d-4c1e-9a33-2d5e8f7b1c40" \
  -d '{"fromAccountNumber":"MB1234567890","toAccountNumber":"MB0987654321","amount":250.75}'
```

Bunlar entegrasyon testleriyle doğrulanıyor:

| Senaryo | Sonuç |
|---|---|
| 1000 TL'lik hesaptan aynı anda 20 × 100 TL çekme | 10 başarılı, 10 "yetersiz bakiye", son bakiye **0** |
| İki hesap arasında aynı anda 30 ters yönlü transfer | Hepsi başarılı, deadlock yok, toplam para **korunuyor** |
| Aynı Idempotency-Key ile 3 istek | **Tek** transfer |

## Kurulum

Gereksinimler: [.NET 10 SDK](https://dotnet.microsoft.com/download) ve
[Docker Desktop](https://www.docker.com/products/docker-desktop/).

```bash
git clone https://github.com/yagmurcinarr/minibank.git
cd minibank

# 1) PostgreSQL'i başlat (localhost:5434)
docker compose up -d

# 2) API'yi çalıştır (Development ortamında tablolar otomatik oluşturulur)
dotnet run --project src/MiniBank.Api --launch-profile http
```

Swagger arayüzü: <http://localhost:5080/swagger>

> Lokal veritabanı şifresi sadece geliştirme içindir (`appsettings.Development.json`).
> Başka bir ortamda bağlantı `ConnectionStrings__MiniBank` ortam değişkeniyle verilir.

## Testler

```bash
dotnet test
```

31 test: Docker açık olmalı (entegrasyon testleri geçici bir PostgreSQL konteyneri açar).

| Grup | Sayı | Kapsam |
|---|---|---|
| Domain | 18 | Hesap ve müşteri kuralları, kuruş hassasiyeti |
| Application | 5 | TransferService (sahte repository'lerle), idempotency |
| Entegrasyon | 8 | HTTP + gerçek PostgreSQL: hata kodları, transfer, döküm, eşzamanlılık |

## Klasör yapısı

```
minibank/
├── src/
│   ├── MiniBank.Domain/          # Entity'ler, iş kuralları, domain hataları
│   ├── MiniBank.Application/     # Servisler, DTO'lar, arayüzler, idempotency
│   ├── MiniBank.Infrastructure/  # EF Core, repository'ler, migration'lar
│   └── MiniBank.Api/             # Controller'lar, hata yönetimi, Program.cs
├── tests/MiniBank.Tests/         # Domain, Application ve entegrasyon testleri
├── docker-compose.yml            # PostgreSQL 16
└── .github/workflows/ci.yml      # GitHub Actions
```

## Geliştirilebilecekler

- JWT ile kimlik doğrulama ve müşterinin sadece kendi hesaplarını görmesi
- Döviz hesapları arasında kurla transfer
- Basit bir arayüz (React veya Blazor)
- Rate limiting ve denetim (audit) logu
