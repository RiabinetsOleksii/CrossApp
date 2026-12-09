# ЛР11 — контроль готовності 9 основних завдань

1. `src/Infrastructure` створено, у `Core.csproj` немає EF Core.
2. `SensorRow` і `SensorReadingRow` — окремі EF-моделі, `Core.Domain.Sensor` не змінено; 1:N.
3. `AppDbContext`: рядковий PK Sensor, обов'язкові поля й обмеження довжини, FK і Cascade, індекси.
4. ConnectionStrings:AppDb + формування абсолютного шляху з ContentRootPath і кореня рішення, каталог data створюється.
5. `EfSensorStore`: незмінний `ISensorStore`, `AsNoTracking`, `SaveChanges`; підтримка `IAsyncSensorStore` із ToListAsync/SaveChangesAsync.
6. У `Program.cs` заміна InMemory/Singleton на `AddDbContext` + `AddScoped`, маршрути/DTO не змінені.
7. `InitialCreate` генерує офіційний dotnet-ef у папці `src/Infrastructure/Migrations`; `database update` створює `Sensors`, `SensorReadings`, `__EFMigrationsHistory`.
8. Демонстрація: POST, Ctrl+C, перезапуск, GET за попереднім ID -> 200.
9. `*.db`, `*.db-wal`, `*.db-shm` у .gitignore, README доповнено; міграції в Git після commit.

## Важливе

- Окремий сервер СУБД не потрібен. SQLite — файл `data/app.db`.
- CLI `dotnet-ef` версії 10 встановлює інсталятор. Пакети EF Core підтягує NuGet.
- DB Browser for SQLite — необов'язковий, але зручний для скриншотів.
- Методичка не містить окремого списку додаткових завдань. Стара асинхронна абстракція Core з ЛР10 збережена й реалізована повністю.
- `data/app.db` створюється після інсталяції, не зберігається у ZIP і не комітиться.
- Якщо тест або EF-команда впали через інтернет чи відсутність SDK, не вважай роботу підтвердженою: виправ причину та повтори `install-lab11.ps1`.
