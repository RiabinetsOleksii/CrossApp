# Звіт до лабораторної роботи №10

**Тема:** Minimal API: CRUD над Core, валідація, OpenAPI (Scalar).

**Мета:** створити HTTP API для керування IoT-сенсорами на основі наявного доменного шару Core, надати стандартні CRUD-маршрути, DTO, структуровану валідацію, документацію OpenAPI та інтерфейс Scalar.

## Архітектура

Проєкт `src/Api` — нова точка входу поряд із `src/Cli`. Обидва використовують один `src/Core`. Доменна модель і синхронний контракт `ISensorStore` залишилися без залежностей від ASP.NET Core; додано сумісний інтерфейс `IAsyncSensorStore` для `await`/CancellationToken у маршрутах. Для конкурентних HTTP-запитів `SynchronizedSensorStore` синхронізує доступ до наявного сховища в пам'яті через `lock`.

## Таблиця маршрутів

| Метод | Маршрут | Тіло запиту | Основні коди |
|---|---|---|---|
| GET | `/api/sensors?page=1&pageSize=20&search=...` | немає | 200, 400 |
| GET | `/api/sensors/{id}` | немає | 200, 404 |
| POST | `/api/sensors` | `SaveSensorRequest` JSON | 201, 400, 409 |
| PUT | `/api/sensors/{id}` | `SaveSensorRequest` JSON | 200, 400, 404, 409 |
| DELETE | `/api/sensors/{id}` | немає | 204, 404 |

`GET /health` — допоміжна перевірка стану застосунку.

## DTO

`SaveSensorRequest` — вхідні дані: `controllerId`, `model`, `pingIntervalMs`, `location`, `status`. `SensorDto` — вихідні дані з додатковим `id`. Ці DTO відокремлюють зовнішній HTTP-контракт від сутності `Sensor` у Core та внутрішньої реалізації зберігання.

## Валідація й помилки

FluentValidation з `AddEndpointFilter<SensorValidationFilter>()` перевіряє обов'язкові рядки, довжини, додатний інтервал і коректний статус. Порушення дають `400 ValidationProblemDetails` із помилками за назвами полів. `DomainConflictExceptionHandler` відображає `DomainException` як `409 Conflict`; `AddProblemDetails` і `UseExceptionHandler` приховують внутрішні винятки.

## Dependency Injection

`ISensorStore` зареєстровано як Singleton із потокобезпечним адаптером. Singleton — один екземпляр на застосунок; Scoped — один на HTTP-запит; Transient — новий на кожне отримання. Впровадження через параметри маршрутів дозволяє замінити пам'ять на EF Core у наступній лабораторній, не змінюючи HTTP-контракт.

## Додаткові завдання

1. Пагінація і пошук: відповідь `{ "items": [...], "total": N }`.
2. FluentValidation через EndpointFilter.
3. Окреме відображення `DomainException` → HTTP 409.
4. Інтеграційні тести `WebApplicationFactory` у `tests/Api.Tests`.

## Перевірка

```powershell
dotnet build CrossApp.slnx
dotnet test tests/Core.Tests/Core.Tests.csproj -f net8.0
dotnet test tests/Api.Tests/Api.Tests.csproj -f net10.0
dotnet run --project src/Api/Api.csproj --launch-profile http
```

У режимі Development: `http://localhost:5080/scalar/v1` та `http://localhost:5080/openapi/v1.json`.

**Місце для власних результатів після запуску:**

- `dotnet build`: ___________
- Старі тести Core: ___________
- Нові тести Api.Tests: ___________
- `POST → 201`: ___________
- `GET → 200`: ___________
- `PUT invalid → 400`: ___________
- `DELETE → 204`; `GET → 404`: ___________

> Цей шаблон не стверджує, що тестування виконано. Заповни результати після реального запуску на своєму комп'ютері й додай скриншоти за списком із `lab10-defense.md`.
