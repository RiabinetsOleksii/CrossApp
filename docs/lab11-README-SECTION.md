
<!-- LAB11-START -->
## Лабораторна №11 — EF Core + SQLite, міграції, зв'язок 1:N

**Тема:** постійне сховище для IoT-сенсорів. `Core` не залежить від EF Core;
`src/Infrastructure` містить `AppDbContext`, `EfSensorStore`, моделі рядків БД і міграції.
HTTP-контракт лабораторної №10 (`/api/sensors`, 5 CRUD-маршрутів, DTO, Scalar) не змінено.

### Вимоги

- .NET SDK 10 (для API/EF) та SDK 8 (попередні Core.Tests). Уже потрібні для ЛР10.
- Пакети EF Core 10 і SQLite завантажуються через `dotnet restore` з NuGet.
- CLI `dotnet-ef` 10.x встановлюється інсталятором (потрібне підключення до інтернету під час першого встановлення).
- Окремі MySQL, PostgreSQL, SQL Server або SQLite Server **не потрібні**.
- Для перегляду `data/app.db` можна за бажанням встановити [DB Browser for SQLite](https://sqlitebrowser.org/dl/) або SQLite Viewer для VS Code.

### Структура і БД

- `src/Infrastructure/Persistence/SensorRow.cs` — таблиця `Sensors` (PK `Id`);
- `src/Infrastructure/Persistence/SensorReadingRow.cs` — таблиця `SensorReadings` (PK `Id`, FK `SensorId`);
- зв'язок **один SensorRow — багато SensorReadingRow**, `DeleteBehavior.Cascade`;
- `src/Infrastructure/Persistence/AppDbContext.cs` — Fluent API: ключі, довжини, обов'язкові поля, FK, індекси;
- `src/Infrastructure/EfSensorStore.cs` — реалізації старого `ISensorStore` та `IAsyncSensorStore`, `AsNoTracking` на читанні, `SaveChanges/SaveChangesAsync` на записі;
- `src/Infrastructure/Migrations/` — міграція `InitialCreate` та snapshot, які генерує інсталятор через офіційний `dotnet ef`;
- `ConnectionStrings:AppDb = "Data Source=data/app.db"` у `src/Api/appsettings.json`;
- фізичний файл — `<корінь репозиторію>/data/app.db`, у `.gitignore`.

> Таблиця `SensorReadings` — окрема persistence-модель для демонстрації 1:N. ЛР11 не додає нових HTTP-маршрутів для показників: це збереже контракт ЛР10. Зв'язок і каскадне видалення перевіряє інтеграційний тест `OneSensor_ManyReadings_AndCascadeDelete`.

### Міграції

Команди з кореня CrossApp:

```powershell
dotnet ef --version
dotnet ef migrations list --project src/Infrastructure --startup-project src/Api --context AppDbContext
dotnet ef database update --project src/Infrastructure --startup-project src/Api --context AppDbContext
```

Якщо міграція ще не створена (зазвичай це автоматично робить інсталятор):

```powershell
dotnet ef migrations add InitialCreate --project src/Infrastructure --startup-project src/Api --context AppDbContext --output-dir Migrations
```

**Не використовуй `EnsureCreated` для основної БД**: міграції дозволяють оновлювати схему без втрати записів. `__EFMigrationsHistory` фіксує застосовані міграції. Згенеровані `.cs` міграції слід комітити, `app.db` — ні.

### Запуск і перевірка

```powershell
cd C:\Users\rabin\CrossApp
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\lab11-check.ps1
dotnet run --project src/Api/Api.csproj --launch-profile http
```

Scalar: `http://localhost:5080/scalar/v1`.

В іншому терміналі виконай перевірку **збереження після перезапуску**:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\lab11-demo-create.ps1
# У терміналі із сервером Ctrl+C; запусти API знову
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\lab11-demo-verify.ps1
```

Тести: існуючі 30 Core + 9 API, а також 3 нові тести Infrastructure (синхронний CRUD, асинхронне оновлення, 1:N із каскадом). Остаточні результати потрібно перевірити локально командою вище.

### Скидання локальної бази (видаляє дані!)

Зупини API, зроби резервну копію `data/app.db`, лише потім:

```powershell
Remove-Item .\data\app.db, .\data\app.db-wal, .\data\app.db-shm -ErrorAction SilentlyContinue
dotnet ef database update --project src/Infrastructure --startup-project src/Api --context AppDbContext
```

### Основні файли для захисту

`src/Core/Core.csproj`, `src/Infrastructure/Infrastructure.csproj`, `src/Infrastructure/Persistence/AppDbContext.cs`, `src/Infrastructure/Migrations/*_InitialCreate.cs`, `src/Infrastructure/EfSensorStore.cs`, `src/Api/Program.cs`, `tests/Infrastructure.Tests/EfSensorStoreTests.cs`.

Додаткові інструкції: `docs/lab11-defense.md` і `docs/lab11-verification.md`.
<!-- LAB11-END -->
