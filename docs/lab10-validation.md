# Lab10 — матриця звірки з методичкою (06.12.2026)

**Реальний репозиторій:** `RiabinetsOleksii/CrossApp`, основна гілка `main` (переглянуті source-файли Core та solution). **База:** сховище сенсорів, синхронний ISensorStore, Core net8.0/net10.0, Cli не змінюємо.

## Основні вимоги

| № | Вимога PDF | Реалізація пакету |
|---|---|---|
| 1 | `src/Api` + Core, залишити Cli | `src/Api/Api.csproj`, інсталятор додає у CrossApp.slnx |
| 2 | 5 HTTP CRUD-маршрутів | `src/Api/Endpoints/SensorEndpoints.cs`, `/api/sensors` |
| 3 | Вхідний і вихідний DTO | `Contracts/SaveSensorRequest.cs` та `SensorDto.cs` |
| 4 | Валідація 400 ValidationProblem | `SaveSensorRequestValidator.cs`, `SensorValidationFilter.cs` |
| 5 | Development OpenAPI+Scalar | `Program.cs`: `MapOpenApi` та `MapScalarApiReference` під `IsDevelopment` |
| 6 | DI сховища | `AddSingleton` з `SynchronizedSensorStore`; `IAsyncSensorStore` у параметрах маршрутів |
| 7 | ProblemDetails і exception handler | `AddProblemDetails`, `UseExceptionHandler`, окремий DomainConflictExceptionHandler |
| 8 | Фіксований порт + curl в README | `launchSettings.json` 5080, `README_LAB10_APPEND.md` |
| 9 | Api.http + цикл CRUD / 404 | `src/Api/Api.http` із усіма запитами, інтеграційні тести |

## Додаткові вимоги

| № | Вимога PDF | Реалізація |
|---|---|---|
| 1 | Пагінація + пошук | `ListSensors`: `page`, `pageSize`, `search`, `{items,total}` |
| 2 | FluentValidation через EndpointFilter | `SaveSensorRequestValidator`, `.AddEndpointFilter<SensorValidationFilter>()` |
| 3 | DomainException → 409 | `DomainConflictExceptionHandler`, тест `ForbiddenDomainTransition_MapsTo409ProblemDetails` |
| 4 | Інтеграційний тест WebApplicationFactory | `tests/Api.Tests` — 201+Location→GET200, CRUD, 400, 404, 409, пагінація, Scalar |

## Відмінності від прикладу в методичці

- Домени **продукти / склад** у PDF є прикладом. У реальному CrossApp домен **IoT-сенсори**; маршрути `sensors`, поля `ControllerId`, `Model`, `PingIntervalMs`, `Location`, `Status`.
- `ISensorStore` в існуючому GitHub-репозиторії — **синхронний**, хоча PDF описує асинхронний контракт із попереднього тижня. Для дотримання `await`/`CancellationToken` додано **новий** `IAsyncSensorStore` в Core; він не замінює й не ламає старий інтерфейс. In-memory адаптер повертає завершені Task, оскільки операція з пам'яттю не є I/O.
- Singleton у пам'яті синхронізований через `lock`; дані не переживають перезапуск API. Методичка дозволяє in-memory сховище на тижні 10.
- `.WithOpenApi()` не застосовано; використано OpenAPI .NET 10.

## Результати перевірки на машині підготовки архіву

- [x] Отримано й перевірено реальні сигнатури `Sensor`, `ISensorStore`, `SensorStorageDto`, `InMemorySensorStore`, `DomainException`, `Core.csproj`, `CrossApp.slnx` із GitHub.
- [x] Звірено наявність коду на 9 основних і 4 додаткові пункти.
- [x] XML-структура `.csproj` і JSON-файли пройшли синтаксичну перевірку Python.
- [x] Архів і шляхи його файлів перевірені.
- [ ] **Не виконано:** `dotnet restore/build/test` — .NET SDK відсутній у середовищі створення пакету. Твердження про успішну компіляцію або пройдені тести до реального запуску були б неправильними.
- [ ] **Не виконано:** реальні HTTP-запити до запущеного API — потрібен .NET 10 на Windows.

Після інсталяції **обов'язково** запусти `scripts/lab10-check.ps1`, а з увімкненим API — `scripts/lab10-smoke.ps1`. Ці команди покажуть реальні результати та допоможуть виявити помилки конкретного середовища.
