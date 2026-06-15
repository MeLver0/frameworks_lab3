# Практическое задание 3: настройки запуска и базовая защита веб-службы

Проект демонстрирует настройку ASP.NET Core веб-службы с явным приоритетом конфигурации, ранней проверкой настроек, CORS-защитой, ограничением частоты запросов, защитными HTTP-заголовками и двумя режимами работы.

## Источники и приоритет настроек

Настройки читаются в таком порядке, где каждый следующий источник переопределяет предыдущий:

1. `appsettings.json`
2. `appsettings.Development.json`
3. переменные окружения с префиксом `PR3_`
4. аргументы командной строки

Основная секция:

```json
{
  "App": {
    "AppMode": "Training",
    "TrustedOrigins": [
      "http://localhost:5173",
      "http://localhost:3000"
    ],
    "RateLimits": {
      "ReadLimitPerMinute": 60,
      "CreateLimitPerMinute": 20,
      "DefaultLimitPerMinute": 30
    },
    "SecurityHeaders": {
      "EnableSecurityHeaders": true,
      "UseNoStoreCache": true
    },
    "Logging": {
      "DetailedErrors": true
    }
  }
}
```

Критичные настройки проверяются до запуска HTTP-службы. Это снижает риск запуска приложения с открытым CORS, пустыми доверенными origin, неверным режимом или слишком мягкими production-лимитами.

## Запуск

Учебный режим:

```powershell
dotnet run
dotnet run -- --mode Training
```

Production через переменные окружения:

```powershell
$env:PR3_App__AppMode="Production"
$env:PR3_App__TrustedOrigins__0="https://example.com"
$env:PR3_App__RateLimits__ReadLimitPerMinute="30"
$env:PR3_App__RateLimits__CreateLimitPerMinute="10"
$env:PR3_App__RateLimits__DefaultLimitPerMinute="20"
$env:PR3_App__Logging__DetailedErrors="false"
dotnet run
```

Production через аргументы командной строки:

```powershell
dotnet run -- --mode Production --origin https://example.com --read-limit 30 --create-limit 10 --default-limit 20 --detailed-errors false
```

## Проверка защиты

CORS:

```powershell
curl -i -H "Origin: http://localhost:5173" http://localhost:5041/api/items
curl -i -H "Origin: http://evil.example" http://localhost:5041/api/items
```

Security headers:

```powershell
curl -i http://localhost:5041/health
```

Ограничение частоты запросов:

```powershell
1..65 | ForEach-Object { curl -i http://localhost:5041/api/items }
1..25 | ForEach-Object { curl -i -Method POST -ContentType "application/json" -Body '{"name":"test"}' http://localhost:5041/api/items }
```

Ошибки в Training и Production:

```powershell
curl -i http://localhost:5041/api/error-demo
```

В `Training` возвращается подробное сообщение. В `Production` внутренние детали скрываются.

## Маршруты

- `GET /api/items` - список элементов.
- `GET /api/items/{id}` - один элемент.
- `POST /api/items` - создание элемента.
- `GET /api/mode` - текущий режим.
- `GET /health` - проверка работоспособности.
- `GET /api/error-demo` - учебная проверка middleware обработки ошибок.

## Тесты

```powershell
dotnet test
```

Тесты покрывают приоритет конфигурации, валидацию настроек, CORS, security headers, rate limiting и различия ошибок между `Training` и `Production`.
