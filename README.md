# EmailMarketing — встраиваемое ядро email-маркетинга на C# (.NET 10)

Небольшое, но рабочее ядро email-рассылок, вдохновлённое моделью «кампания → рассылка → сегменты → очередь получателей» из Битрикса. Полностью на C#, без PHP и без зависимости от Битрикса.

Ядро встраивается в любой C#-процесс: ASP.NET Core, Generic Host, консоль, Windows-сервис или desktop-приложение. Отдельного HTTP API больше нет. В комплекте — пример веб-модуля администрирования на ASP.NET Core MVC, который использует ядро в том же процессе через `EmailMarketingClient` и сам поднимает публичные ссылки отписки/трекинга.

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
- Фоновый воркер и ручной `ProcessDueAsync` для своего планировщика.
- EF Core PostgreSQL-хранилище с таблицами `em_*` (Npgsql, нативные `timestamptz`).
- Встраиваемый фасад `EmailMarketingClient` с асинхронными методами для кампаний, контактов, сегментов, шаблонов, рассылок и настроек.
- Пример веб-модуля: дашборд, статистика, кампании, контакты, сегменты, шаблоны, рассылки, очередь получателей, тестовая отправка и запуск.
- Автообновление статусов рассылок, получателей и счётчиков без перезагрузки страницы: 3 секунды на карточке рассылки, 5 секунд в списках, дашборде и статистике.
- Вход в веб-модуль с ролями `Admin`, `Marketer` и `Viewer`, управление пользователями и паролями.
- Редактируемые глобальные настройки: SMTP, отправитель, `PublicBaseUrl`, трекинг, согласие, лимиты очереди и фоновый воркер.
- Точечное доверие самоподписанному SMTP-сертификату по его SHA-1 отпечатку.
- Готовый новогодний HTML-шаблон письма с текстовой версией и превью — в `docs/email-templates/`.
- 44 автотеста, включая in-process фасад, репозитории, SQL-трансляцию сегментов и реальную отправку в тестовый SMTP-сервер на loopback.

## Структура

```text
projects/email-marketing/
├─ src/
│  ├─ EmailMarketing.Core/
│  │  ├─ Abstractions/       # IEmailSender
│  │  ├─ Commands/           # команды сервисов
│  │  ├─ Common/             # email-адреса, текстовые правила, токены
│  │  ├─ Configuration/      # AddEmailMarketingCore / EF registration + DB init / JsonSettings
│  │  ├─ Contracts/          # DTO фасада, EmailMessage, EmailRenderRequest, RenderedEmail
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
│  └─ EmailMarketing.Web/    # пример MVC-админки + Dockerfile
│     ├─ Controllers/        # MVC-контроллеры, используют EmailMarketingClient
│     ├─ Controllers/Base/   # AppControllerBase, AuthorizedControllerBase, EmailMarketingControllerBase
│     ├─ Public/             # публичные ссылки отписки, открытия и переходов
│     ├─ ViewModels/         # ViewModel-и и базовые EditViewModelBase/ViewModelBase
│     ├─ Views/              # MVC Views по разделам + Shared
│     ├─ Models/Forms/       # формы страниц
│     ├─ Models/Statistics/  # строки статистики
│     ├─ Security/Authorization/  # роли, политики, claims
│     ├─ Security/Users/     # WebUser и файловое хранилище
│     ├─ Helpers/            # UI-подписи и форматирование
│     └─ Program.cs
├─ tests/EmailMarketing.Tests/
│  ├─ Core/                  # доменные тесты и тесты EmailMarketingClient
│  ├─ Persistence/           # EF Core тесты
│  ├─ Smtp/                  # SMTP и сертификаты
│  ├─ Settings/              # runtime-настройки
│  └─ Infrastructure/        # TestHarness, InMemory-репозитории, SMTP-сервер
├─ docs/screenshots/         # скриншоты веб-модуля
├─ docs/email-templates/     # готовые HTML/текстовые шаблоны писем
├─ render.yaml               # Render Blueprint: Web + PostgreSQL
├─ .dockerignore
├─ Directory.Build.props
└─ EmailMarketing.sln
```

## Как читать код

- **Направление зависимостей: Web → Core → EF.** Модели, enum'ы, интерфейсы репозиториев, исключения маркетинга и `SegmentMatcher` лежат в `EmailMarketing.EntityFrameworkCore`. Core зависит от EF-проекта и содержит команды, сервисы, настройки, SMTP, фоновый воркер и in-process фасад. EF-проект на Core не ссылается.
- **Ядро не поднимает HTTP.** `EmailMarketing.AspNetCore` и отдельный API-хост удалены. `EmailMarketingClient` — это обычный C#-класс, который вызывает сервисы в том же процессе.
- **Контракты — в Core.** Request/response-модели фасада, а также модели письма `EmailMessage`, `EmailRenderRequest` и `RenderedEmail` лежат в `EmailMarketing.Core/Contracts/`. Это не HTTP-контракты: они нужны для удобного вызова методов из любого C#-проекта.
- **Репозитории — по агрегатам и на наследовании.** Контракты и общий `RepositoryBase<TEntity>` лежат в EF-проекте. В продакшене его реализует `EntityFrameworkRepositoryBase<TEntity>` и конкретные EF-репозитории. В тестовом проекте лежит `InMemoryRepositoryBase<TEntity>` и его наследники.
- **Веб-слой — ASP.NET Core MVC и пример хоста.** Контроллеры наследуют `EmailMarketingControllerBase` → `AuthorizedControllerBase` → `AppControllerBase`. ViewModel-и разделов наследуют `ViewModelBase`, а модели редактирования — `EditViewModelBase`. Контроллеры получают `EmailMarketingClient`, а не HTTP-клиент.
- **Веб-модуль встраивает ядро.** Он сам открывает PostgreSQL, запускает фоновый воркер и публичные endpoint'ы отписки/трекинга. Отдельный процесс API не нужен.
- **Поток запроса:** `controller → EmailMarketingClient → service → агрегатный репозиторий → EF Core` (в тестах — InMemory). Фоновая отправка: `EmailMarketingBackgroundService → MailingDispatcher → MailingService/MailingValidator/EmailTemplateRenderer → IEmailSender`.
- **Live-статусы.** Браузер опрашивает Web-эндпоинты `/Mailings/Statuses` и `/Mailings/Live/{id}`. Они вызывают `EmailMarketingClient` в том же процессе. JS лежит в `wwwroot/js/live-status.js`, индикатор — в `Views/Shared/_LiveIndicator.cshtml`.
- **Динамические сегменты.** На PostgreSQL правила транслируются в параметризованный SQL (`SegmentSqlFilterBuilder`), и фильтрация идёт в БД: в память приложения попадают только подходящие контакты. `SegmentMatcher` остаётся эталонной семантикой, используется для валидации правил и как fallback для не-PostgreSQL провайдеров (например, SQLite в тестах). Парсинг полей общий — `SegmentField`.
- **Namespaces корневые, но модели лежат в `EmailMarketing.EntityFrameworkCore`.** Сервисы, настройки, контракты и `EmailMarketingClient` — в `EmailMarketing.Core`, представления — в `EmailMarketing.Web.*`. Потребителям моделей нужен `using EmailMarketing.EntityFrameworkCore;`.
- **Scoped DbContext.** В одном HTTP-запросе нельзя параллельно вызывать несколько сервисов через `Task.WhenAll` — они используют один scoped `EmailMarketingDbContext`. В Web-контроллерах запросы выполняются последовательно; для параллельной работы создавайте отдельные scope.

## Быстрый запуск примера

Нужны .NET 10 SDK и PostgreSQL (пример проверен на PostgreSQL 18). Для примера создана база `email_marketing` и роль `email_marketing`:

```sql
CREATE ROLE email_marketing LOGIN PASSWORD 'change-me';
CREATE DATABASE email_marketing OWNER email_marketing;
```

Строка подключения задаётся в `ConnectionStrings:EmailMarketing` в `src/EmailMarketing.Web/appsettings.json`:

```json
"ConnectionStrings": {
  "EmailMarketing": "Host=localhost;Port=5432;Database=email_marketing;Username=email_marketing;Password=change-me;SSL Mode=Disable"
}
```

В репозитории секретов нет. Для локального запуска создайте `src/EmailMarketing.Web/appsettings.Development.json` (файл в `.gitignore`) с реальной строкой подключения и ключом подписи click-ссылок:

```json
{
  "ConnectionStrings": {
    "EmailMarketing": "Host=localhost;Port=5432;Database=email_marketing;Username=email_marketing;Password=change-me;SSL Mode=Disable"
  },
  "EmailMarketing": {
    "ClickTrackingSigningKey": "replace-with-a-long-random-secret"
  }
}
```

SMTP и остальные глобальные настройки можно задать в `src/EmailMarketing.Web/email-marketing-settings.json` или через UI. Файл исключён из Git, потому что может содержать SMTP-пароль.

```json
{
  "defaultFromEmail": "noreply@example.com",
  "defaultFromName": "Example",
  "allowedFromEmails": ["noreply@example.com"],
  "publicBaseUrl": "http://localhost:5119",
  "smtp": {
    "host": "localhost",
    "port": 1025,
    "useStartTls": false,
    "useSsl": false,
    "userName": "",
    "password": "",
    "timeoutSeconds": 60
  }
}
```

Запуск:

```powershell
cd C:\Orlayta\projects\email-marketing

# необязательно: локальный SMTP-приёмник для писем
docker run -d --rm --name email-marketing-mailpit -p 1025:1025 -p 8025:8025 axllent/mailpit

dotnet run --project src/EmailMarketing.Web
```

- Веб-модуль: `http://localhost:5119`.
- Mailpit: `http://localhost:8025` (SMTP `localhost:1025`).
- Отдельный API запускать не нужно: ядро, фоновый воркер и публичные ссылки работают внутри веб-модуля.

При первом запуске создаются учётные записи:

| Логин | Пароль | Роль |
|---|---|---|
| `admin` | `Admin123!` | Администратор |
| `manager` | `Manager123!` | Маркетолог |
| `viewer` | `Viewer123!` | Наблюдатель |

Пароли нужно сменить в разделе «Пользователи». Учётные записи хранятся в `src/EmailMarketing.Web/App_Data/users.json` в виде хешей, файл не входит в архив и игнорируется Git. Если задан `WebAuth:InitialAdminPassword` (или `WebAuth__InitialAdminPassword`) и файла пользователей ещё нет, создаётся только `admin` с этим паролем.

Схема PostgreSQL создаётся автоматически при старте веб-модуля. Пример настроен на SMTP `localhost:1025`; для реальной отправки измените настройки в UI или в `email-marketing-settings.json`.

## Бесплатный деплой на Render

В корне репозитория есть `render.yaml` и Dockerfile веб-модуля. Кнопка **Deploy to Render** создаёт один бесплатный web-сервис и бесплатную PostgreSQL:

[![Deploy to Render](https://render.com/images/deploy-to-render-button.svg)](https://render.com/deploy?repo=https://github.com/nikonline-oss/email_marketing)

При создании Blueprint нужно заполнить значения SMTP, отправителя и `WebAuth__InitialAdminPassword`, помеченные `sync: false`/`generateValue`. Бесплатный Render блокирует исходящие SMTP-порты `25`, `465` и `587`. Для бесплатного теста подойдёт SMTP-релей на порту `2525`, например Brevo: `smtp-relay.brevo.com`, порт `2525`, `UseStartTls=true`, `UseSsl=false`. Адрес отправителя должен быть подтверждён у провайдера.

После деплоя:

- `EmailMarketing:PublicBaseUrl` для ссылок трекинга вычисляется из `RENDER_EXTERNAL_URL` автоматически;
- пароль администратора генерируется в `WebAuth__InitialAdminPassword`; логин — `admin`;
- отдельного API и API-ключа больше нет;
- бесплатный Postgres действует 30 дней, а веб-сервис засыпает после 15 минут без запросов;
- файл `email-marketing-settings.json` на Render не сохраняется между перезапусками, поэтому SMTP и остальные настройки задавайте через переменные окружения.

Для постоянного рабочего развёртывания используйте платный инстанс или VPS с разрешённым исходящим SMTP и постоянным хранилищем настроек.

## Веб-модуль администрирования

`src/EmailMarketing.Web` — пример ASP.NET Core MVC-приложения, только C#. Он использует `EmailMarketingClient` в том же процессе, подключается к PostgreSQL и запускает фоновый воркер. Отдельный API не нужен.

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

Глобальные настройки хранятся в `src/EmailMarketing.Web/email-marketing-settings.json` и применяются без перезапуска процесса. Исключения: пути отписки, открытий и переходов, а также ключ подписи click-ссылок задаются только в `appsettings.json` (они привязываются к маршрутам при запуске), а новый интервал опроса вступает в силу после текущего ожидания фонового воркера. Файл настроек может содержать SMTP-пароль, поэтому он исключён из Git и архива; пароль не возвращается в интерфейс, значение ключа подписи click-ссылок в файл настроек не записывается.

## Как интегрировать в свой C# проект

### 1. Подключить ядро

Нужны пакеты/проекты `EmailMarketing.Core` и `EmailMarketing.EntityFrameworkCore`, PostgreSQL и регистрация сервисов:

```csharp
using EmailMarketing.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);

var connectionString = builder.Configuration["ConnectionStrings:EmailMarketing"]
    ?? throw new InvalidOperationException("Connection string is not configured.");

builder.Services.AddEmailMarketingEntityFrameworkCore(
    connectionString,
    options =>
    {
        options.DefaultFromEmail = "noreply@example.com";
        options.PublicBaseUrl = "https://example.com";
        options.EnableBackgroundWorker = true;
    });

builder.Services.AddEmailMarketingJsonSettings(
    Path.Combine(AppContext.BaseDirectory, "email-marketing-settings.json"));

using var host = builder.Build();

await host.Services.InitializeEmailMarketingDatabaseAsync();
await host.Services.GetRequiredService<EmailMarketingSettingsManager>().LoadAsync();

// Для ASP.NET Core/Generic Host дальнейший запуск — host.RunAsync().
// Фоновый воркер сам обработает очередь, если EnableBackgroundWorker = true.
```

`AddEmailMarketingEntityFrameworkCore` регистрирует DbContext, репозитории, сервисы, `EmailMarketingClient` и hosted-service фонового воркера.

### 2. Вызывать методы

`EmailMarketingClient` — scoped-фасад. В ASP.NET Core его можно внедрить в контроллер, в консоли/desktop-приложении — получить из scope:

```csharp
using EmailMarketing.Core;
using EmailMarketing.EntityFrameworkCore;

using var scope = host.Services.CreateScope();
var client = scope.ServiceProvider.GetRequiredService<EmailMarketingClient>();

var campaign = await client.CreateCampaignAsync(
    new CreateCampaignRequest("Новогодняя кампания"));

var contact = await client.CreateContactAsync(
    new CreateContactRequest("user@example.com", "Иван",
        new Dictionary<string, string> { ["city"] = "Москва" },
        ConsentStatus.Confirmed));

var segment = await client.CreateSegmentAsync(
    new CreateSegmentRequest("Подписчики", null, SegmentKind.Static));
await client.AddContactToSegmentAsync(segment.Id, contact.Id);

var mailing = await client.CreateMailingAsync(new CreateMailingRequest(
    CampaignId: campaign.Id,
    TemplateId: null,
    Name: "Новогоднее письмо",
    Subject: "С Новым годом!",
    HtmlBody: "<p>Привет, {{Name}}!</p>",
    TextBody: "Привет, {{Name}}!",
    FromEmail: null,
    FromName: null,
    Segments: [new MailingSegmentRequest(segment.Id, true)]));

await client.SendMailingNowAsync(mailing.Id);
```

Методы фасада:

- кампании: `GetCampaignsAsync`, `GetCampaignAsync`, `CreateCampaignAsync`, `UpdateCampaignAsync`;
- контакты: `GetContactsAsync`, `GetContactAsync`, `CreateContactAsync`, `UpdateContactAsync`;
- сегменты: `GetSegmentsAsync`, `GetSegmentAsync`, `CreateSegmentAsync`, `UpdateSegmentAsync`, `GetSegmentMembersAsync`, `AddContactToSegmentAsync`, `RemoveContactFromSegmentAsync`;
- шаблоны: `GetTemplatesAsync`, `GetTemplateAsync`, `CreateTemplateAsync`, `UpdateTemplateAsync`;
- рассылки: `GetMailingsAsync`, `GetMailingAsync`, `CreateMailingAsync`, `UpdateMailingAsync`, `ScheduleMailingAsync`, `SendMailingNowAsync`, `PauseMailingAsync`, `ResumeMailingAsync`, `CancelMailingAsync`, `SendTestAsync`, `GetMailingStatisticsAsync`, `GetMailingRecipientsAsync`;
- настройки: `GetSettingsAsync`, `UpdateSettingsAsync`;
- очередь: `ProcessDueAsync`.

Если фасад не подходит, можно напрямую внедрять `CampaignService`, `ContactService`, `SegmentService`, `TemplateService`, `MailingService` и другие сервисы. Их публичные методы работают с моделями из `EmailMarketing.EntityFrameworkCore`.

### 3. Без фонового воркера

```csharp
builder.Services.AddEmailMarketingEntityFrameworkCore(
    connectionString,
    options =>
    {
        options.EnableBackgroundWorker = false;
    });
```

После `SendMailingNowAsync`/`ScheduleMailingAsync` очередь можно двигать из своего cron/worker:

```csharp
using var scope = host.Services.CreateScope();
var client = scope.ServiceProvider.GetRequiredService<EmailMarketingClient>();
await client.ProcessDueAsync(cancellationToken);
```

Это удобно для serverless, Hangfire, Quartz или собственного Windows-сервиса. `SendMailingNowAsync` только готовит очередь и переводит рассылку в `Sending`; реальную отправку делает `ProcessDueAsync` или фоновый воркер.

### 4. Публичные ссылки отписки и трекинга

Ядро не поднимает HTTP-сервер. Ссылки в письмах требуют публичного endpoint'а у хоста:

```text
GET {PublicBaseUrl}/email-marketing/unsubscribe?token=...
GET {PublicBaseUrl}/email-marketing/open?token=...
GET {PublicBaseUrl}/email-marketing/click?token=...&url=...&sig=...
```

В примере `EmailMarketing.Web` готовая реализация лежит в `src/EmailMarketing.Web/Public/EmailMarketingPublicEndpoints.cs` и подключается так:

```csharp
app.MapEmailMarketingPublicEndpoints();
```

В другом ASP.NET Core-хосте можно скопировать этот класс или реализовать endpoint'ы через `EmailTrackingService.MarkOpenedAsync`, `UnsubscribeAsync`, `MarkClickedAsync` и `ClickTrackingUrlBuilder.Validate`. Если трекинг не нужен, отключите `OpenTrackingEnabled`/`ClickTrackingEnabled`; отписка всё равно требует публичной страницы, если вы используете `{{UnsubscribeUrl}}`.

`PublicBaseUrl` должен указывать на хост, где открыты эти маршруты. Пути задаются в `EmailMarketing:UnsubscribePath`, `EmailMarketing:OpenTrackingPath` и `EmailMarketing:ClickTrackingPath`.

### 5. Свои адаптеры

- **Почтовый транспорт** — зарегистрируйте свой `IEmailSender` вместо стандартного `SmtpEmailSender`.
- **Хранилище** — реализуйте агрегатные интерфейсы из `EmailMarketing.EntityFrameworkCore`: `ICampaignRepository`, `IContactRepository`, `ISegmentRepository`, `IEmailTemplateRepository`, `IMailingRepository` и `IMailingRecipientRepository`.
- **Проверка сегментов** — динамические сегменты фильтруются по атрибутам контакта. Для запросов к внешней CRM оберните её в свой `ISegmentRepository.ResolveSegmentContactsAsync`.
- **Формулы и шаблоны** — движок простой: токены `{{...}}` и автофутер. Для своего движка сформируйте `EmailMessage` и отправьте через `IEmailSender`.

Пример подмены отправителя:

```csharp
builder.Services.AddSingleton<IEmailSender, MyCompanyEmailSender>();
builder.Services.AddEmailMarketingCore(options => { /* ... */ });
```

### 6. Глобальные настройки

`AddEmailMarketingCore` регистрирует `EmailMarketingSettingsManager` и пустое хранилище настроек. Для хранения в JSON:

```csharp
builder.Services.AddEmailMarketingJsonSettings(
    Path.Combine(builder.Environment.ContentRootPath, "email-marketing-settings.json"));

var app = builder.Build();
await app.Services.GetRequiredService<EmailMarketingSettingsManager>().LoadAsync();
```

Читать и менять настройки можно через `EmailMarketingClient.GetSettingsAsync`/`UpdateSettingsAsync` или через `EmailMarketingSettingsManager`. Другой источник настроек реализуется через `IEmailMarketingSettingsStore`. Настройки применяются к уже работающим сервисам через общий объект `EmailMarketingOptions`; пути публичных endpoint'ов и `ClickTrackingSigningKey` остаются привязанными к конфигурации хоста, созданной при старте.

## Жизненный цикл рассылки

```text
Draft ──schedule──> Scheduled ──due──> Preparing ──queue built──> Sending ──> Sent
  └──────────────send-now──────────────────^                         │
                                                                     ├──> Paused ──resume──> Sending
                                                                     └──> Failed / Cancelled
```

- `SendNowAsync` проверяет кампанию и сегменты, затем переводит рассылку в `Sending` и сразу строит очередь.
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

## Публичные эндпоинты

- `GET /email-marketing/unsubscribe?token=...` — отписка, возвращает HTML-страницу.
- `GET /email-marketing/open?token=...` — открытие, возвращает GIF 1×1.
- `GET /email-marketing/click?token=...&url=...&sig=...` — учитывает переход и делает 302-редирект на исходную ссылку. URL подписан HMAC-SHA256 ключом `ClickTrackingSigningKey`, поэтому endpoint нельзя использовать как открытый редирект с произвольным адресом.

Административного HTTP API больше нет. Управление данными идёт через `EmailMarketingClient`/сервисы в процессе хоста. Публичные endpoint'ы — единственные HTTP-маршруты, которые нужны самому ядру; в примере их подключает `EmailMarketing.Web`.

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
- Тестовая отправка использует случайный токен, которого нет в БД, поэтому ссылки в тестовом письме не сработают. Для тестовых писем трекинг открытий и переходов отключён.

## Конфигурация

Секция `EmailMarketing` в `appsettings.json`:

```json
{
  "EmailMarketingSettingsFile": "email-marketing-settings.json",
  "EmailMarketing": {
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
- `ClickTrackingEnabled = false` — HTML-ссылки не оборачиваются в click-URL.
- `ClickTrackingSigningKey` — секрет HMAC-SHA256 для подписи click-ссылок. Обязателен при включённом click-трекинге. При смене ключа уже отправленные ссылки перестанут проходить проверку.
- `EnableBackgroundWorker = false` — фоновый цикл пропускает обработку очереди; переключатель можно менять на лету из веб-настроек. Для внешнего планировщика доступен `MailingDispatcher.ProcessDueAsync` / `EmailMarketingClient.ProcessDueAsync`.
- `PollingInterval` — период опроса очереди фоновым воркером.
- `RecipientsBatchSize` — размер порции при выборке получателей.
- `MaxSendAttempts` и `RetryDelay` — повторы при ошибках SMTP.
- `TrustedCertificateThumbprint` — необязательный SHA-1 отпечаток сертификата SMTP-сервера. Нужен для самоподписанного сертификата; проверяются точное совпадение отпечатка, имя хоста и срок действия.
- `EmailMarketingSettingsFile` — путь к JSON-файлу сохранённых глобальных настроек. Файл переопределяет поля `EmailMarketing`, но не маршруты публичных endpoint'ов и не `ClickTrackingSigningKey`; содержит SMTP-пароль, поэтому не должен попадать в Git.

## Что важно знать

- Очередь строится по снимку контакта: имя, email и атрибуты фиксируются при подготовке рассылки. Перед отправкой повторно проверяются только флаги отписки/чёрного списка/согласия.
- Один адрес попадает в очередь один раз, даже если он есть в нескольких сегментах.
- Исключающие сегменты имеют приоритет над включающими.
- Воркер рассчитан на один экземпляр приложения на одну БД. Для нескольких инстансов нужна внешняя блокировка/очередь.
- При аварийном завершении процесса между `Preparing` и построением очереди рассылка может остаться в `Preparing`; автоматического восстановления по таймауту нет.
- SMTP-соединение открывается на каждое письмо — простое решение для умеренных объёмов.
- Самоподписанный SMTP-сертификат не проходит стандартную проверку цепочки. Укажите его SHA-1 отпечаток в поле настроек «Доверенный сертификат SMTP»; после замены сертификата отпечаток нужно обновить.
- Повторная отправка после сбоя процесса возможна: гарантия доставки — at-least-once. Если процесс упал между принятием письма SMTP-сервером и сохранением статуса, письмо может уйти повторно.
- Списки контактов, рассылок и получателей возвращаются целиком, без пагинации.
- Визуального блочного конструктора писем нет: веб-модуль позволяет редактировать HTML/текст и видеть предпросмотр; клиент/сервисы принимают готовый HTML и подставляют токены.
- Нет цепочек из нескольких писем с задержками, триггерных сценариев по событиям, double opt-in-подтверждения согласия (статус согласия только фильтруется), вложений, A/B-тестов, обработки bounce-писем и фильтров по времени отправки.
- Click-трекинг хранит уникальных перешедших получателей и общее число переходов; разбивки по конкретным URL нет. Некоторые почтовые сканеры и прокси могут открывать ссылки заранее, поэтому счётчики открытий и переходов стоит считать приближёнными.
- Веб-модуль использует cookie-аутентификацию, роли и локальный файл пользователей. Внешний SSO/OIDC и самостоятельная регистрация пользователей отсутствуют.
- Ядро не предоставляет административного HTTP API. Публичные ссылки отписки/трекинга по дизайну открыты; click-редирект защищён подписью HMAC, чтобы его нельзя было использовать для произвольных редиректов.
- Сервисы используют `ILogger<T>`. В ASP.NET Core и Generic Host логирование уже подключено; при сборке контейнера вручную добавьте `services.AddLogging()`.
- Пароли пользователей хранятся как хеши `PasswordHasher` в `src/EmailMarketing.Web/App_Data/users.json`, SMTP-пароль — в `email-marketing-settings.json`. Оба файла исключены из Git и архива.
- Пароль PostgreSQL в `ConnectionStrings:EmailMarketing` и SMTP-пароли не должны попадать в репозиторий. В примере SMTP-пароль пустой; для реального SMTP и БД используйте переменные окружения или секреты.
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
- фильтрацию очереди, повторы, паузу, продолжение, отмену;
- отмену во время доставки;
- открытия, переходы по подписанным ссылкам и отписку;
- EF Core и JSON-поля (unit-тесты репозитория используют SQLite in-memory);
- модели, enum'ы и контракты репозиториев из `EmailMarketing.EntityFrameworkCore`;
- сервисные сценарии через тестовые InMemory-репозитории;
- регистрацию всех агрегатных репозиториев в DI;
- `EmailMarketingClient` (in-process фасад);
- реальную SMTP-отправку в тестовый SMTP-сервер на loopback;
- runtime-настройки, общий объект опций и JSON-хранилище настроек;
- проверку самоподписанного SMTP-сертификата по SHA-1 отпечатку.

Веб-модуль дополнительно проверен через HTTP и headless-браузер: рендер страниц, создание кампаний, контактов, сегментов, шаблонов и рассылок, тестовая отправка, запуск, статистика, переход по подписанной click-ссылке, вход под ролями, права наблюдателя, пользователи, настройки и live-обновление статусов.

## Инструкция / грабли

- Модели, enum'ы, контракты репозиториев, `EmailMarketingException`/`EmailMarketingErrorKind`, `SegmentMatcher` и SQL-трансляция сегментов лежат в `EmailMarketing.EntityFrameworkCore`. Направление зависимостей: `Web → Core → EF`; EF-проект на Core ссылаться не должен.
- Динамические сегменты на PostgreSQL фильтруются в БД через `SegmentSqlFilterBuilder`; на других провайдерах — в памяти через `SegmentMatcher`. При добавлении нового поля или оператора обновите `SegmentField`, `SegmentMatcher` и `SegmentSqlFilterBuilder`, иначе поведение PostgreSQL и fallback разойдётся. SQL-значения передаются только параметрами; `attr:`-ключи ищутся без учёта регистра через `jsonb_each_text`.
- `Contact.Attributes` по-прежнему хранится в `AttributesJson` как текст, но PostgreSQL-запрос динамического сегмента кастует его к `jsonb`. Если перейдёте на колонку `jsonb` и GIN-индекс, согласуйте SQL-трансляцию и схему, помня, что `EnsureCreated` не меняет существующую БД.
- Вся DI-регистрация и инициализация БД лежат в `EmailMarketing.Core/Configuration`: `AddEmailMarketingCore`, `AddEmailMarketingEntityFrameworkCore`, `InitializeEmailMarketingDatabaseAsync`, `AddEmailMarketingJsonSettings`. В EF-проекте только `Configurations/` с `IEntityTypeConfiguration`.
- `EmailMarketing.AspNetCore` и `EmailMarketing.Api` удалены. Не возвращайте отдельный HTTP-хост и не добавляйте API-ключ: управление идёт через `EmailMarketingClient`/сервисы в процессе.
- Request/response-модели, `EmailMessage` и модели рендеринга лежат в `EmailMarketing.Core/Contracts/`, а методы-фасады — в `EmailMarketing.Core/Services/EmailMarketingClient.cs`. При добавлении нового метода сначала добавьте его в сервис, затем в `EmailMarketingClient` (при необходимости).
- В одном HTTP-запросе не вызывайте несколько сервисов параллельно через `Task.WhenAll`: у них общий scoped `EmailMarketingDbContext`. Контроллеры Web выполняют такие запросы последовательно; для параллельной работы создавайте отдельные scope.
- В Razor-формах, если у `input`/`select` задан явный `id`, у `<label>` нельзя оставлять `asp-for`: tag helper сгенерирует `for` по имени модели, и он не совпадёт с `id`. Используйте `for="ваш-id"`. Для `readonly`-полей в режиме редактирования сохраняйте тот же `id`.
- Live-статусы: один poller на страницу (JS ищет `[data-mailing-live]` или `[data-mailings-live]`); интервал задаётся через `data-live-interval`. При добавлении нового статуса или действия обновите `data-action` в Razor и карту `toggleAction(...)` в `wwwroot/js/live-status.js`. Опрос приостанавливается в скрытой вкладке.
- Namespace моделей — `EmailMarketing.EntityFrameworkCore`. В Core, Web и тестах он подключён через `GlobalUsings.cs`; в Razor-представлениях — через `_ViewImports.cshtml`.
- После переноса типов между проектами обязательно запускайте `dotnet clean` перед `dotnet build`. Инкрементальная сборка может использовать старые `bin`/`obj`.
- Версии `Microsoft.Extensions.*` в Core должны быть не ниже версий, которые приходят через EF Core (сейчас 10.0.15), иначе restore падает с NU1605.
- `EnsureCreated` создаёт схему PostgreSQL только в пустой базе и не меняет существующую. Для будущих изменений модели переходите на EF Core-миграции.
- В PostgreSQL даты хранятся как `timestamptz`. Npgsql принимает только `DateTimeOffset` с нулевым смещением (UTC), поэтому `MailingService.ScheduleAsync` нормализует дату через `ToUniversalTime()`. Любой новый пользовательский `DateTimeOffset` перед записью тоже приводите к UTC.
- `PublicBaseUrl` должен указывать на внешне доступный адрес. Иначе ссылки отписки, открытий и переходов будут вести на `localhost`.
- `SendNowAsync` асинхронен: без запущенного воркера рассылка останется в `Sending`. Для консольных/desktop-хостов вызывайте `ProcessDueAsync` или запускайте Generic Host.
- Если `AddEmailMarketingCore` используется напрямую, без `AddEmailMarketingEntityFrameworkCore`, нужно самостоятельно зарегистрировать все шесть агрегатных интерфейсов репозиториев.
- При регистрации собственного `IEmailSender` используйте `AddSingleton`/`AddScoped` до или после `AddEmailMarketingCore`; стандартная регистрация использует `TryAdd` и не перезапишет ваш адаптер.
- Веб-модуль — теперь единственный процесс и сам держит БД/воркер. Не запускайте второй экземпляр на ту же БД без внешней блокировки очереди.
- Веб-модуль использует локальные Bootstrap, jQuery и jQuery Validation из `wwwroot/lib` — работает без CDN.
- Глобальные настройки применяются без перезапуска, кроме путей отписки/открытий/переходов и ключа подписи click-ссылок (они привязаны к маршрутам при старте и задаются в `appsettings.json`), а также нового интервала опроса.
- На странице рассылки время в поле планирования трактуется в часовом поясе сервера, на котором запущен веб-модуль.
- Если удалить `App_Data/users.json`, при следующем запуске веб-модуля снова будут созданы демонстрационные пользователи с паролями по умолчанию.
- Новый метод модуля добавляйте в сервис и `EmailMarketingClient`; для веб-модуля — форму в `EmailMarketing.Web/Models/Forms`, контроллер в `EmailMarketing.Web/Controllers`, ViewModel в `EmailMarketing.Web/ViewModels`. Публичные HTTP-ссылку отписки/трекинга остаются в `EmailMarketing.Web/Public/`.
