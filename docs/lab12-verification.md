# ЛР12 — відповідність вимогам та перевірка

| Завдання методички | Реалізація |
|---|---|
| 1. src/Web і режим | Web.csproj, App.razor, Interactive Server, README |
| 2. Api:BaseUrl | Web/appsettings.json; немає localhost у .cs/.razor |
| 3. AddHttpClient | Web/Program.cs, SensorsApiClient |
| 4. CORS | Api/Program.cs, Cors:WebOrigin; тест точного origin |
| 5. Список | Sensors.razor, loading/empty/error, пагінація |
| 6. Create/edit | SensorEdit.razor, SensorForm, DataAnnotations, POST/PUT, серверні поля |
| 7. Збої | ApiResult, 400/404/409/мережа/тайм-аут |
| 8. README | інсталятор оновлює розділ без втрати попередніх; скрипт реального PNG |
| Д1. Видалення | підтвердження, DELETE, повторне завантаження даних без reload |
| Д2. Пошук/сортування | query-параметри, Api сортує до пагінації |
| Д3. Contracts | одна бібліотека DTO, окремий wire enum, Web не посилається на Core |
| Д4. Cancellation | CTS для завантажень, переходів між ID, Dispose, усі HTTP-методи |

Перевірено під час підготовки: поточні файли GitHub (API, DTO, EF, solution, README), відповідність JSON, маршрутам, конфігурації та всі 12 пункти реалізації за кодом. На середовищі підготовки немає .NET SDK і PowerShell, тому компіляцію й фактичні тести не заявлено як пройдені. Виконати `scripts/lab12-check.ps1` на ПК з .NET 10/8. Ручну браузерну перевірку, справжній скріншот списку і коміт Lab12 виконати після запуску; вони не вважаються завершеними заочно.

Після успішної перевірки `git status`, `git add -A`, `git diff --cached --stat`, `git ls-files -- "*.zip" "*.db" "*.db-shm" "*.db-wal"`, `git commit -m "feat: add lab12 Blazor sensor client"`, `git push origin main`. Перевірити, що зайвих файлів немає; не комітити локальну БД або інсталятор.
