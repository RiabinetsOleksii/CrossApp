<!-- LAB12-START -->
## Лабораторна №12 — Blazor-клієнт до власного API (IoT-сенсори)

**Мета:** завершити наскрізний цикл розробки браузерним клієнтом для перегляду, створення, редагування і видалення сенсорів. Використано **Blazor Web App, Interactive Server (.NET 10)**. C# компонентів виконується на сервері Web; браузер отримує зміни UI через SignalR. Web викликає Api через типізований `HttpClient`, не має залежностей від Core/Infrastructure/EF і не містить рядка підключення до БД.

### Структура

- `src/Contracts` — спільні `SensorDto`, `SaveSensorRequest`, `PagedSensorsResponse`, `SensorState`, `ApiProblem` без посилань на домен або EF. API перетворює доменні об'єкти на транспортні DTO. Перевага: одна схема JSON; недолік: обидва проєкти залежать від версії контракту, тому несумісні зміни потрібно координувати.
- `src/Web` — Blazor, `SensorsApiClient`, локальна `SensorForm`, сторінки списку й форми, стилі.
- `src/Api` — чинні CRUD-маршрути ЛР10, SQLite ЛР11, конфігурована CORS-політика, серверний пошук, сортування та пагінація.
- `tests/Web.Tests` — тести HTTP-клієнта, помилок, валідації та скасування; `tests/Api.Tests/Lab12ApiTests.cs` — CORS і сортування.

### Запуск із кореня CrossApp

Потрібні SDK .NET 10 і .NET 8, `dotnet-ef` 10.x. Якщо база ще не створена, застосувати вже закомічену міграцію (не створювати другу InitialCreate):

```powershell
dotnet restore CrossApp.slnx
dotnet build CrossApp.slnx
dotnet ef database update --project src/Infrastructure --startup-project src/Api --context AppDbContext
```

Термінал 1:

```powershell
dotnet run --project src/Api/Api.csproj --launch-profile http
```

Термінал 2:

```powershell
dotnet run --project src/Web/Web.csproj --launch-profile http
```

- API: http://localhost:5080; Scalar: http://localhost:5080/scalar/v1
- Web: http://localhost:5090/sensors
- Або після збірки запустити обидва процеси: `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\lab12-start.ps1`.

### Конфігурація і CORS

`src/Web/appsettings.json`: `Api:BaseUrl = http://localhost:5080`.
`src/Api/appsettings.json`: `Cors:WebOrigin = http://localhost:5090` і наявний `ConnectionStrings:AppDb = Data Source=data/app.db`.
Змінні середовища: `Api__BaseUrl`, `Cors__WebOrigin`, `ConnectionStrings__AppDb`. Web не використовує останню.
`AddCors` з точним origin та `UseCors("web")` до виконання маршрутів дозволяє майбутньому WASM/іншому браузерному клієнту міжджерельні запити. Interactive Server виконує HTTP-запит на сервері Web, тому браузерний CORS для нього не потрібен. Scalar у тому ж origin, що й API. CORS не замінює авторизацію.

### Сторінки й HTTP-контракт

| Сторінка / дія | UI | HTTP | Коди |
|---|---|---|---|
| Список, пошук, сортування | `/sensors` або `/` | GET `/api/sensors?page=1&pageSize=20&search=...&sortBy=model&direction=asc` | 200, 400 |
| Створення | `/sensors/new` | POST `/api/sensors` | 201, 400, 409 |
| Завантаження форми | `/sensors/{id}` | GET `/api/sensors/{id}` | 200, 404 |
| Редагування | `/sensors/{id}` | PUT `/api/sensors/{id}` | 200, 400, 404, 409 |
| Видалення з підтвердженням | `/sensors` | DELETE `/api/sensors/{id}` | 204, 404 |

Список читає **об'єкт `{items,total}`**, а не масив. Пошук і сортування виконуються в Api перед пагінацією, не в браузері. Допустимі `sortBy`: id, controllerId, model, pingIntervalMs, location, status; `direction`: asc/desc. За замовчуванням збережено старий порядок за id. Сортування відбувається над результатами `ISensorStore` на сервері API, не SQL-провайдером.

Форма використовує `EditForm`, `DataAnnotationsValidator`, `ValidationMessageStore`. Помилки 400 з JSON `errors` прив'язуються до полів незалежно від регістру назв. 409 показується загальним повідомленням; 404, недоступність API та тайм-аут мають окремі повідомлення. Скасування запитів при зміні сторінки здійснюється через `CancellationTokenSource`; переривання клієнтського запиту не гарантує відкочування вже виконаного запису на сервері.

### Перевірка

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\lab12-check.ps1
```

Скрипт відновлює пакети, збирає рішення, запускає Core, Api, Infrastructure і Web тести, перевіряє відсутність DB-залежностей і жорстко заданого localhost у коді Web. Далі smoke запускає справжні Api та Web на вільних тимчасових портах із **окремою** SQLite БД у `artifacts/test-results` і перевіряє CRUD, 400/404/409, CORS, пошук, сортування, повторний запуск. Основний `data/app.db` не видаляється. Smoke перевіряє доступність Web-host, а інтерактивні дії SignalR у браузері перевіряються вручну.

Ручна перевірка: створити DHT22 через Web, знайти у Scalar, створити інший сенсор через Scalar та оновити список Web; змінити інтервал; перезапустити Api. Для реального **400 від сервера**: ввести коректний контролер, модель та інтервал, вибрати Active, залишити локацію порожньою. Для 409: у чинного Active спробувати змінити статус на New. Відкрити відсутній ID, зупинити API й оновити Web, перевірити зрозумілі повідомлення. Видалення перевірити спочатку зі скасуванням, потім із підтвердженням.

### Скріншот списку

Після створення запису зробіть реальний PNG скріншот Web. Додайте його командою `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\lab12-add-screenshot.ps1 -ImagePath "C:\path\list.png"`. Вона копіює знімок у `docs/images/lab12-list.png` та вставляє його в README. До цього скріншот не підміняється макетом.

<!-- LAB12-SCREENSHOT -->

Деталі захисту та відповідність методичці: `docs/lab12-defense.md`, `docs/lab12-verification.md`.
<!-- LAB12-END -->
