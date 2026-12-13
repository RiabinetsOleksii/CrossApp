# ЛР12 — захист (Blazor Interactive Server)

1. У двох терміналах запустити `dotnet run --project src/Api/Api.csproj --launch-profile http` і `dotnet run --project src/Web/Web.csproj --launch-profile http`. Показати порти 5080 та 5090.
2. Відкрити http://localhost:5090/sensors. Для порожнього списку використовувати окрему тестову базу або пошук унікального значення, не видаляти робочу БД без потреби. Натиснути «Додати сенсор», ввести ESP-LAB12, DHT22, 1000, статус New, зберегти. Показати новий рядок; Scalar GET /api/sensors підтверджує ті самі дані.
3. Редагувати створений запис: інтервал 1500, статус Active, локація IoT Lab. Зберегти, показати змінений рядок. Зупинити та перезапустити API — дані залишаються.
4. Порожні контролер/модель та від'ємний інтервал показують локальну DataAnnotations. Щоб продемонструвати саме HTTP 400, ввести правильні контролер, модель й інтервал, Active без локації; сервер поверне errors.Location, повідомлення відобразиться біля поля. Для 409: змінити існуючий Active на New. Для 404: /sensors/S-NOT-FOUND.
5. Перевірити пошук, сортування за моделлю/інтервалом, видалення зі скасуванням і підтвердженням. Зупинити API, оновити Web — повідомлення про недоступність; після запуску API натиснути «Повторити».
6. Показати `src/Web/Web.csproj` (лише Contracts), `src/Web/appsettings.json`, `src/Web/Program.cs` (AddHttpClient), `src/Api/Program.cs` (AddCors/UseCors), `src/Contracts/SensorContracts.cs`, `SensorsApiClient.cs`, `Sensors.razor`, `SensorEdit.razor` (EditContext, ValidationMessageStore, CancellationTokenSource), `SensorEndpoints.cs` (sortBy/direction).
7. Запустити `scripts/lab12-check.ps1` через PowerShell. Показати справжні результати тестів. README: додати PNG списку через `scripts/lab12-add-screenshot.ps1`.

## Питання на захисті

1. **Server vs WASM:** Server виконує C# на сервері, WASM — у браузері. Обрано Interactive Server.
2. **Мережа:** SignalR передає події та зміни UI; HttpClient від Web-сервера до Api передає JSON.
3. **Render mode:** визначає, де компонент інтерактивний. У App.razor глобально обрано InteractiveServerRenderMode, prerender вимкнено.
4. **CORS:** браузер контролює доступ до відповіді іншого origin; Scalar є на origin API, а серверний HttpClient не підпорядковується браузерному CORS.
5. **Типізований клієнт:** одна точка конфігурації адреси, серіалізації, помилок, DI та життєвого циклу HttpClient.
6. **Адреса з конфігурації:** можна змінювати середовища без перекомпіляції сторінок.
7. **400:** читаємо ApiProblem.Errors, додаємо повідомлення до ValidationMessageStore за FieldIdentifier, оновлюємо стан валідації.
8. **Валідація:** клієнт зручний, але його можна обійти; API та Core — єдині авторитетні правила, Web не звертається до БД.
9. **OnInitializedAsync / OnParametersSetAsync:** перший виконується при ініціалізації екземпляра; другий — при отриманні параметрів, зокрема при переході на інший ID.

## Скриншоти

Список після POST, серверна помилка 400 біля Location, редагування, API та Web в терміналах, результат автоматичних тестів; за бажанням CORS і повідомлення при зупиненому API.
