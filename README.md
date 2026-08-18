# Task Planner — персональный планировщик задач (PWA)

Полнофункциональное приложение в стиле Telegram: **.NET 8 Web API + PostgreSQL + React (Vite/TS) + Tailwind**,
упакованное в Docker Compose. Вход по мастер-PIN, списки и канбан-доска с drag-and-drop, RU/EN, тёмная и светлая темы,
устанавливается на iPhone как PWA.

---

## Быстрый старт (Docker)

```bash
cp .env.example .env
```

Заполните в `.env` ключ `JWT_KEY` (минимум 32 случайных символа) и пароль БД, затем:

```bash
docker compose up --build
```

Приложение: <http://localhost:8080> · API за тем же origin по `/api/`.

При первом открытии приложение попросит **создать мастер-PIN** (4–6 цифр). Он хранится как BCrypt-хеш.

### Генерация JWT-ключа

```bash
openssl rand -base64 48
```

---

## Локальная разработка (без Docker)

Требуется .NET SDK 8, Node.js 18+ и запущенный PostgreSQL.

**Backend** (порт 8080, Swagger на `/swagger`):

```bash
cd backend/TaskPlanner.Api
dotnet run
```

**Frontend** (порт 5173, проксирует `/api` на `http://localhost:8080`):

```bash
cd frontend
npm install
npm run dev
```

Строка подключения и ключ JWT переопределяются переменными окружения:

```bash
export ConnectionStrings__Default="Host=localhost;Port=5432;Database=taskplanner;Username=planner;Password=planner"
export Jwt__Key="至少-32-символа-случайного-секрета"
```

Иконки PWA пересоздаются скриптом без внешних зависимостей:

```bash
node frontend/scripts/generate-icons.mjs
```

---

## Структура проекта

```
.
├── docker-compose.yml          # postgres_db + backend_api + frontend_app (Nginx)
├── backend/
│   ├── Dockerfile              # multi-stage: sdk:8.0 → aspnet:8.0, non-root
│   └── TaskPlanner.Api/
│       ├── Models/             # TaskItem, Tag, TaskTag, UserSettings, перечисления
│       ├── Data/               # PlannerDbContext + миграции EF Core
│       ├── Dtos/               # контракты запросов и ответов
│       ├── Services/           # выдача JWT, защита от перебора PIN
│       └── Controllers/        # auth, tasks, tags, settings
└── frontend/
    ├── Dockerfile              # multi-stage: node:20 build → nginx:alpine
    ├── nginx.conf              # SPA-fallback + reverse proxy на backend_api:8080
    ├── scripts/                # генератор иконок PWA
    └── src/
        ├── api/                # fetch-клиент и эндпоинты
        ├── components/         # auth, layout, tasks, kanban, settings, ui
        ├── hooks/              # React Query, тема, автоблокировка
        ├── i18n/               # ru.json / en.json
        ├── lib/                # утилиты, даты, Markdown-рендер
        └── store/              # Zustand: сессия и состояние UI
```

---

## API

| Метод  | Путь                        | Описание                                        |
| ------ | --------------------------- | ----------------------------------------------- |
| GET    | `/api/auth/status`          | Настроен ли мастер-PIN                          |
| POST   | `/api/auth/setup`           | Первичная установка PIN → JWT                   |
| POST   | `/api/auth/login`           | Проверка PIN → JWT (30 дней)                    |
| POST   | `/api/auth/change-pin`      | Смена PIN                                       |
| GET    | `/api/tasks`                | Список: `view`, `status`, `priority`, `search`, `tagId`, `tzOffsetMinutes` |
| GET    | `/api/tasks/{id}`           | Одна задача                                     |
| POST   | `/api/tasks`                | Создание                                        |
| PUT    | `/api/tasks/{id}`           | Полное обновление                               |
| PATCH  | `/api/tasks/{id}/status`    | Смена колонки и позиции (drag-and-drop)         |
| PATCH  | `/api/tasks/{id}/pin`       | Закрепить / открепить                           |
| POST   | `/api/tasks/{id}/duplicate` | Дублировать                                     |
| DELETE | `/api/tasks/{id}`           | Удалить                                         |
| GET/POST/PUT/DELETE | `/api/tags`    | Управление тегами                               |
| GET/PUT | `/api/settings`            | Язык, тема, интервал автоблокировки             |
| GET    | `/health`                   | Проверка живости                                |

Все эндпоинты кроме `/auth/status`, `/auth/setup`, `/auth/login` и `/health` требуют заголовок
`Authorization: Bearer <token>`.

`view` принимает: `all`, `today`, `upcoming`, `pinned`, `completed`.
`tzOffsetMinutes` передаётся клиентом автоматически, чтобы «Сегодня» совпадало с локальным днём пользователя.

---

## Установка на iPhone (PWA)

1. Откройте приложение в Safari.
2. «Поделиться» → **«На экран "Домой"»**.
3. Запуск происходит в standalone-режиме: без адресной строки, с учётом «чёлки» и нижней панели
   (`env(safe-area-inset-*)`), с цветом статус-бара по активной теме.

Раскладка проверялась на ширине 390px (iPhone 12–15): нижняя навигация с центральной кнопкой «+»,
свайпаемые колонки канбана со snap-скроллом, drag-and-drop по длинному нажатию (180 мс), поля ввода 16px
(iOS не зумит при фокусе).

---

## Что добавлено сверх исходного ТЗ

- **`sortOrder`** у задачи — перетаскивание меняет не только колонку, но и позицию внутри неё
  (дробные индексы, без перенумерации всей колонки).
- **Защита от перебора PIN**: 5 неудачных попыток → блокировка на 5 минут, ответ `429` с `Retry-After`.
- **`POST /api/tasks/{id}/duplicate`** и **`PUT /api/tags/{id}`** — действия из ТЗ, которых не было в списке эндпоинтов.
- **`completedAt`** — время завершения задачи.
- **`tzOffsetMinutes`** — корректные «Сегодня» и «Предстоящие» для любого часового пояса.
- **Автоблокировка** проверяется и при возврате в приложение из фона (в PWA таймеры замораживаются).
- **Markdown-рендер без зависимостей** — описания выводятся React-узлами, без `dangerouslySetInnerHTML`.
- **Оптимистичные обновления** статуса, закрепления и удаления — интерфейс отвечает мгновенно, откат при ошибке.
- **Иконки PWA генерируются скриптом** — нет бинарных ассетов в репозитории.

---

## Безопасность

- PIN хранится только как BCrypt-хеш; JWT подписывается HS256, срок жизни 30 дней.
- `Jwt__Key` обязателен в Production — приложение не стартует без него.
- Токен лежит в `localStorage`; при ответе `401` сессия сбрасывается автоматически.
- Приложение рассчитано на одного пользователя. Перед публикацией в интернет поставьте перед ним HTTPS
  (например, Caddy или Nginx с Let's Encrypt) — PWA и Service Worker вне `localhost` работают только по HTTPS.
