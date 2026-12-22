# EmailMarketing — самостоятельный email-маркетинг на C# (.NET 10)

Небольшое, но рабочее ядро email-рассылок, вдохновлённое моделью «кампания → рассылка → сегменты → очередь получателей» из Битрикса. Полностью на C#, без PHP и без зависимости от Битрикса. В комплекте — отдельный веб-модуль администрирования на ASP.NET Core MVC (Controllers + Views + ViewModels) и дашборд статистики.

[![Deploy to Render](https://render.com/images/deploy-to-render-button.svg)](https://render.com/deploy?repo=https://github.com/nikonline-oss/email_marketing)

## Что уже есть

- Кампании (контейнеры для рассылок) и их активация.
- Контакты с произвольными атрибутами, флагом отписки, чёрным списком и статусом согласия.
- Сегменты:
  - статические — состав задаётся вручную;
  - динамические — правила по `name`, `email`, `id`, `consent`, `unsubscribed`, `blacklisted` и `attr:<ключ>`.
- Шаблоны писем.
- Рассылки с персонализацией, сегментами включения/исключения, тестовой отправкой, планированием, паузой, продолжением и отменой.
- Очередь получателей с повторами при ошибках SMTP и защитой от дублей адресов.
- Фильтрация по чёрному списку, отпискам и согласию.
- Отправка через SMTP (`MailKit`).
- Трекинг открытий (пиксель 1×1), трекинг переходов по HTML-ссылкам через подписанный редирект и публичная ссылка отписки.
- Фоновый воркер и возможность запускать обработку очереди из своего планировщика.
- EF Core PostgreSQL-хранилище с таблицами `em_*` (Npgsql, нативные `timestamptz`).
- Minimal API для управления рассылками.
- Веб-модуль администрирования: дашборд, просмотр статистики, кампании, контакты, сегменты, шаблоны, рассылки, очередь получателей, тестовая отправка и запуск.
- Автообновление статусов рассылок, получателей и счётчиков без перезагрузки страницы: 3 секунды на карточке рассылки, 5 секунд в списках, дашборде и статистике. Индикатор показывает «Автообновление» или «Нет связи».
- Вход в веб-модуль с ролями `Admin`, `Marketer` и `Viewer`, управление пользователями и паролями.
- Редактируемые глобальные настройки: SMTP, отправитель, `PublicBaseUrl`, трекинг, согласие, лимиты очереди и фоновый воркер.
- Защита административного API общим ключом `X-Api-Key`.
- Точечное доверие самоподписанному SMTP-сертификату по его SHA-1 отпечатку.
- Готовый новогодний HTML-шаблон письма с текстовой версией и превью — в `docs/email-templates/`.
- 44 автотеста ядра, включая SQL-трансляцию динамических сегментов, in-process фасад и реальную отправку в тестовый SMTP-сервер на loopback. Веб-сценарии дополнительно проверены через HTTP и headless-браузер.
- Postman-коллекция `postman/EmailMarketing.postman_collection.json`: 52 запроса и 55 проверок, включая полный жизненный цикл рассылки, настройки, публичный трекинг и отписку.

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
│  ├─ EmailMarketing.AspNetCore/
│  │  ├─ Endpoints/          # MapEmailMarketingApi, группы эндпоинтов и публичные маршруты
│  │  ├─ Configuration/      # AddEmailMarketingApi
│  │  ├─ Errors/             # ProblemDetails
│  │  └─ Options/            # EmailMarketingApiOptions
│  ├─ EmailMarketing.EntityFrameworkCore/
│  │  ├─ Abstractions/       # ICampaignRepository, IContactRepository, ...
│  │  ├─ Configurations/     # IEntityTypeConfiguration и JSON-конвертеры
│  │  ├─ Errors/             # EmailMarketingException, EmailMarketingErrorKind
│  │  ├─ Models/             # сущности, enum'ы и SegmentMembership
│  │  ├─ Repositories/       # RepositoryBase<T>, EntityFrameworkRepositoryBase<T> и EF-репозитории
│  │  ├─ Segments/           # SegmentMatcher, SegmentField и SQL-трансляция правил
│  │  └─ EmailMarketingDbContext.cs
│  ├─ EmailMarketing.Api/    # API-хост + Dockerfile
│  └─ EmailMarketing.Web/    # MVC-админка + Dockerfile
│     ├─ Controllers/        # MVC-контроллеры по разделам
│     ├─ Controllers/Base/   # AppControllerBase, AuthorizedControllerBase, EmailMarketingControllerBase
│     ├─ ViewModels/         # ViewModel-и и базовые EditViewModelBase/ViewModelBase
│     ├─ Views/              # MVC Views по разделам + Shared
│     ├─ Clients/EmailMarketingApi/  # EmailMarketingApiClientBase + EmailMarketingApiClient
│     ├─ Models/Forms/       # формы страниц
│     ├─ Models/Statistics/  # строки статистики
│     ├─ Security/Authorization/  # роли, политики, claims
│     ├─ Security/Users/     # WebUser и файловое хранилище
│     ├─ Helpers/            # UI-подписи и форматирование
│     └─ Program.cs
├─ tests/EmailMarketing.Tests/
│  ├─ Core/                  # доменные тесты
│  ├─ Persistence/           # EF Core тесты
│  ├─ Smtp/                  # SMTP и сертификаты
│  ├─ Settings/              # runtime-настройки
│  └─ Infrastructure/        # TestHarness, InMemory-репозитории, SMTP-сервер
├─ postman/                  # коллекция и environment для Postman/Newman
├─ docs/screenshots/         # скриншоты веб-модуля
├─ docs/email-templates/     # готовые HTML/текстовые шаблоны писем
├─ render.yaml               # Render Blueprint: API + Web + PostgreSQL
├─ .dockerignore
├─ Directory.Build.props
└─ EmailMarketing.sln
```

### Как читать код

- **Направление зависимостей: API/Web → Core → EF.** Модели, enum'ы, интерфейсы репозиториев, исключения маркетинга, `SegmentMatcher` и SQL-трансляция сегментов перенесены в `EmailMarketing.EntityFrameworkCore`. Core зависит от EF-проекта и содержит команды, контракты, сервисы, `EmailMarketingClient`, настройки, SMTP и фоновый воркер; от ASP.NET Core он по-прежнему не зависит. EF-проект на Core не ссылается.
- **Контракты и in-process фасад — в Core.** Request/response-модели API и `EmailMarketingClient` лежат в `EmailMarketing.Core`, поэтому библиотеку можно использовать и без HTTP. API-хост и веб-клиент работают с теми же контрактами через HTTP.
- **HTTP API — тонкий слой.** Endpoint-группы и `MapEmailMarketingApi` лежат в `EmailMarketing.AspNetCore/Endpoints/`. Главный `MapEmailMarketingApi` только собирает группы; отдельных папок по ресурсам нет.
- **Динамические сегменты на PostgreSQL.** Правила транслируются в параметризованный SQL (`SegmentSqlFilterBuilder`), и фильтрация идёт в БД. `SegmentMatcher` остаётся эталонной семантикой, используется для валидации и как fallback для не-PostgreSQL провайдеров (SQLite в тестах).
- **Репозитории — по агрегатам и на наследовании.** Контракты и общий `RepositoryBase<TEntity>` лежат в EF-проекте. В продакшене его реализует `EntityFrameworkRepositoryBase<TEntity>` и конкретные EF-репозитории (`EntityFrameworkCampaignRepository` и т. д.). В тестовом проекте лежит `InMemoryRepositoryBase<TEntity>` и его наследники — тестовый double тех же агрегатных интерфейсов. Partial-классов в проекте нет.
- **Веб-слой — ASP.NET Core MVC.** Контроллеры наследуют `EmailMarketingControllerBase` → `AuthorizedControllerBase` → `AppControllerBase`. ViewModel-и разделов наследуют `ViewModelBase`, а модели редактирования — `EditViewModelBase`. HTTP-клиент наследует `EmailMarketingApiClientBase`.
- **Архитектура в целом — MVC с сервисным слоем** (его также называют многослойной/N-tier): `Controller → API client → API endpoint → Core service → repository → EF Core`. В тестах последний слой заменяется InMemory-реализациями тех же интерфейсов.
- **Веб-модуль — отдельный клиент API.** Контроллеры вызывают `EmailMarketingApiClient` и не работают с БД и воркером напрямую.
- **Поток запроса:** `endpoint → service → агрегатный репозиторий → EF Core` (в тестах — InMemory). Фоновая отправка: `EmailMarketingBackgroundService → MailingDispatcher → MailingService/MailingValidator/EmailTemplateRenderer → IEmailSender`.
- **Live-статусы на веб-страницах.** Браузер опрашивает только Web-эндпоинты `/Mailings/Statuses` и `/Mailings/Live/{id}`; Web-контроллер сам обращается к API с `X-Api-Key`, поэтому ключ не попадает в браузер. JS лежит в `wwwroot/js/live-status.js`, индикатор — в `Views/Shared/_LiveIndicator.cshtml`.
- **Namespaces корневые, но модели теперь в `EmailMarketing.EntityFrameworkCore`.** Сервисы, настройки и контракты остаются в `EmailMarketing.Core`, представления — в `EmailMarketing.Web.*`. Потребителям моделей нужен `using EmailMarketing.EntityFrameworkCore;`.
- Каждый сервис зависит только от нужных ему агрегатных интерфейсов: например, `MailingService` получает `IMailingRepository`, `IMailingRecipientRepository` и `IEmailTemplateRepository`.

## Быстрый запуск примера

Нужны .NET 10 SDK и PostgreSQL (пример проверен на PostgreSQL 18). Для примера создана база `email_marketing` и роль `email_marketing`:

```sql
CREATE ROLE email_marketing LOGIN PASSWORD 'change-me';
CREATE DATABASE email_marketing OWNER email_marketing;
```

Строка подключения задаётся в `ConnectionStrings:EmailMarketing` в `src/EmailMarketing.Api/appsettings.json`:

```json
"ConnectionStrings": {
  "EmailMarketing": "Host=localhost;Port=5432;Database=email_marketing;Username=email_marketing;Password=change-me;SSL Mode=Disable"
}
```

В репозитории секретов нет. Для локального запуска создайте `src/EmailMarketing.Api/appsettings.Development.json` (файл в `.gitignore`) с реальной строкой подключения и ключами, либо задайте `ConnectionStrings__EmailMarketing`, `EmailMarketing__ApiKey` и `EmailMarketing__ClickTrackingSigningKey` через окружение. В `src/EmailMarketing.Web/appsettings.Development.json` укажите тот же `EmailMarketingApi:ApiKey`:

```json
{
  "ConnectionStrings": {
    "EmailMarketing": "Host=localhost;Port=5432;Database=email_marketing;Username=email_marketing;Password=change-me;SSL Mode=Disable"
  },
  "EmailMarketing": {
    "ApiKey": "dev-api-key",
    "ClickTrackingSigningKey": "dev-click-signing-key"
  }
}
```

```json
{
  "EmailMarketingApi": {
    "ApiKey": "dev-api-key"
  }
}
```

```powershell
cd C:\Orlayta\projects\email-marketing

# необязательно: локальный SMTP-приёмник для писем
docker run -d --rm --name email-marketing-mailpit -p 1025:1025 -p 8025:8025 axllent/mailpit

# API
dotnet run --project src/EmailMarketing.Api

# во втором терминале — веб-модуль
dotnet run --project src/EmailMarketing.Web
```

- API: `http://localhost:5118`, OpenAPI: `http://localhost:5118/openapi/v1.json`.
- Веб-модуль: `http://localhost:5119`.
- Mailpit: `http://localhost:8025` (SMTP `localhost:1025`).

При первом запуске веб-модуля создаются учётные записи:

| Логин | Пароль | Роль |
|---|---|---|
| `admin` | `Admin123!` | Администратор |
| `manager` | `Manager123!` | Маркетолог |
| `viewer` | `Viewer123!` | Наблюдатель |

Пароли нужно сменить в разделе «Пользователи». Учётные записи хранятся в `src/EmailMarketing.Web/App_Data/users.json` в виде хешей, файл не входит в архив и игнорируется Git. Если задан `WebAuth:InitialAdminPassword` (или `WebAuth__InitialAdminPassword`) и файла пользователей ещё нет, вместо демонстрационных аккаунтов создаётся только `admin` с этим паролем.

Схема PostgreSQL создаётся автоматически в базе из `ConnectionStrings:EmailMarketing` при старте API. Пример настроен на SMTP `localhost:1025`; для реальной отправки измените секцию `EmailMarketing:Smtp` в `appsettings.json` API или глобальные настройки в веб-интерфейсе. Если SMTP недоступен, тестовая отправка вернёт `502`, а фоновые попытки попадут в лог и очередь повторов.

Административные методы API требуют заголовок `X-Api-Key`. Ключ задаётся в `EmailMarketing:ApiKey` API и в `EmailMarketingApi:ApiKey` веб-модуля; значения должны совпадать. В репозитории стоят заглушки, локальные значения задаются в `appsettings.Development.json` или через окружение.

Веб-модуль не обращается к БД и не запускает собственный воркер: он работает через HTTP API. Поэтому API должен быть запущен первым. Готовый сценарий запросов к API лежит в [`src/EmailMarketing.Api/EmailMarketing.Api.http`](src/EmailMarketing.Api/EmailMarketing.Api.http), а полный набор проверок — в [`postman/EmailMarketing.postman_collection.json`](postman/EmailMarketing.postman_collection.json).

## Бесплатный деплой на Render

В корне репозитория есть `render.yaml` и Dockerfile для API и веб-модуля. Кнопка **Deploy to Render** создаёт бесплатные web-сервисы API и Web, а также бесплатную PostgreSQL:

[![Deploy to Render](https://render.com/images/deploy-to-render-button.svg)](https://render.com/deploy?repo=https://github.com/nikonline-oss/email_marketing)

При создании Blueprint нужно заполнить значения SMTP и отправителя, помеченные `sync: false`. Для своего SMTP на Render можно использовать только платный web-сервис; бесплатный Render блокирует исходящие SMTP-порты `25`, `465` и `587`. Для бесплатного теста подойдёт SMTP-релей на порту `2525`, например Brevo: `smtp-relay.brevo.com`, порт `2525`, `UseStartTls=true`, `UseSsl=false`. Адрес отправителя должен быть подтверждён у провайдера.

После деплоя:

- публичный URL API и `EmailMarketing:PublicBaseUrl` для ссылок трекинга вычисляются из `RENDER_EXTERNAL_URL` автоматически;
- веб-модуль получает URL API и сгенерированный API-ключ через ссылки Render;
- пароль администратора веб-модуля генерируется в `WebAuth__InitialAdminPassword`; логин — `admin`, пароль нужно посмотреть в Environment веб-сервиса Render;
- API-ключ для административного API тоже генерируется и доступен в Environment API-сервиса;
- бесплатный Postgres действует 30 дней, а бесплатные web-сервисы засыпают после 15 минут без запросов; для стабильного тестирования трекинга сервис нужно держать активным;
- файл `email-marketing-settings.json` на Render не сохраняется между перезапусками, поэтому SMTP и остальные настройки задавайте через переменные окружения.

Для постоянного рабочего развёртывания используйте платный инстанс или VPS с разрешённым исходящим SMTP и постоянным хранилищем настроек.

## Веб-модуль администрирования

`src/EmailMarketing.Web` — отдельное ASP.NET Core MVC-приложение, только C#. Оно работает через HTTP API и не имеет собственного доступа к PostgreSQL или фонового воркера.

Что можно делать в интерфейсе:

- смотреть дашборд с количеством кампаний, рассылок, контактов, сегментов и шаблонов;
- открывать страницу статистики с агрегатами по кампаниям и рассылкам, доставкой, открытиями, переходами по ссылкам и отписками;
- создавать и редактировать кампании;
- вести базу контактов, менять согласие, отписку и чёрный список;
- собирать статические и динамические сегменты, редактировать правила и участников;
- создавать шаблоны писем и видеть их предпросмотр;
- создавать черновики рассылок, выбирать кампанию, шаблон, сегменты и отправителя;
- открывать карточку рассылки, смотреть очередь, историю попыток и ошибок;
- отправлять тестовое письмо, планировать, запускать, ставить на паузу, продолжать и отменять рассылку;
- администрировать пользователей и роли;
- редактировать глобальные настройки отправки, SMTP, очереди и фонового воркера;
- доверять конкретному самоподписанному SMTP-сертификату по SHA-1 отпечатку.

Адрес API и ключ доступа задаются в `src/EmailMarketing.Web/appsettings.json`:

```json
{
  "EmailMarketingApi": {
    "BaseUrl": "http://localhost:5118/",
    "ApiKey": "change-me-api-key"
  },
  "WebAuth": {
    "UsersFile": "App_Data/users.json"
  }
}
```

### Роли

- **Администратор** — полный доступ, включая «Настройки» и «Пользователи».
- **Маркетолог** — создание и редактирование кампаний, контактов, сегментов, шаблонов и рассылок, тестовая отправка и запуск.
- **Наблюдатель** — только просмотр дашборда, статистики, списков и карточек рассылок; кнопки создания и изменения скрыты, а обработчики действий дополнительно проверяют роль на сервере.

Изменение ролей и паролей применяется при следующем входе пользователя. Удалить себя или последнего администратора нельзя.

### Скриншоты

Скриншоты иллюстративные, на демонстрационных данных.

Вход в админку:

![Вход](docs/screenshots/login.png)

Дашборд:

![Дашборд](docs/screenshots/dashboard.png)

Статистика:

![Статистика](docs/screenshots/statistics.png)

Карточка рассылки:

![Карточка рассылки](docs/screenshots/mailing-details.png)

Редактор динамического сегмента:

![Редактор сегмента](docs/screenshots/segment-edit.png)

Глобальные настройки:

![Настройки](docs/screenshots/settings.png)

Пользователи и роли:

![Пользователи](docs/screenshots/users.png)

Дашборд наблюдателя (только просмотр):

![Дашборд наблюдателя](docs/screenshots/viewer-dashboard.png)

Поле «Доверенный сертификат SMTP (SHA-1 отпечаток)» нужно только для самоподписанного сертификата. Оно доверяет ровно одному сертификату, при этом имя хоста и срок действия всё ещё проверяются. Пустое поле возвращает обычную проверку цепочки. Если сертификат на сервере заменят, отпечаток нужно обновить.

Глобальные настройки хранятся в `src/EmailMarketing.Api/email-marketing-settings.json` и применяются без перезапуска API. Исключения: пути отписки, открытий и переходов, а также ключ подписи click-ссылок задаются только в `appsettings.json` API (они привязываются к маршрутам при запуске), а новый интервал опроса вступает в силу после текущего ожидания фонового воркера. Файл настроек может содержать SMTP-пароль, поэтому он исключён из Git и архива; пароль не возвращается API в интерфейс, значение ключа подписи click-ссылок в файл настроек не записывается (там может остаться пустое поле). Для production используйте HTTPS и штатное хранение секретов.

## Как интегрировать

### 1. Библиотека + EF Core PostgreSQL

```csharp
using EmailMarketing.AspNetCore;
using EmailMarketing.Core;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEmailMarketingEntityFrameworkCore(
    builder.Configuration.GetConnectionString("EmailMarketing")
        ?? throw new InvalidOperationException(
            "ConnectionStrings:EmailMarketing must contain a PostgreSQL connection string."),
    options => builder.Configuration.GetSection("EmailMarketing").Bind(options));

builder.Services.AddEmailMarketingApi();

var app = builder.Build();

await app.Services.InitializeEmailMarketingDatabaseAsync();

app.UseExceptionHandler();
app.MapEmailMarketingApi();

app.Run();
```

`InitializeEmailMarketingDatabaseAsync` — помощник для примера и небольших установок. В продакшене используйте штатные миграции EF Core; метод вызывает `EnsureCreated`, а он не обновляет уже существующую схему.

### 2. Без фонового воркера

```csharp
builder.Services.AddEmailMarketingEntityFrameworkCore(
    connectionString,
    options =>
    {
        options.EnableBackgroundWorker = false;
        // ...
    });
```

После этого очередь можно двигать из своего cron/worker:

```csharp
using var scope = serviceProvider.CreateScope();
var dispatcher = scope.ServiceProvider.GetRequiredService<MailingDispatcher>();
await dispatcher.ProcessDueAsync(cancellationToken);
```

Это удобно для serverless, Hangfire, Quartz или собственного Windows-сервиса. `SendNowAsync` при этом только готовит очередь и переводит рассылку в `Sending`; реальную отправку делает ваш вызов `ProcessDueAsync`.

### 3. Свои адаптеры

- **Почтовый транспорт** — зарегистрируйте свой `IEmailSender` вместо стандартного `SmtpEmailSender`.
- **Хранилище** — реализуйте агрегатные интерфейсы из `EmailMarketing.EntityFrameworkCore`: `ICampaignRepository`, `IContactRepository`, `ISegmentRepository`, `IEmailTemplateRepository`, `IMailingRepository` и `IMailingRecipientRepository`.
- **Проверка сегментов** — динамические сегменты фильтруются в PostgreSQL через `SegmentSqlFilterBuilder`, а для других провайдеров используется in-memory `SegmentMatcher`. Для запросов к внешней CRM оберните её в свой `ISegmentRepository.ResolveSegmentContactsAsync`.
- **Формулы и шаблоны** — текущий движок простой: токены `{{...}}` и автофутер. Если нужен свой движок, сформируйте итоговый `EmailMessage` самостоятельно и отправьте через `IEmailSender`.

Пример подмены отправителя:

```csharp
builder.Services.AddSingleton<IEmailSender, MyCompanyEmailSender>();
builder.Services.AddEmailMarketingCore(options => { /* ... */ });
```

### 4. Без HTTP

HTTP-пакет необязателен. Для встраивания в готовый C#-проект есть in-process фасад `EmailMarketingClient` (контракты лежат в `EmailMarketing.Core/Contracts/`):

```csharp
using var scope = serviceProvider.CreateScope();
var client = scope.ServiceProvider.GetRequiredService<EmailMarketingClient>();

var campaign = await client.CreateCampaignAsync(new CreateCampaignRequest("Newsletter"));
var contact = await client.CreateContactAsync(new CreateContactRequest("user@example.com", "Иван"));
```

`EmailMarketingClient` — scoped-обёртка над сервисами; `ProcessDueAsync` двигает очередь без hosted-service. Можно работать и напрямую с сервисами:

```csharp
var campaign = await campaignService.CreateAsync("Newsletter");
var segment = await segmentService.CreateAsync("Customers", null, SegmentKind.Static, null);
await segmentService.AddContactAsync(segment.Id, contactId);

var mailing = await mailingService.CreateAsync(new CreateMailingCommand(
    campaign.Id,
    templateId: null,
    name: "December",
    subject: "Привет, {{Name}}!",
    htmlBody: "<p>Новости для {{Attribute.city}}</p>",
    textBody: "Новости для {{Attribute.city}}",
    fromEmail: null,
    fromName: null,
    segments: [new MailingSegmentCommand(segment.Id, true)]));

await mailingService.SendNowAsync(mailing.Id);
await dispatcher.ProcessDueAsync();
```

### 5. Авторизация HTTP API

В API-примере административная группа защищена общим ключом `X-Api-Key` (проверка добавлена в `Program.cs`). В собственном хосте можно задать штатную политику:

```csharp
builder.Services.AddEmailMarketingApi(options =>
{
    options.AuthorizationPolicy = "EmailMarketingAdmin";
});
```

Публичные эндпоинты отписки, открытий и переходов остаются доступны без авторизации — их защищают случайные токены получателей, а click-редирект дополнительно подписывается HMAC. Ключ API и cookie-аутентификация веб-модуля — разные механизмы: ключ защищает backend, роли ограничивают действия пользователей в веб-интерфейсе.

### 6. Глобальные настройки

`AddEmailMarketingCore` регистрирует `EmailMarketingSettingsManager` и пустое хранилище настроек. Для хранения в JSON подключите файл и загрузите его при старте:

```csharp
builder.Services.AddEmailMarketingJsonSettings(
    Path.Combine(builder.Environment.ContentRootPath, "email-marketing-settings.json"));

var app = builder.Build();

await app.Services.GetRequiredService<EmailMarketingSettingsManager>().LoadAsync();
```

После этого `MapEmailMarketingApi()` добавляет `GET/PUT /api/email-marketing/settings`. Другой источник настроек можно реализовать через `IEmailMarketingSettingsStore`. Настройки применяются к уже работающим сервисам через общий объект `EmailMarketingOptions`; пути публичных эндпоинтов и `ClickTrackingSigningKey` остаются привязанными к конфигурации хоста, созданной при старте.

## Жизненный цикл рассылки

```text
Draft ──schedule──> Scheduled ──due──> Preparing ──queue built──> Sending ──> Sent
  └──────────────send-now──────────────────^                         │
                                                                    ├──> Paused ──resume──> Sending
                                                                    └──> Failed / Cancelled
```

- `SendNowAsync` проверяет кампанию и сегменты, затем переводит рассылку в `Sending` и сразу строит очередь. Письма отправляет фоновый воркер.
- `ProcessDueAsync` забирает запланированные рассылки с наступившим временем, строит очередь и отправляет готовые письма.
- При ошибке SMTP письмо возвращается в `Pending` с задержкой; после `MaxSendAttempts` получатель получает `Failed`.
- Если писем не осталось, но ни одно не отправлено, рассылка получает `Failed`.
- Отмена кооперативная: уже выполняющийся SMTP-вызов может завершиться, но оставшиеся `Pending`-получатели переводятся в `Skipped`.

## Модель данных

| Сущность | Назначение |
|---|---|
| `Campaign` | Кампания, таблица `em_campaigns`. Неактивная кампания блокирует запуск. |
| `Contact` | Получатель: email, имя, атрибуты, флаги, согласие. |
| `Segment` | Статический или динамический сегмент. |
| `EmailTemplate` | Шаблон темы и тела. |
| `Mailing` | Рассылка: тема, тело, отправитель, сегменты, статус, расписание. |
| `MailingRecipient` | Снимок получателя и строка очереди: статус, попытки, ошибка, открытие, переходы по ссылкам, отписка. |

Сегменты рассылки хранятся как JSON-поле `SegmentsJson` (inclusive/exclusive). Атрибуты контакта и правила динамического сегмента также хранятся в JSON-колонках.

## Плейсхолдеры

Поддерживаются:

```text
{{Name}}
{{Email}}
{{Attribute.city}}   // или {{Attr.city}}
{{UnsubscribeUrl}}
{{OpenPixelUrl}}
```

- Значения экранируются для HTML; кириллица сохраняется как есть.
- Если в HTML/тексте нет `{{UnsubscribeUrl}}`, движок добавит футер с отпиской из настроек.
- Если атрибут отсутствует, соответствующий токен заменяется пустой строкой.
- Неизвестный токен остаётся как есть.
- `PublicBaseUrl` обязательно должен быть абсолютным URL — иначе подготовка письма завершится ошибкой.
- HTML-ссылки `http/https` автоматически оборачиваются в подписанный click-URL; служебные токены и ссылки с другими схемами (`mailto:`, `tel:`, относительные) не трекаются.
- Тестовая отправка использует случайный токен, которого нет в БД, поэтому ссылки в тестовом письме не сработают. Для тестовых писем трекинг открытий и переходов отключён. Это нормально для проверки вёрстки.

## HTTP API

Базовый префикс по умолчанию: `/api/email-marketing`. Все методы ниже требуют заголовок `X-Api-Key`, если ключ задан в конфигурации примера.

### Кампании

| Метод | Путь | Действие |
|---|---|---|
| GET | `/campaigns` | Список кампаний |
| GET | `/campaigns/{id}` | Кампания |
| POST | `/campaigns` | Создать |
| PUT | `/campaigns/{id}` | Изменить имя, описание, активность |

### Контакты

| Метод | Путь | Действие |
|---|---|---|
| GET | `/contacts` | Список контактов |
| GET | `/contacts/{id}` | Контакт |
| POST | `/contacts` | Создать |
| PUT | `/contacts/{id}` | Изменить email, имя, атрибуты, отписку, чёрный список, согласие |

### Сегменты

| Метод | Путь | Действие |
|---|---|---|
| GET/POST | `/segments` | Список / создание |
| GET/PUT | `/segments/{id}` | Чтение / изменение |
| GET | `/segments/{id}/members` | Получатели сегмента |
| POST | `/segments/{id}/contacts/{contactId}` | Добавить контакт в статический сегмент |
| DELETE | `/segments/{id}/contacts/{contactId}` | Удалить контакт из статического сегмента |

Пример динамического сегмента:

```json
{
  "name": "Москва + подтверждённые",
  "kind": "Dynamic",
  "rules": [
    { "field": "attr:city", "operator": "Equals", "value": "Москва" },
    { "field": "consent", "operator": "Equals", "value": "Confirmed" }
  ]
}
```

Правила соединяются по логическому И. Пустой список правил у динамического сегмента = все контакты.

### Шаблоны

| Метод | Путь | Действие |
|---|---|---|
| GET/POST | `/templates` | Список / создание |
| GET/PUT | `/templates/{id}` | Чтение / изменение |

### Рассылки

| Метод | Путь | Действие |
|---|---|---|
| GET/POST | `/mailings` | Список / создание черновика |
| GET/PUT | `/mailings/{id}` | Чтение / изменение черновика |
| POST | `/mailings/{id}/schedule` | Запланировать |
| POST | `/mailings/{id}/send-now` | Запустить сейчас |
| POST | `/mailings/{id}/test` | Тестовая отправка |
| POST | `/mailings/{id}/pause` | Пауза |
| POST | `/mailings/{id}/resume` | Продолжить |
| POST | `/mailings/{id}/cancel` | Отменить |
| GET | `/mailings/{id}/statistics` | Статистика |
| GET | `/mailings/{id}/recipients` | Очередь получателей |

`GET /mailings/{id}/recipients` возвращает `publicToken` получателя — он используется Postman-коллекцией для проверки публичных ссылок открытия, перехода и отписки. Поле доступно только с API-ключом.

### Настройки

| Метод | Путь | Действие |
|---|---|---|
| GET/PUT | `/settings` | Чтение / изменение глобальных настроек |

Пароль SMTP не возвращается в GET; `PUT` с пустым паролем сохраняет текущий. `unsubscribePath`, `openTrackingPath`, `clickTrackingPath`, `clickTrackingSigningKey` и `ApiKey` в этот контракт не входят.

### Публичные эндпоинты

- `GET /email-marketing/unsubscribe?token=...` — отписка, возвращает HTML-страницу.
- `GET /email-marketing/open?token=...` — открытие, возвращает GIF 1×1.
- `GET /email-marketing/click?token=...&url=...&sig=...` — учитывает переход и делает 302-редирект на исходную ссылку. URL подписан HMAC-SHA256 ключом `ClickTrackingSigningKey`, поэтому endpoint нельзя использовать как открытый редирект с произвольным адресом.

Пути задаются через `EmailMarketing:UnsubscribePath`, `EmailMarketing:OpenTrackingPath` и `EmailMarketing:ClickTrackingPath` в `appsettings.json`; в веб-настройках они не редактируются, потому что конечные точки привязываются при старте API. Публичные эндпоинты можно отключить через `EmailMarketingApiOptions.MapPublicEndpoints = false` и реализовать страницы самостоятельно.

## Postman-тесты API

В `postman/` лежит готовая коллекция для сквозной проверки backend API:

- `postman/EmailMarketing.postman_collection.json` — 52 запроса, 55 проверок;
- `postman/EmailMarketing.postman_environment.json` — environment с `baseUrl`, `apiKey`, `clickSigningKey` и `clickTargetUrl`.

Покрытие: root/401, кампании, контакты, статические и динамические сегменты, шаблоны, черновики и полный жизненный цикл рассылки (schedule, pause, resume, cancel, test, send-now), получатели, статистика, настройки, публичные open/click/unsubscribe и проверка, что трекинг изменил контакт, статистику и получателя.

Как запустить:

1. Импортируйте collection и environment в Postman.
2. Укажите `baseUrl` (например, `http://localhost:5118`), `apiKey` и `clickSigningKey`. Последний должен совпадать с `EmailMarketing:ClickTrackingSigningKey` запущенного API.
3. Запустите **всю коллекцию** в порядке папок: `00 General` → `10 API` → `20 Public tracking` → `30 Verification` → `40 Restore settings`.
4. Коллекция сама временно отключает фоновый воркер через настройки, чтобы lifecycle-тесты были детерминированными, и восстанавливает настройки в последней папке. Если запуск прервался, выполните `40 Restore settings` вручную.
5. Для `POST /mailings/{id}/test` нужен рабочий SMTP. Для локального прогона подойдёт Mailpit.
6. Тесты создают данные и не удаляют их, потому что в API нет delete-эндпоинтов. Используйте тестовую БД; имена и email содержат уникальный `runId`.

Из командной строки:

```powershell
npx newman run postman/EmailMarketing.postman_collection.json `
  -e postman/EmailMarketing.postman_environment.json `
  --env-var baseUrl=http://localhost:5118 `
  --env-var apiKey=replace-with-api-key `
  --env-var clickSigningKey=replace-with-the-api-click-key
```

Подробнее — в [postman/README.md](postman/README.md).

## Конфигурация

Секция `EmailMarketing` в `appsettings.json`:

```json
{
  "EmailMarketingSettingsFile": "email-marketing-settings.json",
  "EmailMarketing": {
    "ApiKey": "change-me-api-key",
    "DefaultFromEmail": "noreply@example.com",
    "DefaultFromName": "Example",
    "AllowedFromEmails": ["noreply@example.com"],
    "PublicBaseUrl": "https://example.com",
    "UnsubscribePath": "/email-marketing/unsubscribe",
    "OpenTrackingPath": "/email-marketing/open",
    "OpenTrackingEnabled": true,
    "ClickTrackingPath": "/email-marketing/click",
    "ClickTrackingEnabled": true,
    "ClickTrackingSigningKey": "replace-with-a-long-random-secret",
    "RequireConsent": false,
    "EnableBackgroundWorker": true,
    "PollingInterval": "00:00:05",
    "RecipientsBatchSize": 50,
    "MaxSendAttempts": 3,
    "RetryDelay": "00:05:00",
    "Smtp": {
      "Host": "localhost",
      "Port": 1025,
      "UseStartTls": false,
      "UseSsl": false,
      "UserName": "",
      "Password": "",
      "TrustedCertificateThumbprint": "",
      "TimeoutSeconds": 60
    }
  }
}
```

- `AllowedFromEmails` — если список не пуст, отправитель обязан входить в него.
- `RequireConsent = true` — в очередь не попадут контакты со статусом согласия, отличным от `Confirmed`.
- `OpenTrackingEnabled = false` — пиксель открытия не добавляется.
- `ClickTrackingEnabled = false` — HTML-ссылки не оборачиваются в click-URL. Уже отправленные подписанные ссылки продолжают работать, пока ключ подписи доступен.
- `ClickTrackingSigningKey` — секрет HMAC-SHA256 для подписи click-ссылок. Обязателен при включённом click-трекинге. При смене ключа уже отправленные ссылки перестанут проходить проверку; значение ключа не возвращается API и не записывается в `email-marketing-settings.json`.
- `EnableBackgroundWorker = false` — фоновый цикл пропускает обработку очереди; переключатель можно менять на лету из веб-настроек. Для внешнего планировщика по-прежнему доступен `MailingDispatcher.ProcessDueAsync`.
- `PollingInterval` — период опроса очереди фоновым воркером.
- `RecipientsBatchSize` — размер порции при выборке получателей.
- `MaxSendAttempts` и `RetryDelay` — повторы при ошибках SMTP.
- `TrustedCertificateThumbprint` — необязательный SHA-1 отпечаток сертификата SMTP-сервера. Нужен для самоподписанного сертификата; проверяются точное совпадение отпечатка, имя хоста и срок действия. Не отключает TLS и не означает «доверять любому сертификату».
- `ApiKey` — общий ключ для административного API. Если он пустой, проверка ключа отключается; в рабочем режиме ключ должен быть задан и совпадать с ключом веб-модуля.
- `EmailMarketingSettingsFile` — путь к JSON-файлу сохранённых глобальных настроек. Файл переопределяет поля `EmailMarketing`, но не маршруты публичных эндпоинтов, не `ClickTrackingSigningKey` и не `ApiKey`; содержит SMTP-пароль, поэтому не должен попадать в Git.

## Что важно знать

- Очередь строится по снимку контакта: имя, email и атрибуты фиксируются при подготовке рассылки. Перед отправкой повторно проверяются только флаги отписки/чёрного списка/согласия.
- Один адрес попадает в очередь один раз, даже если он есть в нескольких сегментах.
- Исключающие сегменты имеют приоритет над включающими.
- Воркер рассчитан на один экземпляр приложения на одну БД. Для нескольких инстансов нужна внешняя блокировка/очередь; готового распределённого lease нет.
- При аварийном завершении процесса между `Preparing` и построением очереди рассылка может остаться в `Preparing`; автоматического восстановления по таймауту нет.
- SMTP-соединение открывается на каждое письмо — это простое решение для умеренных объёмов.
- Самоподписанный SMTP-сертификат не проходит стандартную проверку цепочки. Укажите его SHA-1 отпечаток в поле настроек «Доверенный сертификат SMTP»; после замены сертификата отпечаток нужно обновить.
- Повторная отправка после сбоя процесса возможна: гарантия доставки — at-least-once. Если процесс упал между принятием письма SMTP-сервером и сохранением статуса, письмо может уйти повторно.
- Списки контактов, рассылок и получателей возвращаются целиком, без пагинации.
- Визуального блочного конструктора писем нет: веб-модуль позволяет редактировать HTML/текст и видеть предпросмотр, а API принимает готовый HTML и подставляет токены.
- Нет цепочек из нескольких писем с задержками, триггерных сценариев по событиям, double opt-in-подтверждения согласия (статус согласия только фильтруется), вложений, A/B-тестов, обработки bounce-писем и фильтров по времени отправки. Это следующие кандидаты на развитие.
- Click-трекинг хранит уникальных перешедших получателей и общее число переходов; разбивки по конкретным URL нет. Некоторые почтовые сканеры и прокси могут открывать ссылки заранее, поэтому счётчики открытий и переходов стоит считать приближёнными.
- Веб-модуль использует cookie-аутентификацию, роли и локальный файл пользователей. Внешний SSO/OIDC и самостоятельная регистрация пользователей отсутствуют.
- Административный API защищён общим ключом `X-Api-Key`; корневой endpoint, OpenAPI и публичные ссылки отписки/трекинга по дизайну открыты. Click-редирект дополнительно защищён подписью HMAC, чтобы его нельзя было использовать для произвольных редиректов. Для production добавьте HTTPS и штатное управление секретами.
- Сервисы используют `ILogger<T>`. В ASP.NET Core и Generic Host логирование уже подключено; при сборке контейнера вручную добавьте `services.AddLogging()`.
- Пароли пользователей хранятся как хеши `PasswordHasher` в `src/EmailMarketing.Web/App_Data/users.json`, SMTP-пароль — в `src/EmailMarketing.Api/email-marketing-settings.json`. Оба файла исключены из Git и архива.
- Пароль PostgreSQL в `ConnectionStrings:EmailMarketing`, `ApiKey` и SMTP-пароли не должны попадать в репозиторий. В примере SMTP-пароль пустой; для реального SMTP и БД используйте переменные окружения (`ConnectionStrings__EmailMarketing`) или секреты.
- Для строгой одноклик-отписки нужен `POST` и заголовок `List-Unsubscribe-Post`; сейчас используется GET-ссылка.

## Проверка и тесты

```powershell
dotnet build EmailMarketing.sln
dotnet test
```

Тесты покрывают:

- персонализацию и HTML-экранирование;
- подстановку атрибутов и футера;
- статические и динамические сегменты;
- SQL-трансляцию правил динамических сегментов;
- `EmailMarketingClient` (in-process фасад);
- фильтрацию очереди, повторы, паузу, продолжение, отмену;
- отмену во время доставки;
- открытия, переходы по подписанным ссылкам и отписку;
- EF Core и JSON-поля (unit-тесты репозитория используют SQLite in-memory);
- модели, enum'ы и контракты репозиториев из `EmailMarketing.EntityFrameworkCore`;
- сервисные сценарии через тестовые InMemory-репозитории (лежат в тестовом проекте);
- регистрацию всех агрегатных репозиториев в DI;
- реальную SMTP-отправку в тестовый SMTP-сервер на loopback;
- runtime-настройки, общий объект опций и JSON-хранилище настроек;
- проверку самоподписанного SMTP-сертификата по SHA-1 отпечатку.

Веб-модуль дополнительно проверен через HTTP и headless-браузер: рендер страниц, создание кампании, контактов, статического и динамического сегментов, шаблона и рассылки через формы, тестовая отправка, запуск, статистика и переход по подписанной click-ссылке; вход под всеми ролями, запрет редактирования и настроек для наблюдателя, создание/редактирование/удаление пользователя, сохранение глобальных настроек, проверка API-ключа.

Backend API дополнительно проверен Postman-коллекцией через Newman: 52 запроса и 55 проверок, включая полный жизненный цикл, настройки и публичный трекинг. Инструкция — в разделе «Postman-тесты API» и в [postman/README.md](postman/README.md).

## Инструкция / грабли

- Модели, enum'ы, контракты репозиториев, `EmailMarketingException`/`EmailMarketingErrorKind`, `SegmentMatcher` и SQL-трансляция сегментов лежат в `EmailMarketing.EntityFrameworkCore`, а не в Core. Направление зависимостей: `API/Web → Core → EF`; EF-проект на Core ссылаться не должен. Не добавляйте `using EmailMarketing.Core;` в файлы EF-проекта.
- Динамические сегменты на PostgreSQL фильтруются в БД через `SegmentSqlFilterBuilder`; на других провайдерах — в памяти через `SegmentMatcher`. При добавлении поля или оператора обновите `SegmentField`, `SegmentMatcher` и `SegmentSqlFilterBuilder`, иначе семантика PostgreSQL и fallback разойдётся. `Contact.Attributes` пока хранится в `AttributesJson` как текст и кастуется к `jsonb`; при переходе на `jsonb`/GIN-индекс согласуйте SQL-трансляцию и схему.
- Вся DI-регистрация и инициализация БД лежат в `EmailMarketing.Core/Configuration`: `AddEmailMarketingCore`, `AddEmailMarketingEntityFrameworkCore`, `InitializeEmailMarketingDatabaseAsync`, `AddEmailMarketingJsonSettings`. В EF-проекте нет папки `Configuration`; там только `Configurations/` с `IEntityTypeConfiguration`.
- Все API-контракты лежат в `EmailMarketing.Core/Contracts/` и используются и API, и in-process фасадом. Все endpoint-классы и `MapEmailMarketingApi` — в `EmailMarketing.AspNetCore/Endpoints/`. Не возвращайте `Contracts` в AspNetCore и ресурсные папки `Campaigns/`, `Contacts/` и т. п.
- Postman-коллекция лежит в `postman/`; при добавлении HTTP-эндпоинта добавляйте запрос и проверки в неё. Коллекция меняет `EnableBackgroundWorker` и восстанавливает настройки в конце, поэтому используйте тестовое окружение и запускайте её целиком.
- В Razor-формах, если у `input`/`select` задан явный `id`, у `<label>` нельзя оставлять `asp-for`: tag helper сгенерирует `for` по имени модели, и он не совпадёт с `id`. Используйте `for="ваш-id"`. Для `readonly`-полей в режиме редактирования сохраняйте тот же `id`, который ожидает label. Это устраняет предупреждение DevTools `Incorrect use of <label for=FORM_ELEMENT>`.
- Live-статусы: один poller на страницу (JS ищет `[data-mailing-live]` или `[data-mailings-live]`); адаптивный интервал задаётся через `data-live-interval`. При добавлении нового статуса или действия обновите `data-action` в Razor и карту `toggleAction(...)` в `wwwroot/js/live-status.js`. Не дублируйте `data-mailings-live` на нескольких контейнерах одной страницы. Опрос приостанавливается в скрытой вкладке.
- Namespace моделей — `EmailMarketing.EntityFrameworkCore`. В Core, AspNetCore, Web и тестах он подключён через `GlobalUsings.cs`; в Razor-представлениях — через `_ViewImports.cshtml`. Полностью квалифицированные ссылки вида `EmailMarketing.Core.Campaign` больше не компилируются.
- После переноса типов между проектами обязательно запускайте `dotnet clean` перед `dotnet build`. Инкрементальная сборка может использовать старые `bin`/`obj` и показать успешный результат, хотя чистый проект не собирается.
- Версии `Microsoft.Extensions.*` в Core должны быть не ниже версий, которые приходят через EF Core (сейчас 10.0.15), иначе restore падает с NU1605.
- `EnsureCreated` создаёт схему PostgreSQL только в пустой базе и не меняет существующую. Для будущих изменений модели переходите на EF Core-миграции; текущая схема уже содержит `ClickedAt`/`ClickCount`. Старая SQLite-база из ранних версий больше не используется.
- В PostgreSQL даты хранятся как `timestamptz`. Npgsql принимает для этого типа только `DateTimeOffset` с нулевым смещением (UTC), поэтому `MailingService.ScheduleAsync` нормализует пользовательскую дату через `ToUniversalTime()`. Любой новый пользовательский `DateTimeOffset` перед записью тоже нужно приводить к UTC. Для SQLite-тестов репозитория используется сортируемый `long` через конвертер, включаемый только для SQLite-провайдера.
- `PublicBaseUrl` должен указывать на внешне доступный адрес. Иначе ссылки отписки, открытий и переходов будут вести на `localhost`.
- `SendNowAsync` асинхронен: без запущенного воркера рассылка останется в `Sending`. Это ожидаемое поведение для внешнего планировщика.
- Если `AddEmailMarketingCore` используется напрямую, без `AddEmailMarketingEntityFrameworkCore`, нужно самостоятельно зарегистрировать все шесть агрегатных интерфейсов репозиториев.
- При регистрации собственного `IEmailSender` используйте `AddSingleton`/`AddScoped` до или после `AddEmailMarketingCore`; стандартная регистрация использует `TryAdd` и не перезапишет ваш адаптер.
- API-пример намеренно не содержит CORS. Для SPA/внешнего фронта добавьте CORS и собственную авторизацию.
- Веб-модуль — отдельный процесс: сначала запускайте `EmailMarketing.Api`, затем `EmailMarketing.Web`. Он не должен запускать собственный фоновый воркер или открывать PostgreSQL напрямую, иначе возможны дубли отправки.
- Локальные `appsettings.Development.json` и `email-marketing-settings.json` не должны попадать в publish: в `EmailMarketing.Api.csproj` и `EmailMarketing.Web.csproj` для них задан `CopyToPublishDirectory="Never"`, а `.dockerignore` их исключает. Не удаляйте эти правила — иначе локальные ключи и строка подключения окажутся на сервере.
- Если API запущен не на `http://localhost:5118`, поправьте `EmailMarketingApi:BaseUrl` в `appsettings.json` веб-модуля.
- Веб-модуль использует локальные Bootstrap, jQuery и jQuery Validation из `wwwroot/lib` — работает без CDN.
- Глобальные настройки применяются без перезапуска API, кроме путей отписки/открытий/переходов и ключа подписи click-ссылок (они привязаны к маршрутам при старте и задаются в `appsettings.json`), а также нового интервала опроса (вступает в силу после текущего ожидания воркера).
- На странице рассылки время в поле планирования трактуется в часовом поясе сервера, на котором запущен веб-модуль.
- Ключ API должен совпадать в `appsettings.json` API и веб-модуля; при смене ключа перезапустите оба процесса.
- Если удалить `App_Data/users.json`, при следующем запуске веб-модуля снова будут созданы демонстрационные пользователи с паролями по умолчанию.
- Новый HTTP-ресурс добавляйте так: контракт — в `EmailMarketing.Core/Contracts/<Resource>Contracts.cs`, группу эндпоинтов — в `EmailMarketing.AspNetCore/Endpoints/<Resource>Endpoints.cs`, подключение группы — в `Endpoints/EmailMarketingEndpointRouteBuilderExtensions.cs`. Метод репозитория — в соответствующий EF-репозиторий и его интерфейс (при необходимости — в тестовый InMemory-аналог), форму — в `EmailMarketing.Web/Models/Forms`, метод веб-клиента — в `EmailMarketingApiClient`, контроллер — в `EmailMarketing.Web/Controllers`, ViewModel — в `EmailMarketing.Web/ViewModels`, запрос и проверки — в Postman-коллекцию. Namespaces остались корневыми, но модели и контракты репозиториев теперь находятся в `EmailMarketing.EntityFrameworkCore`.
