# Kcetas — Abone Yönetim Sistemi

Elektrik dağıtım / perakende satış süreçleri için abone yönetimi (staj projesi, eğitim amaçlı).
Tarifeler ve vergi oranları **simülasyon** değerleridir; GİB / ERP / SMS entegrasyonları **mock**'tur.

## Yapı

```
apps/backend/          .NET 10 modüler monolit
  src/Api/             uygulama girişi: modülleri birbirine bağlar
  src/Modules/         Auth, Locations, Subscriptions, Meters, WorkOrders, Billing, Notifications,
                       Settings (parametreler), Documents (belgeler), Complaints (itiraz/şikâyet), Audit
                       (her modül: Domain / Features / Infrastructure / Contracts / Test)
  src/Tools/DevSeed/   büyük hacimli sentetik demo verisi
docker-compose.yml     PostgreSQL 18 + pgAdmin (sadece localhost)
```

Modüller birbirine **sadece `Contracts` projeleri üzerinden** bağlanır; kimse başka bir modülün şemasını sorgulamaz.

## Çalıştırma

```bash
cp .env.example .env            # değerleri doldur (Postgres, JWT_SECRET, ADMIN_EMAIL/PASSWORD)
docker compose up -d            # db: 127.0.0.1:5432, pgAdmin: http://localhost:5050

cd apps/backend
dotnet tool restore
dotnet run --project src/Api    # http://localhost:5224/scalar
```

İlk açılışta veritabanında hiç Admin yoksa `.env`'deki `ADMIN_EMAIL` / `ADMIN_PASSWORD` ile oluşturulur.

### Migration

Her modülün kendi DbContext'i ve şeması var. Hepsini birden uygulamak için (`apps/backend` içinden):

```bash
dotnet run --project src/Api -- --migrate
```

Tek modül / yeni migration (`src/Api` içinden):

```bash
dotnet ef migrations add <Ad> --project ../Modules/<Modül> --context <Modül>DbContext --output-dir Infrastructure/Persistence/Migrations
dotnet ef database update --project ../Modules/<Modül> --context <Modül>DbContext
```

### Docker

```bash
docker compose up -d        # db + pgAdmin + migration + API (http://localhost:8080/scalar)
docker compose up -d db     # sadece veritabanı (API'yi dotnet run ile çalıştırırken)
```

### Testler

```bash
dotnet test apps/backend/Kcetas.slnx   # birim testleri + geçici veritabanında entegrasyon testleri (Postgres açık olmalı)
```

### Demo verisi (gereksinim: en az 500.000 satır endeks + fatura)

```bash
dotnet run --project src/Tools/DevSeed                # 25.000 abone -> 300.000 okuma + 275.000 fatura (~2 milyon satır, ~20 sn)
dotnet run --project src/Tools/DevSeed -- --count 5000
dotnet run --project src/Tools/DevSeed -- --clean     # demo verisini sil
```

Demo kayıtları açıkça işaretlidir: soyad ve adreste `[DEMO]`, sayaç seri numarasında `DEMO-`.

### Testler

```bash
cd apps/backend && dotnet test
```
