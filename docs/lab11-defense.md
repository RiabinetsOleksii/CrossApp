# ЛР11 — захист: EF Core + SQLite (IoT-сенсори)

У методичці приклад складу `ProductRow` → `BatchRow`. У CrossApp твій домен — сенсори, тому відповідність: `SensorRow` → `SensorReadingRow`.

## Що показати та що сказати

1. **Core без EF:** відкрий `src/Core/Core.csproj`. Немає EntityFrameworkCore. «Доменний рівень не знає про БД».
2. **Infrastructure із EF:** `src/Infrastructure/Infrastructure.csproj` — `Microsoft.EntityFrameworkCore.Sqlite` і `Design` 10.x. «Тут ізольована реалізація доступу до SQLite».
3. **1:N:** `src/Infrastructure/Persistence/AppDbContext.cs`. Покажи `HasMany(x => x.Readings).WithOne(...).HasForeignKey(...).OnDelete(DeleteBehavior.Cascade)`. «Один сенсор може мати багато вимірів; при видаленні сенсора видаляються його виміри».
4. **Fluent API:** там же `HasKey`, `IsRequired`, `HasMaxLength`, `HasIndex`. «Налаштовую типи, ключі, індекси та зв'язки без зміни класу Sensor».
5. **Міграція:** `src/Infrastructure/Migrations/*_InitialCreate.cs` — `Up` створює таблиці, `Down` скасовує. `__EFMigrationsHistory` зберігає застосовані міграції. Після інсталяції:
   ```powershell
   dotnet ef migrations list --project src/Infrastructure --startup-project src/Api --context AppDbContext
   dotnet ef database update --project src/Infrastructure --startup-project src/Api --context AppDbContext
   ```
6. **DbContext і DI:** відкрий `src/Api/Program.cs`, знайди `AddDbContext<AppDbContext>` і `AddScoped<EfSensorStore>`. «DbContext не потокобезпечний, тому для кожного HTTP-запиту створюється окремий екземпляр (Scoped)».
7. **Сховище:** `src/Infrastructure/EfSensorStore.cs`. `ToDomain` викликає `Sensor.FromStorageDto` і доменні операції, `AsNoTracking` для читання, `SaveChanges/SaveChangesAsync` для запису.
8. **Постійність:** запусти сервер `dotnet run --project src/Api/Api.csproj --launch-profile http`, у Scalar `http://localhost:5080/scalar/v1` POST /api/sensors зі статусом New, скопіюй id, Ctrl+C, повторно запусти API, GET за тим самим id -> 200.
9. **БД у Git не комітити:** `.gitignore` містить `*.db`, `*.db-wal`, `*.db-shm`; `Migrations` додають до Git. `README.md` містить команди міграцій, конфігурацію й скидання БД.

## Показ таблиць

У DB Browser for SQLite відкрити `<корінь проєкту>/data/app.db`, вкладка «Database Structure»: `Sensors`, `SensorReadings`, `__EFMigrationsHistory`. У Browse Data вибери `Sensors`, продемонструй створений сенсор; `SensorReadings` може бути порожньою, доки ще не реалізовано API вимірювань. Зв'язок 1:N перевіряється тестом.

### Автоматичні тести

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\lab11-check.ps1
```

Серед нових тестів: збереження сенсора між DbContext, асинхронний запис, 1:N із каскадним видаленням. Скрін успішного запуску плюс Scalar POST/GET до і після перезапуску достатні.

## Короткі відповіді на захисті

- **Що таке DbContext?** Одиниця роботи EF: взаємодія з БД, відстеження змін, SaveChanges.
- **Чому Scoped?** DbContext не потокобезпечний; кожен HTTP-запит використовує свій екземпляр.
- **Міграція vs EnsureCreated?** Міграції відстежують та послідовно змінюють схему, EnsureCreated не веде історії міграцій.
- **Up / Down?** Up застосовує зміну схеми; Down відкочує її.
- **Навіщо __EFMigrationsHistory?** Список уже застосованих міграцій.
- **LINQ to Entities vs LINQ to Objects?** Перший переводиться EF у SQL, другий виконується в пам'яті.
- **AsNoTracking?** Читання без відстеження EF для незмінюваних об'єктів.
- **1:N і Cascade?** Одна батьківська сутність має багато дочірніх; каскад видаляє дочірні із батьківською.
- **Чому Row, а не Sensor?** Row має властивості для ORM, Sensor залишається інкапсульованою доменною моделлю.
- **Чому міграції в Git, а app.db ні?** Схему відтворюємо зі скриптів, а локальні дані не переносимо репозиторієм.
