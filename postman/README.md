# Postman-тесты EmailMarketing API

В папке лежат две готовые сущности:

- `EmailMarketing.postman_collection.json` — 53 запроса и 57 проверок;
- `EmailMarketing.postman_environment.json` — environment с настройками подключения.

## Что покрыто

- корневой endpoint и отказ без `X-Api-Key` (401);
- кампании: create / get / update / list;
- контакты: create / get / update / list;
- статические сегменты: create, add/remove contact, members;
- динамические сегменты: create, members, update rules, проверка SQL-фильтрации;
- шаблоны: create / get / update / list;
- рассылки: draft create/update, schedule, pause/resume conflict-кейсы, cancel, test send, send-now, pause/resume/cancel, recipients, statistics, список по кампании;
- настройки: GET, временное отключение фонового воркера, сохранение и восстановление;
- публичные `open`, `click` с HMAC-подписью и `unsubscribe`;
- проверка, что публичные вызовы изменили контакт, статистику и получателя.

## Подготовка

1. Импортируйте collection и environment в Postman.
2. Выберите environment `EmailMarketing Local` (или создайте свой).
3. Заполните переменные:
   - `baseUrl` — адрес API, например `http://localhost:5118`;
   - `apiKey` — значение `EmailMarketing:ApiKey`;
   - `clickSigningKey` — значение `EmailMarketing:ClickTrackingSigningKey`;
   - `clickTargetUrl` — ссылка для проверки редиректа, по умолчанию `https://example.com/`.
4. При необходимости добавьте переменную environment `testRecipient` с реальным адресом для тестовой отправки. Если её нет или она пустая, используется `defaultFromEmail` из текущих настроек API.

## Запуск

Запускайте **всю коллекцию** в порядке папок:

```text
00 General → 10 API → 20 Public tracking → 30 Verification → 40 Restore settings
```

Коллекция меняет `EnableBackgroundWorker`:

- в `10 API / Settings` фиксирует текущие настройки и временно выключает воркер, чтобы `send-now`, pause/resume/cancel были детерминированными;
- в `40 Restore settings` возвращает исходные настройки.

Если прогон прервался, вручную выполните `40 Restore settings / Restore original settings` или включите воркер обратно в UI API. Коллекция использует тестовую БД и создаёт данные; delete-эндпоинтов в API нет, поэтому записи остаются. Email и имена содержат уникальный `runId` (`Date.now()`), так что повторные запуски не конфликтуют.

Для запроса `POST /mailings/{id}/test` нужен рабочий SMTP. Для локального запуска подойдёт Mailpit.

## Newman

```powershell
npx newman run postman/EmailMarketing.postman_collection.json `
  -e postman/EmailMarketing.postman_environment.json `
  --env-var baseUrl=http://localhost:5118 `
  --env-var apiKey=replace-with-api-key `
  --env-var clickSigningKey=replace-with-the-api-click-key
```

Если PowerShell блокирует `npx.ps1` из-за ExecutionPolicy, используйте `npx.cmd`:

```powershell
npx.cmd newman run postman/EmailMarketing.postman_collection.json -e postman/EmailMarketing.postman_environment.json --env-var baseUrl=http://localhost:5118 --env-var apiKey=... --env-var clickSigningKey=...
```

## Если API и Web на одном хосте

Первый запрос `00 General / API root` проверяет metadata API (`GET /`). Если nginx отдаёт на `/` веб-модуль, а API доступен через `/api/email-marketing`, этот запрос попадёт в Web и проверка metadata не пройдёт. В таком стенде пропустите `00 General` или запускайте коллекцию с `baseUrl`, указывающим на отдельный origin API. Остальные запросы коллекции используют `/api/email-marketing` и работают через общий nginx; для инициализации `runId` можно временно выполнить `00 General / Unauthorized request` или задать переменную `runId` вручную.

## Важно

- `apiKey` и `clickSigningKey` должны совпадать с запущенным API. Ключ подписи не возвращается API и не редактируется через `/settings`.
- Коллекция ожидает включённый click-трекинг и стандартные публичные пути `/email-marketing/open`, `/email-marketing/click`, `/email-marketing/unsubscribe`.
- Административные запросы передают `X-Api-Key`; запрос без ключа находится в `00 General` и проверяет 401.
- Для получения токена получателя API возвращает `publicToken` в `GET /mailings/{id}/recipients`. Это административное поле, поэтому оно доступно только с API-ключом.
