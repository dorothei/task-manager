# 🚀 Task Manager

**Многопользовательская система управления проектами и задачами**, разработанная командой **Owlmighty** в рамках курса по продуктовому программированию. Сервис реализует строгую иерархию рабочих пространств (*Workspaces*), проектов (*Projects*) и расширенное ведение задач (*Tasks*) с ролевым контролем доступа (RBAC), древовидными подзадачами, комментариями и сквозным аудитом изменений.

![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![Entity Framework](https://img.shields.io/badge/EF_Core-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16-316192?style=for-the-badge&logo=postgresql&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-2496ED?style=for-the-badge&logo=docker&logoColor=white)

![React](https://img.shields.io/badge/React-19.1-20232A?style=for-the-badge&logo=react&logoColor=61DAFB)
![TypeScript](https://img.shields.io/badge/TypeScript-5.9-3178C6?style=for-the-badge&logo=typescript&logoColor=white)
![Vite](https://img.shields.io/badge/Vite-7.1-646CFF?style=for-the-badge&logo=vite&logoColor=white)
![React Router](https://img.shields.io/badge/React_Router-7.9-CA4245?style=for-the-badge&logo=reactrouter&logoColor=white)
![Zod](https://img.shields.io/badge/Zod-4.6-3E67B1?style=for-the-badge&logo=zod&logoColor=white)

![Swagger](https://img.shields.io/badge/Swagger-85EA2D?style=for-the-badge&logo=swagger&logoColor=black)
![License](https://img.shields.io/badge/License-MIT-green?style=for-the-badge)
![Status](https://img.shields.io/badge/Status-In_Development-yellow?style=for-the-badge)

---

## 🎯 О проекте

**Task Manager** построен на монорепозитории с четким разделением клиентской и серверной частей:

- **Backend (`TaskManager.Api`)** — REST API на платформе **.NET 10** и **PostgreSQL 16**. Поддерживает нативный маппинг перечислений PostgreSQL (`workspace_role`, `project_status`, `task_status`, `task_priority`) через `NpgsqlDataSourceBuilder`, строгую изоляцию слоев через DTO, гибкую фильтрацию задач и документацию **Swagger UI**.
- **Frontend (`front`)** — SPA на **React 19 + TypeScript 5.9 + Vite 7**, использующее маршрутизацию **React Router 7** и схемы валидации **Zod**.

---

## 🏗️ Архитектура системы

### 🧩 Иерархия сущностей (Domain Model)

```mermaid
flowchart TD
    classDef main fill:#512BD4,stroke:#fff,stroke-width:2px,color:#fff;
    classDef sub fill:#1f2937,stroke:#3b82f6,stroke-width:1.5px,color:#fff;
    classDef detail fill:#111827,stroke:#10b981,stroke-width:1.5px,color:#fff;

    User["👤 User"]:::main
    Workspace["🏢 Workspace"]:::main
    WorkspaceMember["👥 WorkspaceMember<br/>Role: Owner | Admin | Member | Viewer"]:::sub
    Project["📁 Project<br/>Status: Active | Archived"]:::main
    ProjectTask["📝 ProjectTask<br/>Status / Priority / Tags / Progress"]:::sub
    TaskComment["💬 TaskComment"]:::detail
    TaskHistory["📜 TaskHistory<br/>Audit Log"]:::detail

    User -->|"Создает и управляет"| Workspace
    Workspace -->|"Включает"| WorkspaceMember
    User -->|"Участвует через"| WorkspaceMember
    Workspace -->|"Содержит"| Project
    Project -->|"Включает"| ProjectTask
    ProjectTask -->|"Вложенные подзадачи"| ProjectTask
    ProjectTask -->|"Обсуждение"| TaskComment
    ProjectTask -->|"История изменений"| TaskHistory
    User -->|"Исполнитель / Репортер"| ProjectTask

```

## 👥 Роли и матрица доступа (RBAC)

Права участников рассчитываются динамически для каждого рабочего пространства (*Workspace*):

| Действие / Операция | `Owner` | `Admin` | `Member` | `Viewer` |
| --- | --- | --- | --- | --- |
| Просмотр воркспейса и проектов | ✅ | ✅ | ✅ | ✅ |
| Приглашение участников | ✅ | ✅ | ❌ | ❌ |
| Изменение роли участника | ✅ | ❌ *(не может менять Owner)*<br> | ❌ | ❌ |
| Исключение участника | ✅ | ✅ *(кроме Owner)*<br> | ❌ | ❌ |
| Полное удаление воркспейса | ✅ | ❌ | ❌ | ❌ |
| Создание / редактирование / архивация проекта | ✅ | ✅ | ❌ | ❌ |
| Создание и редактирование задач | ✅ | ✅ | ✅ | ❌ |
| Смена статуса задачи | ✅ | ✅ | ✅ | ❌ |
| Добавление комментариев | ✅ | ✅ | ✅ | ❌ |
| Удаление чужих комментариев | ✅ | ✅ | ❌ | ❌ |

## 📂 Структура репозитория

```
taskmanager/
│
├── TaskManager.Api/                  # 🔧 Backend: ASP.NET Core Web API (.NET 10)
│   ├── Controllers/                  # Контроллеры эндпоинтов
│   │   ├── ProjectsController.cs     # Управление проектами воркспейса
│   │   ├── TaskCommentsController.cs # Комментарии к задачам
│   │   ├── TasksController.cs        # Задачи, смена статуса, фильтрация, аудит
│   │   └── WorkspacesController.cs   # Рабочие пространства и участники
│   ├── Data/
│   │   └── TaskManagerDbContext.cs   # EF Core DbContext, маппинг PostgreSQL Enums
│   ├── DTOs/                         # Контракты входных/выходных данных
│   ├── Models/                       # Доменные сущности (Workspace, Project, ProjectTask и др.)
│   ├── Services/                     # Сервисный слой бизнес-логики (TaskService)
│   ├── appsettings.Development.json  # Конфигурация локальной БД
│   └── Program.cs                    # Конфигурация DI, NpgsqlDataSource и Swagger UI
│
├── front/                            # 🎨 Frontend: React 19 + TypeScript + Vite
│   ├── public/                       # Статические ресурсы
│   ├── src/                          # Исходный код SPA
│   ├── index.html                    # Точка входа в приложение
│   ├── package.json                  # Скрипты и зависимости
│   ├── pnpm-lock.yaml                # Lockfile пакетов
│   └── vite.config.ts                # Конфигурация Vite
│
├── docker-compose.yml                # Сервисы Docker (PostgreSQL 16)
├── init.sql                          # Схема БД, Enum-типы, триггеры и тестовый seed
├── TaskManager.slnx                  # Solution-файл проекта
└── README.md                         # Документация проекта

```

## 🛠️ Технологический стек

### Backend

* **Платформа:** .NET 10 (C#)
* **Web-фреймворк:** ASP.NET Core Web API
* **ORM:** Entity Framework Core 10
* **СУБД:** PostgreSQL 16 (с нативными enum-типами `workspace_role`, `project_status`, `task_status`, `task_priority`)
* **Драйвер БД:** Npgsql.EntityFrameworkCore.PostgreSQL 10
* **Документация:** Swagger / OpenAPI (Swashbuckle 10)

### Frontend

* **Фреймворк:** React 19
* **Язык:** TypeScript 5.9
* **Сборка:** Vite 7.1
* **Маршрутизация:** React Router 7.9
* **Валидация схем:** Zod 4.6

### Инфраструктура

* **Контейнеризация:** Docker & Docker Compose
* **Контроль версий:** Git / GitHub

## 🚀 Быстрый старт

### 📋 Требования

* [.NET 10 SDK](https://dotnet.microsoft.com/download)
* [Node.js 20+](https://nodejs.org/) и пакетный менеджер `pnpm` (или `npm`)
* [Docker Desktop](https://www.docker.com/products/docker-desktop/)

### 1️⃣ База данных (Docker)

Запустите контейнер PostgreSQL из корня репозитория:

```bash
docker compose up -d

```

> Контейнер автоматически применит файл `init.sql`: создаст все необходимые таблицы, кастомные типы перечислений, триггеры обновления `updated_at` и тестовый seed с пользователями и проектами.

### 2️⃣ Запуск Backend API

```bash
cd TaskManager.Api
dotnet restore
dotnet run

```

* 📖 **Swagger UI:** `http://localhost:5003/swagger` (или порт из `launchSettings.json`)

### 3️⃣ Запуск Frontend клиента

В отдельном окне терминала:

```bash
cd front
pnpm install
# или: npm install

pnpm dev
# или: npm run dev

```

* 🌐 **Клиентское приложение:** `http://localhost:5173`

---

## 📘 Документация API

### 🏢 Workspaces (Рабочие пространства)

| Метод | Эндпоинт | Описание | Доступ |
| --- | --- | --- | --- |
| `GET` | `/api/workspaces` | Список воркспейсов текущего пользователя | Участник |
| `POST` | `/api/workspaces` | Создание нового воркспейса | Авторизован |
| `GET` | `/api/workspaces/{id}` | Детали воркспейса со списком участников | Участник |
| `PUT` | `/api/workspaces/{id}` | Обновление информации о воркспейсе | Owner / Admin |
| `DELETE` | `/api/workspaces/{id}` | Полное удаление воркспейса | Owner |
| `POST` | `/api/workspaces/{id}/members` | Приглашение участника с ролью | Owner / Admin |
| `PUT` | `/api/workspaces/{id}/members/{userId}` | Изменение роли участника | Owner |
| `DELETE` | `/api/workspaces/{id}/members/{userId}` | Исключение участника из воркспейса | Owner / Admin |

### 📁 Projects (Проекты)

| Метод | Эндпоинт | Описание | Доступ |
| --- | --- | --- | --- |
| `GET` | `/api/workspaces/{wsId}/projects` | Список проектов выбранного воркспейса | Участник |
| `POST` | `/api/workspaces/{wsId}/projects` | Создание проекта внутри воркспейса | Owner / Admin |
| `GET` | `/api/projects/{id}` | Просмотр детальной информации о проекте | Участник |
| `PUT` | `/api/projects/{id}` | Редактирование проекта (дедлайн, статус, цвет) | Owner / Admin |
| `DELETE` | `/api/projects/{id}` | Архивация / удаление проекта | Owner / Admin |
 
### 📝 Tasks (Задачи, Комментарии, Аудит)

| Метод | Эндпоинт | Описание | Доступ |
| --- | --- | --- | --- |
| `GET` | `/api/tasks` | Задачи с фильтрацией по проекту, статусу и тегам | Участник |
| `POST` | `/api/tasks` | Создание задачи (включая привязку подзадач) | Участник |
| `GET` | `/api/tasks/{id}` | Получение задачи по идентификатору | Участник |
| `PATCH` | `/api/tasks/{id}` | Частичное обновление задачи (статус, прогресс) | Участник |
| `DELETE` | `/api/tasks/{id}` | Удаление задачи и каскадное удаление подзадач | Участник |
| `GET` | `/api/tasks/{id}/history` | История всех изменений полей задачи (Audit log) | Участник |
| `GET` | `/api/tasks/{taskId}/comments` | Список комментариев к задаче | Участник |
| `POST` | `/api/tasks/{taskId}/comments` | Добавление комментария к задаче | Участник |
| `DELETE` | `/api/tasks/{taskId}/comments/{commentId}` | Удаление комментария | Автор / Admin |

## 👥 Команда разработки Owlmighty

Проект разрабатывается командой **Owlmighty** в рамках курса по **продуктовому программированию**:

| 🎯 Роль | Зона ответственности | 🔗 GitHub |
| --- | --- | --- |
| Backend-разработчик | Workspaces, Projects, RBAC Permissions, EF Mapping | [@dorothei](https://github.com/dorothei) |
| Backend-разработчик | Infrastructure, Auth Service, JWT & Refresh Tokens | [@shtt3red](https://github.com/shtt3red) |
| Backend-разработчик | Tasks Engine, Subtasks, Comments & Audit Log | [@bajwas3](https://github.com/bajwas3) |
| Frontend-разработчик | Client Architecture, Routing, API Integration | [@qweezy22](https://github.com/qweezy22) |
| Frontend-разработчик | UI/UX Components, State Management & Styles | [@munovsky](https://github.com/munovsky) |


## 📄 Лицензия

Проект распространяется под лицензией **MIT**. Подробная информация находится в файле [LICENSE](https://www.google.com/search?q=LICENSE).

