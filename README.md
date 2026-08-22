# Task Planner

Однопользовательский планировщик задач для самостоятельного хостинга. Список и канбан-доска в вебе,
Telegram-бот как второй полноценный интерфейс. Вход по мастер-PIN, устанавливается на iPhone как PWA.

**Стек:** ASP.NET Core 8 + EF Core 8 + PostgreSQL 16 · React 18 + Vite 5 + TypeScript + Tailwind ·
Docker Compose.

---

## Возможности

**Задачи.** Название, Markdown-описание, срок, важность (4 уровня), статус (3 колонки), теги,
закрепление, дублирование. Фильтры: все, сегодня, предстоящие, закреплённые, выполненные. Поиск
по названию, описанию и именам тегов.

**Канбан.** Карточка перетаскивается за любое место, колонки перестраиваются во время перетаскивания.
Позиция внутри колонки хранится дробным `sortOrder`, поэтому перенос пишет одну строку в БД.
Мышью — после 6 px, пальцем — после удержания 200 мс, чтобы свайп продолжал прокручивать колонку.

**Telegram-бот.** Напоминания о сроке за 30/15/5/0 минут: приходит карточка задачи с описанием,
сроком в часовом поясе пользователя, важностью, статусом и тегами. Из бота доступно то же, что в
приложении: списки, создание, смена срока, важности и статуса, закрепление, редактирование, удаление,
поиск, настройки напоминаний. Интерфейс на inline-кнопках, RU/EN.

**Прочее.** Тёмная и светлая темы, RU/EN, автоблокировка по бездействию, оптимистичные обновления,
PWA со standalone-режимом и safe-area.

---

## Запуск

### Скриптом (Windows, локальная разработка)

Нужны .NET SDK 8, Node.js 18+ и запущенный PostgreSQL.

```
start.cmd
```

Скрипт проверяет зависимости и доступность БД, ставит `npm install` при первом запуске, поднимает API
и веб-клиент, ждёт готовности API и открывает браузер. `Ctrl+C` останавливает оба.

Параметры: `start.cmd -ApiPort 8081 -WebPort 5174 -DbHost 192.168.1.10 -NoBrowser`.

Поднять только базу: `docker compose up -d postgres_db`.

### Docker (полный стек)

```bash
cp .env.example .env          # задайте JWT_KEY: openssl rand -base64 48
docker compose up --build
```

Приложение на <http://localhost:8080>, API за тем же origin по `/api/`.

### Вручную

```bash
cd backend/TaskPlanner.Api && dotnet run -- --environment Development   # :8080, Swagger на /swagger
cd frontend && npm install && npm run dev                               # :5173, проксирует /api на :8080
```

При первом открытии приложение попросит создать мастер-PIN (4–6 цифр), он хранится как BCrypt-хеш.

---

## Конфигурация

Переменные окружения, двойное подчёркивание = вложенность.

| Переменная | Назначение |
| --- | --- |
| `ConnectionStrings__Default` | строка подключения Npgsql |
| `Jwt__Key` | секрет HS256, обязателен в Production, от 32 символов; в Development подставляется временный |
| `Jwt__Issuer` / `Jwt__Audience` / `Jwt__ExpiryDays` | по умолчанию `TaskPlanner` / `TaskPlannerApp` / `30` |
| `Cors__AllowedOrigins__0…` | список origin; пусто = разрешить любой, безопасно только за встроенным прокси |
| `ASPNETCORE_ENVIRONMENT` | `Development` включает Swagger |
| `VITE_API_PROXY_TARGET` | куда dev-сервер Vite проксирует `/api` (по умолчанию `http://localhost:8080`) |

Локальная база:

```sql
CREATE ROLE planner LOGIN PASSWORD 'planner';
CREATE DATABASE taskplanner OWNER planner;
```

---

## Подключение Telegram-бота

1. `/newbot` у [@BotFather](https://t.me/BotFather), скопировать токен.
2. Настройки → «Уведомления в Telegram» → вставить токен → «Подключить».
3. Перейти по появившейся ссылке на бота и нажать «Start» — чат привяжется.
4. Включить напоминания и выбрать интервалы.

Команды бота: `/menu`, `/today`, `/upcoming`, `/overdue`, `/all`, `/new Название`, `/find слово`,
`/settings`, `/help`. Обычный текст без команды становится новой задачей.

Срок можно задать текстом: `18:00`, `25.12 18:30`, `завтра 9:00`, `+2ч`, `+45м`.

Часовой пояс бот берёт из настроек, куда его записывает веб-клиент при открытии. Пока приложение не
открывали ни разу, сроки форматируются в UTC.

---

## API

Базовый путь `/api`, JSON в camelCase, перечисления строками (`"InProgress"`, `"Urgent"`), ошибки в
формате `ProblemDetails`. Всё, кроме `/api/auth/status`, `/api/auth/setup`, `/api/auth/login` и
`/health`, требует заголовок `Authorization: Bearer <token>`.

| Метод | Путь | Описание |
| --- | --- | --- |
| GET | `/api/auth/status` | настроен ли PIN |
| POST | `/api/auth/setup` · `/login` · `/change-pin` | PIN → JWT на 30 дней |
| GET | `/api/tasks` | список; `view`, `status`, `priority`, `search`, `tagId`, `tzOffsetMinutes` |
| POST | `/api/tasks` | создать |
| GET/PUT/DELETE | `/api/tasks/{id}` | прочитать, полностью обновить, удалить |
| PATCH | `/api/tasks/{id}/status` | смена колонки и позиции |
| PATCH | `/api/tasks/{id}/pin` | закрепить / открепить |
| POST | `/api/tasks/{id}/duplicate` | дублировать |
| GET/POST | `/api/tags` | список и создание тега |
| PUT/DELETE | `/api/tags/{id}` | переименовать, удалить |
| GET/PUT | `/api/settings` | язык, тема, автоблокировка, часовой пояс, напоминания |
| POST | `/api/settings/telegram/bot-token` | сохранить токен бота |
| POST | `/api/settings/telegram/link/start` · `/unlink` · `/test` | привязка чата и тестовое сообщение |
| GET | `/api/settings/telegram/link/status` | привязан ли чат |
| GET | `/health` | проверка живости |

`view` принимает `all`, `today`, `upcoming`, `pinned`, `completed`. `today` включает просроченные
незавершённые задачи. `tzOffsetMinutes` клиент передаёт сам, чтобы «Сегодня» совпадало с локальным днём.

Защита от перебора PIN: 5 неудачных попыток за 15 минут → блокировка IP на 5 минут, ответ `429` с
`Retry-After`.

---

## Структура

```
.
├── start.ps1 / start.cmd         # локальный запуск обоих серверов
├── docker-compose.yml            # postgres_db + backend_api + frontend_app (Nginx)
├── PROJECT.md                    # подробное описание архитектуры
├── backend/TaskPlanner.Api/
│   ├── Models/                   # TaskItem, Tag, TaskTag, UserSettings, TaskReminder
│   ├── Data/                     # PlannerDbContext + миграции EF Core
│   ├── Dtos/                     # контракты запросов и ответов
│   ├── Controllers/              # auth, tasks, tags, settings, telegram
│   └── Services/
│       ├── Telegram/             # клиент Bot API, long polling, меню, напоминания
│       └── …                     # выдача JWT, защита от перебора PIN
└── frontend/src/
    ├── api/                      # fetch-клиент и эндпоинты
    ├── components/               # auth, layout, tasks, kanban, settings, ui
    ├── hooks/                    # React Query, тема, автоблокировка, часовой пояс
    ├── i18n/                     # ru.json / en.json
    ├── lib/                      # утилиты, даты, Markdown-рендер
    └── store/                    # Zustand: сессия и состояние UI
```

---

## Безопасность

- PIN хранится только как BCrypt-хеш, JWT подписывается HS256.
- Токен бота лежит в БД в открытом виде — доступ к базе означает доступ к боту.
- Токен сессии в `localStorage`, при `401` сессия сбрасывается.
- Смена PIN не отзывает уже выданные токены.
- Приложение рассчитано на одного пользователя. Перед публикацией в интернет поставьте перед ним
  HTTPS — PWA и Service Worker вне `localhost` работают только по HTTPS.

## Ограничения

Автоматических тестов нет. Многопользовательский режим потребует `UserId` во всех таблицах и
переписывания запросов. Состояние защиты от перебора хранится в памяти и сбрасывается при перезапуске.
Прикреплённых файлов, подзадач и повторяющихся задач нет.
