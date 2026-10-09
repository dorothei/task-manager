-- Командный трекер проектов
-- PostgreSQL schema for TaskManager

CREATE EXTENSION IF NOT EXISTS pgcrypto;

-- =========================
-- ENUM TYPES
-- =========================

CREATE TYPE workspace_role AS ENUM (
    'owner',
    'admin',
    'member',
    'viewer'
);

CREATE TYPE project_status AS ENUM (
    'active',
    'archived'
);

CREATE TYPE task_status AS ENUM (
    'backlog',
    'todo',
    'in_progress',
    'review',
    'done'
);

CREATE TYPE task_priority AS ENUM (
    'low',
    'medium',
    'high',
    'critical'
);

-- =========================
-- USERS
-- =========================

CREATE TABLE users (
    id              BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    name            VARCHAR(100) NOT NULL,
    email           VARCHAR(255) NOT NULL UNIQUE,
    password_hash   TEXT NOT NULL,
    created_at      TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at      TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- =========================
-- REFRESH TOKENS
-- =========================

CREATE TABLE refresh_tokens (
    id              BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    user_id         BIGINT NOT NULL,
    token_hash      TEXT NOT NULL UNIQUE,
    expires_at      TIMESTAMPTZ NOT NULL,
    revoked_at      TIMESTAMPTZ,
    created_at      TIMESTAMPTZ NOT NULL DEFAULT NOW(),

    CONSTRAINT fk_refresh_tokens_user
        FOREIGN KEY (user_id)
        REFERENCES users(id)
        ON DELETE CASCADE
);

CREATE INDEX idx_refresh_tokens_user_id
    ON refresh_tokens(user_id);

-- =========================
-- WORKSPACES
-- =========================

CREATE TABLE workspaces (
    id              BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    name            VARCHAR(150) NOT NULL,
    description     TEXT,
    avatar          VARCHAR(20),
    created_at      TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at      TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- =========================
-- WORKSPACE MEMBERS
-- =========================

CREATE TABLE workspace_members (
    id              BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    workspace_id    BIGINT NOT NULL,
    user_id         BIGINT NOT NULL,
    role            workspace_role NOT NULL DEFAULT 'member',
    joined_at       TIMESTAMPTZ NOT NULL DEFAULT NOW(),

    CONSTRAINT uq_workspace_member
        UNIQUE (workspace_id, user_id),

    CONSTRAINT fk_workspace_members_workspace
        FOREIGN KEY (workspace_id)
        REFERENCES workspaces(id)
        ON DELETE CASCADE,

    CONSTRAINT fk_workspace_members_user
        FOREIGN KEY (user_id)
        REFERENCES users(id)
        ON DELETE CASCADE
);

CREATE INDEX idx_workspace_members_user_id
    ON workspace_members(user_id);

CREATE INDEX idx_workspace_members_workspace_id
    ON workspace_members(workspace_id);

-- =========================
-- PROJECTS
-- =========================

CREATE TABLE projects (
    id              BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    workspace_id    BIGINT NOT NULL,
    name            VARCHAR(150) NOT NULL,
    description     TEXT,
    color           VARCHAR(20),
    start_date      DATE,
    deadline        DATE,
    status          project_status NOT NULL DEFAULT 'active',
    created_at      TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at      TIMESTAMPTZ NOT NULL DEFAULT NOW(),

    CONSTRAINT fk_projects_workspace
        FOREIGN KEY (workspace_id)
        REFERENCES workspaces(id)
        ON DELETE CASCADE,

    CONSTRAINT chk_project_dates
        CHECK (deadline IS NULL OR start_date IS NULL OR deadline >= start_date)
);

CREATE INDEX idx_projects_workspace_id
    ON projects(workspace_id);

-- =========================
-- TASKS
-- =========================

CREATE TABLE tasks (
    id              BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    project_id      BIGINT NOT NULL,
    title           VARCHAR(255) NOT NULL,
    description     TEXT,
    status          task_status NOT NULL DEFAULT 'backlog',
    priority        task_priority NOT NULL DEFAULT 'medium',
    assignee_id     BIGINT,
    reporter_id     BIGINT NOT NULL,
    due_date        TIMESTAMPTZ,
    created_at      TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at      TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    parent_task_id  BIGINT,
    tags            TEXT[] NOT NULL DEFAULT '{}',
    progress        DOUBLE PRECISION NOT NULL DEFAULT 0,
    estimate        NUMERIC(8, 2),

    CONSTRAINT fk_tasks_project
        FOREIGN KEY (project_id)
        REFERENCES projects(id)
        ON DELETE CASCADE,

    CONSTRAINT fk_tasks_assignee
        FOREIGN KEY (assignee_id)
        REFERENCES users(id)
        ON DELETE SET NULL,

    CONSTRAINT fk_tasks_reporter
        FOREIGN KEY (reporter_id)
        REFERENCES users(id)
        ON DELETE RESTRICT,

    CONSTRAINT fk_tasks_parent
        FOREIGN KEY (parent_task_id)
        REFERENCES tasks(id)
        ON DELETE CASCADE,

    CONSTRAINT chk_task_not_self_parent
        CHECK (parent_task_id IS NULL OR parent_task_id <> id),

    CONSTRAINT chk_task_estimate
        CHECK (estimate IS NULL OR estimate >= 0),

    CONSTRAINT chk_task_progress
        CHECK (progress >= 0 AND progress <= 100)
);

CREATE INDEX idx_tasks_project_id
    ON tasks(project_id);

CREATE INDEX idx_tasks_assignee_id
    ON tasks(assignee_id);

CREATE INDEX idx_tasks_reporter_id
    ON tasks(reporter_id);

CREATE INDEX idx_tasks_parent_task_id
    ON tasks(parent_task_id);

CREATE INDEX idx_tasks_status
    ON tasks(status);

CREATE INDEX idx_tasks_priority
    ON tasks(priority);

CREATE INDEX idx_tasks_due_date
    ON tasks(due_date);

CREATE INDEX idx_tasks_tags
    ON tasks USING GIN(tags);

-- =========================
-- COMMENTS
-- =========================

CREATE TABLE comments (
    id              BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    task_id         BIGINT NOT NULL,
    user_id         BIGINT NOT NULL,
    content         TEXT NOT NULL,
    created_at      TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at      TIMESTAMPTZ NOT NULL DEFAULT NOW(),

    CONSTRAINT fk_comments_task
        FOREIGN KEY (task_id)
        REFERENCES tasks(id)
        ON DELETE CASCADE,

    CONSTRAINT fk_comments_user
        FOREIGN KEY (user_id)
        REFERENCES users(id)
        ON DELETE RESTRICT,

    CONSTRAINT chk_comment_content
        CHECK (length(trim(content)) > 0)
);

CREATE INDEX idx_comments_task_id
    ON comments(task_id);

-- =========================
-- TASK HISTORY
-- =========================

CREATE TABLE task_history (
    id              BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    task_id         BIGINT NOT NULL,
    user_id         BIGINT NOT NULL,
    field           VARCHAR(100) NOT NULL,
    old_value       TEXT,
    new_value       TEXT,
    created_at      TIMESTAMPTZ NOT NULL DEFAULT NOW(),

    CONSTRAINT fk_task_history_task
        FOREIGN KEY (task_id)
        REFERENCES tasks(id)
        ON DELETE CASCADE,

    CONSTRAINT fk_task_history_user
        FOREIGN KEY (user_id)
        REFERENCES users(id)
        ON DELETE RESTRICT
);

CREATE INDEX idx_task_history_task_id
    ON task_history(task_id);

CREATE INDEX idx_task_history_created_at
    ON task_history(created_at);

-- =========================
-- UPDATED_AT TRIGGER
-- =========================

CREATE OR REPLACE FUNCTION set_updated_at()
RETURNS TRIGGER AS $$
BEGIN
    NEW.updated_at = NOW();
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_users_updated_at
BEFORE UPDATE ON users
FOR EACH ROW
EXECUTE FUNCTION set_updated_at();

CREATE TRIGGER trg_workspaces_updated_at
BEFORE UPDATE ON workspaces
FOR EACH ROW
EXECUTE FUNCTION set_updated_at();

CREATE TRIGGER trg_projects_updated_at
BEFORE UPDATE ON projects
FOR EACH ROW
EXECUTE FUNCTION set_updated_at();

CREATE TRIGGER trg_tasks_updated_at
BEFORE UPDATE ON tasks
FOR EACH ROW
EXECUTE FUNCTION set_updated_at();

CREATE TRIGGER trg_comments_updated_at
BEFORE UPDATE ON comments
FOR EACH ROW
EXECUTE FUNCTION set_updated_at();

-- =========================
-- TEST DATA
-- =========================
-- Passwords below are only placeholders for local development.
-- The backend should normally store real password hashes.

INSERT INTO users (name, email, password_hash)
VALUES
    ('Артём', 'artem@example.com', 'DEV_HASH_CHANGE_ME'),
    ('Иван', 'ivan@example.com', 'DEV_HASH_CHANGE_ME');

INSERT INTO workspaces (name, description, avatar)
VALUES
    ('Командный трекер', 'Тестовое рабочее пространство', '🚀');

INSERT INTO workspace_members (workspace_id, user_id, role)
VALUES
    (1, 1, 'owner'),
    (1, 2, 'member');

INSERT INTO projects (
    workspace_id,
    name,
    description,
    color,
    start_date,
    deadline,
    status
)
VALUES
    (1, 'Backend', 'Разработка серверной части', '#4F46E5', CURRENT_DATE, CURRENT_DATE + 30, 'active'),
    (1, 'Frontend', 'Разработка пользовательского интерфейса', '#16A34A', CURRENT_DATE, CURRENT_DATE + 30, 'active');

INSERT INTO tasks (
    project_id,
    title,
    description,
    status,
    priority,
    assignee_id,
    reporter_id,
    due_date,
    tags,
    estimate
)
VALUES
    (1, 'Создать структуру БД', 'Спроектировать таблицы PostgreSQL', 'done', 'high', 1, 1, NOW() + INTERVAL '3 days', ARRAY['database','postgres'], 4),
    (1, 'Настроить Docker', 'Поднять PostgreSQL через Docker Compose', 'in_progress', 'high', 1, 1, NOW() + INTERVAL '2 days', ARRAY['docker'], 2),
    (1, 'Добавить авторизацию', 'Реализовать регистрацию и вход', 'todo', 'critical', 2, 1, NOW() + INTERVAL '7 days', ARRAY['auth','jwt'], 8),
    (1, 'JWT access token', 'Добавить access-токены', 'backlog', 'high', 2, 1, NOW() + INTERVAL '10 days', ARRAY['jwt'], 4),
    (1, 'Refresh token', 'Добавить обновление access-токена', 'backlog', 'medium', 2, 1, NOW() + INTERVAL '12 days', ARRAY['jwt'], 4),
    (2, 'Страница входа', 'Сделать форму авторизации', 'todo', 'high', 2, 1, NOW() + INTERVAL '5 days', ARRAY['ui','auth'], 5),
    (2, 'Страница регистрации', 'Сделать форму регистрации', 'backlog', 'medium', 2, 1, NOW() + INTERVAL '8 days', ARRAY['ui','auth'], 5),
    (2, 'Список workspace', 'Показать доступные рабочие пространства', 'backlog', 'medium', 1, 1, NOW() + INTERVAL '14 days', ARRAY['ui','workspace'], 5),
    (2, 'Список проектов', 'Показать проекты выбранного workspace', 'backlog', 'low', 1, 1, NOW() + INTERVAL '16 days', ARRAY['ui','projects'], 4),
    (2, 'Доска задач', 'Создать Kanban-доску задач', 'backlog', 'high', 2, 1, NOW() + INTERVAL '20 days', ARRAY['ui','tasks','kanban'], 10);

-- Example comment
INSERT INTO comments (task_id, user_id, content)
VALUES
    (1, 1, 'Структура БД подготовлена.');

-- Example history record
INSERT INTO task_history (task_id, user_id, field, old_value, new_value)
VALUES
    (1, 1, 'status', 'in_progress', 'done');

-- =========================
-- END
-- =========================
