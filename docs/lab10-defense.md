# Лабораторна №10 — покроковий захист (CrossApp / Sensors)

**Тема:** Minimal API: CRUD над Core, валідація, OpenAPI (Scalar).

## Перед демонстрацією

З кореня `C:\Users\rabin\CrossApp`:

```powershell
dotnet build CrossApp.slnx
dotnet test tests/Core.Tests/Core.Tests.csproj -f net8.0
dotnet test tests/Api.Tests/Api.Tests.csproj -f net10.0
dotnet run --project src/Api/Api.csproj --launch-profile http
```

Остання команда займає термінал: залиш сервер працювати, а запити виконуй у другому терміналі / у Scalar.

Відкрий `http://localhost:5080/scalar/v1`. У режимі Development є також `http://localhost:5080/openapi/v1.json`.

## Захист основних завдань — чітко: що відкрити / показати / сказати

**1. Новий Web API поряд з Cli.** Відкрий `CrossApp.slnx`, `src/Api/Api.csproj` і `src/Api/Program.cs`.

> «Я додав третій проєкт Api, підключив Core через ProjectReference. Cli залишився без змін; тепер і консоль, і HTTP працюють із тією самою доменною моделлю».

**2. П'ять CRUD-маршрутів.** Відкрий `src/Api/Endpoints/SensorEndpoints.cs`, покажи `MapGet`, `MapPost`, `MapPut`, `MapDelete`. У Scalar знайди групу Sensors.

> «GET читає список і один сенсор; POST створює; PUT замінює його дані; DELETE видаляє».

**3. Два DTO.** Покажи `src/Api/Contracts/SensorDto.cs` і `SaveSensorRequest.cs`.

> «SensorDto — те, що API повертає клієнту; SaveSensorRequest — те, що клієнт надсилає. Класи Core напряму через HTTP не передаю, щоб не прив'язувати API до внутрішньої моделі».

**4. Валідація та 400.** Відкрий `SaveSensorRequestValidator.cs` і `SensorValidationFilter.cs`. Виконай POST у Scalar з `"model":""` або `"pingIntervalMs":0`.

> «FluentValidation перевіряє обов'язкові поля й допустимі значення. Фільтр повертає 400 ValidationProblem зі словником помилок за полями, а не 500».

**5. OpenAPI і Scalar.** Відкрий `src/Api/Program.cs`, покажи `AddOpenApi`, `if (app.Environment.IsDevelopment())`, `MapOpenApi`, `MapScalarApiReference`.

> «Документація OpenAPI генерується автоматично, а Scalar дозволяє тестувати запити у браузері. Вони відкриваються лише в Development».

**6. Dependency Injection.** У `Program.cs` покажи `AddSingleton<ISensorStore, SynchronizedSensorStore>()`. В `SensorEndpoints.cs` покажи параметр `(ISensorStore store, ...)`. У `SynchronizedSensorStore.cs` покажи `lock`.

> «Сховище реєструю через DI, а Minimal API отримує його параметром обробника. Singleton — один спільний екземпляр на час роботи сервера. Lock захищає доступ під час одночасних запитів».

**7. ProblemDetails.** У `Program.cs` покажи `AddProblemDetails` і `UseExceptionHandler`.

> «Внутрішні помилки перетворюються на стандартну структуровану відповідь без stack trace».

**8. Порт.** Покажи `src/Api/Properties/launchSettings.json` і розділ Lab10 у README.

> «Сервер працює на http://localhost:5080. Порт зафіксовано в launchSettings; команди curl описав у README».

**9. Повний CRUD.** Відкрий `src/Api/Api.http` або Scalar. Виконай POST (201 + Location), GET за отриманим id (200), PUT коректний (200), PUT некоректний (400), DELETE (204), GET після DELETE (404).

> «Після видалення повторний GET дає 404 — ресурс більше не існує».

## Захист усіх чотирьох додаткових

**Додаткове №1 — пагінація.** У `SensorEndpoints.cs` знайди `ListSensors`; покажи `page`, `pageSize`, `search`, `Skip`, `Take`, `total`.

Запит: `GET http://localhost:5080/api/sensors?page=1&pageSize=1&search=DHT22`.

> «Я реалізував посторінкове отримання сенсорів і фільтрацію пошуком. У відповіді `items` — записи поточної сторінки, `total` — загальна кількість знайдених. Некоректні параметри дають 400».

**Додаткове №2 — FluentValidation через AddEndpointFilter.** Відкрий `src/Api/Contracts/SaveSensorRequestValidator.cs`, `Filters/SensorValidationFilter.cs` та `Endpoints/SensorEndpoints.cs`. Покажи `.AddEndpointFilter<SensorValidationFilter>()` на POST і PUT.

> «Правила валідації винесені в окремий FluentValidation-валідатор. EndpointFilter запускає його перед обробником запиту. За помилки повертає 400 з назвами полів».

**Додаткове №3 — DomainException → 409.** Відкрий `src/Api/Infrastructure/DomainConflictExceptionHandler.cs` і `EnsureValidTransition` у `SensorEndpoints.cs`.

1. POST сенсора зі `"status":"Broken"` і `"location":"Workshop"` — 201.
2. PUT **того ж id** зі `"status":"New"` — **409 Conflict**.

> «Порушення доменного правила не вважаю системною помилкою 500. Наприклад, із Broken неможливо повернутися в New. Я кидаю DomainException, а спеціальний обробник повертає 409 ProblemDetails».

**Додаткове №4 — WebApplicationFactory.** Відкрий `tests/Api.Tests/SensorApiTests.cs`. Покажи тест `Post_Returns201_WithLocation_AndGetReturns200` та інші сценарії. Запусти:

```powershell
dotnet test tests/Api.Tests/Api.Tests.csproj -f net10.0
```

> «Інтеграційні тести створюють API у тестовому хості WebApplicationFactory без окремого зовнішнього сервера. Тест виконує справжній POST, перевіряє 201 та Location, а потім GET — 200. Перевіряю також CRUD, валідацію, 409, пагінацію й OpenAPI».

## Відповіді на 8 питань із методички

1. **Чим Minimal API відрізняється від контролерів?** — Маршрути описуються напряму через `MapGet/MapPost/MapPut/MapDelete`, без класів-контролерів. Контролери зручніші для великих API зі складною структурою.
2. **Навіщо DTO?** — Відокремлює дані HTTP-відповіді й запиту від внутрішніх доменних сутностей; не розкриває зайві поля й не ламає контракт при зміні Core.
3. **Звідки беруться параметри і що означають коди?** — З URL, query, JSON body, DI або CancellationToken. `400` — поганий запит, `404` — не знайдено, `409` — конфлікт доменних правил, `500` — внутрішня помилка сервера.
4. **Що містить 201 і чим PUT відрізняється від POST?** — `201 Created` має `Location` з адресою нового ресурсу, у нас також JSON нового сенсора. PUT ідемпотентний: однаковий запит на той самий ресурс дає той самий стан. POST створює новий ресурс щоразу.
5. **Singleton/Scoped/Transient?** — Singleton — один на весь процес; Scoped — один на запит; Transient — новий за кожного отримання. Для сховища обрано Singleton із синхронізацією через lock.
6. **ProblemDetails?** — Стандартний JSON-формат помилок із status/title/detail; його легше обробляти автоматично, ніж довільний рядок.
7. **Чому OpenAPI/Scalar лише в Development?** — Щоб не відкривати зайву технічну інформацію у Production.
8. **Що зміниться з EF Core?** — Замінимо реалізацію сховища в DI на EF Core/SQLite (і, за потреби, його контракт для async). HTTP-маршрути й DTO залишаться такими самими.

## Скриншоти для звіту

1. Структура `src/Api` у VS Code та ProjectReference на Core.
2. Scalar: усі 5 маршрутів Sensors.
3. POST 201 Created + Location.
4. GET 200 за id.
5. PUT 200 з оновленими полями.
6. POST або PUT із порожньою Model → 400 + errors.
7. DELETE 204, потім GET 404.
8. Реєстрація DI у Program.cs.
9. GET з `page/pageSize/search` + `items/total`.
10. DomainException → 409.
11. Консоль із результатом `dotnet test tests/Api.Tests/Api.Tests.csproj -f net10.0`.
12. `SaveSensorRequestValidator` + `AddEndpointFilter`.

**Примітка:** `ISensorStore` у вихідному CrossApp синхронний; для вимоги асинхронних HTTP-обробників додано **новий** `Core.Abstractions.IAsyncSensorStore`. API робить `await` і передає `CancellationToken`; адаптер для in-memory повертає готові Task. Асинхронний імпорт Lab08 залишився незмінним.
