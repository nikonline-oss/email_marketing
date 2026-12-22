# EmailMarketing — встраиваемое ядро + тестовые Backend и React-клиент

Небольшое, но рабочее ядро email-рассылок, вдохновлённое моделью «кампания → рассылка → сегменты → очередь получателей» из Битрикса. Полностью на C#, без PHP и без зависимости от Битрикса.

Ядро встраивается в любой C#-процесс. Для проверки и ручного тестирования в репозитории есть два отдельных проекта:

- `EmailMarketing.Backend` — HTTP API на ASP.NET Core, который использует библиотеку Core/EF;
- `EmailMarketing.Frontend` — React + Vite тестовый клиент, который работает с backend по HTTP.

Старая MVC-админка удалена. Backend защищает административные методы заголовком `X-Api-Key`; frontend не показывает и не хранит этот ключ — его подставляет dev-прокси Vite или nginx на стороне сервера.

## Что уже есть

- Кампании, контакты с атрибутами, статические и динамические сегменты, шаблоны и рассылки.
- Очередь получателей с повторами, паузой, продолжением и отменой.
- Персонализация, автофутер отписки, открытия, переходы по подписанным ссылкам и отписка.
- Фоновый воркер и ручной `ProcessDueAsync`.
- PostgreSQL/EF Core с таблицами `em_*` и нативными `timestamptz`.
- In-process фасад `EmailMarketingClient` для встраивания без HTTP.
- Backend API с `X-Api-Key`, OpenAPI и публичными ссылками трекинга.
- React/Vite-клиент для ручной проверки API.
- Postman-коллекция: 52 запроса и 55 проверок.
- 44 .NET-теста.

## Структура

```text
projects/email-marketing/
├─ src/
│  ├─ EmailMarketing.Core/
│  │  ├─ Abstractions/       # IEmailSender
│  │  ├─ Commands/           # команды сервисов
│  │  ├─ Common/             # email-адреса, текстовые правила, токены
│  │  ├─ Configuration/      # AddEmailMarketingCore / EF registration + DB init / JsonSettings
│  │  ├─ Contracts/          # DTO API/фасада, EmailMessage, EmailRenderRequest, RenderedEmail
│  │  ├─ Errors/             # EmailDeliveryException
│  │  ├─ Options/            # EmailMarketingOptions, SmtpOptions
│  │  ├─ Services/           # сервисы, EmailMarketingClient, очередь, рендер, tracking
│  │  ├─ Settings/           # менеджер и хранилища runtime-настроек
│  │  ├─ Smtp/               # SMTP-отправка и pinning сертификата
│  │  └─ Workers/            # фоновый воркер
│  ├─ EmailMarketing.EntityFrameworkCore/
│  │  ├─ Abstractions/       # ICampaignRepository, IContactRepository, ...
│  │  ├─ Configurations/     # IEntityTypeConfiguration и JSON-конвертеры
│  │  ├─ Errors/             # EmailMarketingException, EmailMarketingErrorKind
│  │  ├─ Models/             # сущности, enum'ы и SegmentMembership
│  │  ├─ Repositories/       # RepositoryBase<T>, EntityFrameworkRepositoryBase<T> и EF-репозитории
│  │  ├─ Segments/           # SegmentMatcher, SegmentField и SQL-трансляция правил
│  │  └─ EmailMarketingDbContext.cs
│  ├─ EmailMarketing.Backend/ # ASP.NET Core test API, endpoints, public tracking, Dockerfile
│  └─ EmailMarketing.Frontend/ # React + Vite test client
├─ tests/EmailMarketing.Tests/
│  ├─ Core/                  # доменные тесты и EmailMarketingClient
│  ├─ Persistence/           # EF Core и SQL-трансляция
│  ├─ Smtp/                  # SMTP и сертификаты
│  ├─ Settings/              # runtime-настройки
│  └─ Infrastructure/        # TestHarness, InMemory-репозитории, SMTP-сервер
├─ postman/                  # Postman collection + environment
├─ docs/email-templates/     # готовые HTML/текстовые шаблоны писем
├─ render.yaml               # Render Blueprint для Backend + PostgreSQL
├─ .dockerignore
├─ Directory.Build.props
└─ EmailMarketing.sln
```

## Как читать код

- **Направление зависимостей:** `Backend → Core → EF`; frontend не зависит от C#-проектов и общается с Backend по HTTP.
- **Core** не зависит от ASP.NET Core. Контракты API лежат в `EmailMarketing.Core/Contracts/` и одновременно используются HTTP-эндпоинтами и in-process фасадом.
- **Репозитории** наследуют `RepositoryBase<TEntity>` и `EntityFrameworkRepositoryBase<TEntity>`. В тестах используются `InMemoryRepositoryBase<TEntity>` и его наследники.
- **Динамические сегменты на PostgreSQL** транслируются в параметризованный SQL (`SegmentSqlFilterBuilder`), поэтому в память приложения попадают только подходящие контакты. `SegmentMatcher` остаётся эталонной семантикой и fallback для SQLite.
- **Backend** — отдельный процесс. Он запускает фоновый воркер, владеет `email-marketing-settings.json`, проверяет `X-Api-Key` и отдаёт `/api/email-marketing`, `/email-marketing` и `/openapi`.
- **Frontend** — отдельный React/Vite-процесс. В dev-режиме проксирует `/api` и `/email-marketing` на `http://localhost:5118`, поэтому CORS не нужен.
- **API key** не вводится в интерфейсе и не хранится в браузере. Dev-прокси Vite читает `EMAIL_MARKETING_API_KEY` из `.env` и добавляет `X-Api-Key`; в production nginx добавляет заголовок к `/api/email-marketing`. Ключ остаётся в серверной конфигурации.

## Быстрый запуск

Нужны .NET 10 SDK, PostgreSQL (проверено на PostgreSQL 18) и Node.js 22+ для frontend.

### 1. База данных

```sql
CREATE ROLE email_marketing LOGIN PASSWORD 'change-me';
CREATE DATABASE email_marketing OWNER email_marketing;
```

Для локального запуска создайте `src/EmailMarketing.Backend/appsettings.Development.json` (файл в `.gitignore`):

```json
{
  "ConnectionStrings": {
    "EmailMarketing": "Host=localhost;Port=5432;Database=email_marketing;Username=email_marketing;Password=change-me;SSL Mode=Disable"
  },
  "EmailMarketing": {
    "ApiKey": "local-email-marketing-api-key",
    "ClickTrackingSigningKey": "replace-with-a-long-random-secret",
    "PublicBaseUrl": "http://localhost:5118"
  },
  "EmailMarketingSettingsFile": "email-marketing-settings.json"
}
```

Для реального SMTP можно создать `src/EmailMarketing.Backend/email-marketing-settings.json` или задать `EmailMarketing:Smtp` в конфигурации. Для локального теста подойдёт Mailpit.

### 2. Backend

```powershell
dotnet run --project src/EmailMarketing.Backend
```

- API: `http://localhost:5118/api/email-marketing`
- OpenAPI (Development): `http://localhost:5118/openapi/v1.json`
- Публичные ссылки: `/email-marketing/open`, `/click`, `/unsubscribe`

### 3. Frontend

```powershell
cd src/EmailMarketing.Frontend
npm install
npm run dev
```

Откройте `http://localhost:5173`. Frontend не спрашивает API-ключ: в dev-режиме его подставляет Vite-прокси из `EMAIL_MARKETING_API_KEY`. Интерфейс повторяет оформление старой MVC-админки, но работает через новый backend API. Frontend умеет:

- смотреть дашборд, статистику и списки;
- создавать кампании и контакты;
- менять согласие, отписку и чёрный список;
- создавать статические и динамические сегменты, добавлять и удалять контакты;
- создавать шаблоны;
- создавать рассылки, запускать тест/сейчас, ставить на паузу, продолжать и отменять;
- смотреть статистику и получателей;
- редактировать глобальные настройки, SMTP, очередь и фоновый воркер.

Для production-сборки:

```powershell
npm run build
```

## Postman-тесты

Файлы:

- `postman/EmailMarketing.postman_collection.json` — 52 запроса, 55 проверок;
- `postman/EmailMarketing.postman_environment.json` — `baseUrl`, `apiKey`, `clickSigningKey`, `clickTargetUrl`;
- `postman/README.md` — инструкция.

Импортируйте collection и environment, заполните `baseUrl` (обычно `http://localhost:5118`), `apiKey` и `clickSigningKey` и запустите всю коллекцию по порядку папок. Коллекция создаёт тестовые данные, временно отключает воркер и восстанавливает настройки в конце.

```powershell
npx newman run postman/EmailMarketing.postman_collection.json `
  -e postman/EmailMarketing.postman_environment.json `
  --env-var baseUrl=http://localhost:5118 `
  --env-var apiKey=replace-with-api-key `
  --env-var clickSigningKey=replace-with-click-key
```

## Backend API

Префикс: `/api/email-marketing`. Административные методы требуют `X-Api-Key`, если ключ задан.

- Кампании: `GET/POST /campaigns`, `GET/PUT /campaigns/{id}`
- Контакты: `GET/POST /contacts`, `GET/PUT /contacts/{id}`
- Сегменты: `GET/POST /segments`, `GET/PUT /segments/{id}`, `GET /segments/{id}/members`, `POST/DELETE /segments/{id}/contacts/{contactId}`
- Шаблоны: `GET/POST /templates`, `GET/PUT /templates/{id}`
- Рассылки: `GET/POST /mailings`, `GET/PUT /mailings/{id}`, `POST /mailings/{id}/schedule|send-now|test|pause|resume|cancel`, `GET /mailings/{id}/statistics|recipients`
- Настройки: `GET/PUT /settings`

`GET /mailings/{id}/recipients` возвращает `publicToken` — его используют Postman-тесты для публичных ссылок.

Публичные эндпоинты (без API-ключа):

- `GET /email-marketing/unsubscribe?token=...`
- `GET /email-marketing/open?token=...` — GIF 1×1
- `GET /email-marketing/click?token=...&url=...&sig=...` — 302 на подписанный URL

## Как встроить ядро в свой проект

```csharp
using EmailMarketing.Core;

builder.Services.AddEmailMarketingEntityFrameworkCore(
    connectionString,
    options => builder.Configuration.GetSection("EmailMarketing").Bind(options));

builder.Services.AddEmailMarketingJsonSettings(settingsPath);

var app = builder.Build();
await app.Services.InitializeEmailMarketingDatabaseAsync();
await app.Services.GetRequiredService<EmailMarketingSettingsManager>().LoadAsync();
```

`AddEmailMarketingEntityFrameworkCore` регистрирует DbContext, репозитории, сервисы, `EmailMarketingClient` и hosted-service воркера.

```csharp
using var scope = serviceProvider.CreateScope();
var client = scope.ServiceProvider.GetRequiredService<EmailMarketingClient>();

var campaign = await client.CreateCampaignAsync(new CreateCampaignRequest("Welcome"));
var contact = await client.CreateContactAsync(new CreateContactRequest("user@example.com", "Иван"));
var segment = await client.CreateSegmentAsync(new CreateSegmentRequest("Подписчики", null, SegmentKind.Static));
await client.AddContactToSegmentAsync(segment.Id, contact.Id);
```

Если нужен запуск без Generic Host/ASP.NET Core, используйте `client.ProcessDueAsync()` или вызывайте `MailingDispatcher.ProcessDueAsync()` из своего планировщика.

Сервисы можно использовать напрямую без `EmailMarketingClient`. Свои адаптеры подключаются через `IEmailSender`, агрегатные репозитории и `IEmailMarketingSettingsStore`.

## Динамические сегменты

Поля: `name`, `email`, `id`, `consent`/`consentstatus`, `unsubscribed`, `blacklisted`, `attr:<ключ>` и `attribute:<ключ>`.

Операторы: `Equals`, `NotEquals`, `Contains`, `StartsWith`, `EndsWith`, `Exists`, `NotExists`.

На PostgreSQL фильтрация идёт в БД через `SegmentSqlFilterBuilder`; `SegmentMatcher` используется для валидации правил, SQLite-тестов и fallback для не-PostgreSQL провайдеров. Атрибутные ключи в SQL сравниваются без учёта регистра через `jsonb_each_text`.

## Жизненный цикл рассылки

```text
Draft ──schedule──> Scheduled ──due──> Preparing ──queue built──> Sending ──> Sent
  └──────────────send-now──────────────────^                         │
                                                                     ├──> Paused ──resume──> Sending
                                                                     └──> Failed / Cancelled
```

`SendNowAsync` готовит очередь и переводит рассылку в `Sending`. Письма отправляет воркер или `ProcessDueAsync`. При ошибке SMTP получатель возвращается в `Pending` с задержкой; после `MaxSendAttempts` — `Failed`.

## Конфигурация

Секция `EmailMarketing` в `src/EmailMarketing.Backend/appsettings.json`:

- `ApiKey` — ключ для `X-Api-Key`;
- `ClickTrackingSigningKey` — секрет HMAC для click-ссылок;
- `PublicBaseUrl` — внешний адрес backend для ссылок трекинга;
- `AllowedFromEmails`, `DefaultFromEmail`, `DefaultFromName`;
- `OpenTrackingEnabled`, `ClickTrackingEnabled`, `RequireConsent`;
- `EnableBackgroundWorker`, `PollingInterval`, `RecipientsBatchSize`, `MaxSendAttempts`, `RetryDelay`;
- `Smtp` — хост, порт, TLS/SSL, логин, пароль, отпечаток сертификата.

Локальные `appsettings.Development.json` и `email-marketing-settings.json` исключены из Git, Docker-контекста и publish (`CopyToPublishDirectory="Never"`).

## Проверка и тесты

```powershell
dotnet build EmailMarketing.sln
dotnet test
```

.NET-тесты покрывают персонализацию, сегменты, очередь, повторы, паузу/отмену, трекинг, EF Core, SQL-трансляцию сегментов, `EmailMarketingClient`, SMTP через loopback, runtime-настройки и SHA-1 pinning сертификата.

Postman-коллекция проверяет backend через HTTP: все CRUD-разделы, рассылки, настройки, публичный трекинг и отписку. Проверено через Newman: 52/52 запроса, 55/55 проверок, 0 ошибок.

## Инструкция / грабли

- `EmailMarketing.Core` не ссылается на ASP.NET Core. HTTP-слой находится в `EmailMarketing.Backend`.
- Контракты API лежат в `EmailMarketing.Core/Contracts/`; не возвращайте отдельную папку Contracts в Backend.
- Для добавления HTTP-ресурса: контракт в Core/Contracts, endpoint в Backend/Endpoints, метод в Core/сервисе и `EmailMarketingClient`, запрос и проверки в Postman.
- Backend должен запускаться раньше frontend. В dev-режиме Vite проксирует API на `localhost:5118`.
- `X-Api-Key` должен совпадать в Backend, nginx/Vite-прокси и Postman. Frontend сам ключ не передаёт и не показывает.
- Postman-коллекция меняет `EnableBackgroundWorker` и создаёт тестовые данные; запускайте её на тестовой БД и целиком.
- Для динамических сегментов на PostgreSQL запросы параметризованы; при добавлении поля или оператора обновите `SegmentField`, `SegmentMatcher` и `SegmentSqlFilterBuilder`.
- `InitializeEmailMarketingDatabaseAsync` использует `EnsureCreated` и не обновляет существующую схему. Для production добавьте EF-миграции.
- `PublicBaseUrl` должен быть внешне доступен, иначе ссылки трекинга будут вести на localhost.
- `SendNowAsync` без воркера оставляет рассылку в `Sending`; для внешнего планировщика используйте `ProcessDueAsync`.
- Публичные ссылки отписки/трекинга открыты по дизайну; click-ссылка защищена HMAC. Для production используйте HTTPS.
- Frontend — тестовый клиент, не production-админка: в браузере нет формы API-ключа и нет самого ключа. Доступ к API обеспечивает прокси.
- Старый дизайн/интерфейс во frontend — это только Bootstrap и CSS из прежней админки; MVC-контроллеры и Razor-вьюхи не возвращены.
- `EMAIL_MARKETING_API_KEY` используется только dev-прокси Vite и не экспортируется в браузер: у переменной нет префикса `VITE_`. Для production ключ должен быть в конфигурации nginx/прокси; production-сборка frontend ключ не содержит.
- После правок frontend пересобирайте `npm run build` и обновляйте статику (`/var/www/email-marketing` на тестовом сервере); backend при этом перезапускать не нужно.
