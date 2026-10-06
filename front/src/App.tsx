import { useState, type FormEvent } from 'react'
import {
  Link,
  Navigate,
  Outlet,
  Route,
  Routes,
  useLocation,
  useNavigate,
  useParams,
} from 'react-router-dom'

const AUTH_KEY = 'owlmighty-auth'
const CURRENT_EMAIL_KEY = 'owlmighty-current-email'
const USERS_KEY = 'owlmighty-users'
const WORKSPACES_KEY = 'owlmighty-workspaces'

type AuthStep = 'email' | 'password' | 'register' | 'reset'
type MemberRole = 'owner' | 'admin' | 'member' | 'viewer'
type WorkspaceTab = 'tasks' | 'members'

type User = {
  email: string
  nickname: string
  password: string
}

type Member = {
  id: string
  email: string
  nickname: string
  role: MemberRole
}

type Task = {
  id: string
  title: string
  description: string
  status: 'todo' | 'in_progress' | 'done'
  assigneeEmail: string
}

type Workspace = {
  id: string
  name: string
  description: string
  createdAt: string
  members: Member[]
  tasks: Task[]
}

function readStorage<T>(key: string, fallback: T): T {
  try {
    const value = window.localStorage.getItem(key)
    return value ? (JSON.parse(value) as T) : fallback
  } catch {
    return fallback
  }
}

function getRegisteredUsers() {
  return readStorage<User[]>(USERS_KEY, [])
}

function getWorkspaces() {
  return readStorage<Workspace[]>(WORKSPACES_KEY, [])
}

function saveWorkspaces(workspaces: Workspace[]) {
  window.localStorage.setItem(WORKSPACES_KEY, JSON.stringify(workspaces))
}

function getIsAuthenticated() {
  return (
    window.localStorage.getItem(AUTH_KEY) === 'true' ||
    window.sessionStorage.getItem(AUTH_KEY) === 'true'
  )
}

function ProtectedRoute() {
  return getIsAuthenticated() ? <Outlet /> : <Navigate to="/login" replace />
}

function LoginPage() {
  const navigate = useNavigate()
  const location = useLocation()
  const [step, setStep] = useState<AuthStep>('email')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [nickname, setNickname] = useState('')
  const [confirmation, setConfirmation] = useState('')
  const [remember, setRemember] = useState(true)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  const completeAuth = (authenticatedEmail: string) => {
    window.localStorage.setItem(CURRENT_EMAIL_KEY, authenticatedEmail)

    if (remember) {
      window.localStorage.setItem(AUTH_KEY, 'true')
      window.sessionStorage.removeItem(AUTH_KEY)
    } else {
      window.localStorage.removeItem(AUTH_KEY)
      window.sessionStorage.setItem(AUTH_KEY, 'true')
    }

    const destination = (location.state as { from?: string } | null)?.from ?? '/workspaces'
    navigate(destination, { replace: true })
  }

  const handleEmailSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    const normalizedEmail = email.trim().toLowerCase()

    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(normalizedEmail)) {
      setError('Введите корректный email.')
      return
    }

    setEmail(normalizedEmail)
    setError('')
    setNotice('')

    const userExists = getRegisteredUsers().some((user) => user.email === normalizedEmail)
    setStep(userExists ? 'password' : 'register')
  }

  const handlePasswordSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    const user = getRegisteredUsers().find((entry) => entry.email === email)

    if (!user || user.password !== password) {
      setError('Проверьте пароль и попробуйте ещё раз.')
      return
    }

    setError('')
    completeAuth(email)
  }

  const handleRegisterSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()

    if (!nickname.trim()) {
      setError('Введите никнейм.')
      return
    }

    if (password.length < 6) {
      setError('Пароль должен содержать минимум 6 символов.')
      return
    }

    if (password !== confirmation) {
      setError('Пароли не совпадают.')
      return
    }

    const users = getRegisteredUsers()
    users.push({ email, nickname: nickname.trim(), password })
    window.localStorage.setItem(USERS_KEY, JSON.stringify(users))
    setError('')
    completeAuth(email)
  }

  const handleResetSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()

    if (password.length < 6) {
      setError('Новый пароль должен содержать минимум 6 символов.')
      return
    }

    if (password !== confirmation) {
      setError('Пароли не совпадают.')
      return
    }

    const users = getRegisteredUsers()
    const userIndex = users.findIndex((user) => user.email === email)

    if (userIndex === -1) {
      setError('Аккаунт с таким email не найден.')
      return
    }

    users[userIndex] = { ...users[userIndex], password }
    window.localStorage.setItem(USERS_KEY, JSON.stringify(users))
    setPassword('')
    setConfirmation('')
    setError('')
    setNotice('Пароль изменён. Теперь войдите с новым паролем.')
    setStep('password')
  }

  const resetToEmail = () => {
    setStep('email')
    setError('')
    setNotice('')
    setPassword('')
    setConfirmation('')
  }

  const startPasswordReset = () => {
    setStep('reset')
    setError('')
    setNotice('')
    setPassword('')
    setConfirmation('')
  }

  return (
    <main className="auth-page">
      <section className="auth-card" aria-label="Авторизация Owlmighty">
        <div className="product-name auth-product-name">Owlmighty</div>

        {step === 'email' && (
          <div className="auth-step" key="email">
            <div className="step-heading">
              <h1>Какой у вас email?</h1>
              <p>Введите email, чтобы продолжить.</p>
            </div>
            <form className="auth-form" onSubmit={handleEmailSubmit} noValidate>
              <label className="field">
                <span className="sr-only">Email</span>
                <input
                  type="email"
                  value={email}
                  onChange={(event) => setEmail(event.target.value)}
                  placeholder="Введите email..."
                  autoComplete="email"
                  autoFocus
                />
              </label>
              {error && <p className="form-error" role="alert">{error}</p>}
              <button className="action-button" type="submit">Продолжить с email</button>
            </form>
            <p className="back-link">Уже есть аккаунт? Введите свой email выше.</p>
          </div>
        )}

        {step === 'password' && (
          <div className="auth-step" key="password">
            <div className="step-heading">
              <h1>Введите пароль</h1>
              <p>{email}</p>
            </div>
            {notice && <p className="form-notice" role="status">{notice}</p>}
            <form className="auth-form" onSubmit={handlePasswordSubmit} noValidate>
              <label className="field">
                <span className="sr-only">Пароль</span>
                <input
                  type="password"
                  value={password}
                  onChange={(event) => setPassword(event.target.value)}
                  placeholder="Введите пароль..."
                  autoComplete="current-password"
                  autoFocus
                />
              </label>
              <label className="checkbox-label">
                <input
                  type="checkbox"
                  checked={remember}
                  onChange={(event) => setRemember(event.target.checked)}
                />
                <span>Запомнить меня</span>
              </label>
              {error && <p className="form-error" role="alert">{error}</p>}
              <button className="action-button" type="submit">Войти</button>
            </form>
            <button className="back-link back-button" type="button" onClick={startPasswordReset}>
              Забыли пароль?
            </button>
            <button className="back-link back-button secondary-back" type="button" onClick={resetToEmail}>
              Назад
            </button>
          </div>
        )}

        {step === 'register' && (
          <div className="auth-step" key="register">
            <div className="step-heading">
              <h1>Создайте аккаунт</h1>
              <p>Похоже, вы ещё не зарегистрированы. Давайте начнём.</p>
            </div>
            <form className="auth-form" onSubmit={handleRegisterSubmit} noValidate>
              <label className="field">
                <span className="sr-only">Никнейм</span>
                <input
                  type="text"
                  value={nickname}
                  onChange={(event) => setNickname(event.target.value)}
                  placeholder="Никнейм..."
                  autoComplete="nickname"
                  autoFocus
                />
              </label>
              <label className="field">
                <span className="sr-only">Пароль</span>
                <input
                  type="password"
                  value={password}
                  onChange={(event) => setPassword(event.target.value)}
                  placeholder="Пароль..."
                  autoComplete="new-password"
                />
              </label>
              <label className="field">
                <span className="sr-only">Подтверждение пароля</span>
                <input
                  type="password"
                  value={confirmation}
                  onChange={(event) => setConfirmation(event.target.value)}
                  placeholder="Подтверждение пароля..."
                  autoComplete="new-password"
                />
              </label>
              {error && <p className="form-error" role="alert">{error}</p>}
              <button className="action-button" type="submit">Зарегистрироваться</button>
            </form>
            <button className="back-link back-button" type="button" onClick={resetToEmail}>Назад</button>
          </div>
        )}

        {step === 'reset' && (
          <div className="auth-step" key="reset">
            <div className="step-heading">
              <h1>Сброс пароля</h1>
              <p>{email}</p>
            </div>
            <form className="auth-form" onSubmit={handleResetSubmit} noValidate>
              <label className="field">
                <span className="sr-only">Новый пароль</span>
                <input
                  type="password"
                  value={password}
                  onChange={(event) => setPassword(event.target.value)}
                  placeholder="Новый пароль..."
                  autoComplete="new-password"
                  autoFocus
                />
              </label>
              <label className="field">
                <span className="sr-only">Подтверждение пароля</span>
                <input
                  type="password"
                  value={confirmation}
                  onChange={(event) => setConfirmation(event.target.value)}
                  placeholder="Повторите новый пароль..."
                  autoComplete="new-password"
                />
              </label>
              {error && <p className="form-error" role="alert">{error}</p>}
              <button className="action-button" type="submit">Сохранить пароль</button>
            </form>
            <button className="back-link back-button" type="button" onClick={() => setStep('password')}>
              Назад ко входу
            </button>
          </div>
        )}
      </section>
    </main>
  )
}

function WorkspaceListPage() {
  const navigate = useNavigate()
  const [workspaces, setWorkspaces] = useState(getWorkspaces)
  const [isCreateOpen, setIsCreateOpen] = useState(false)
  const [name, setName] = useState('')
  const [description, setDescription] = useState('')
  const [error, setError] = useState('')

  const handleLogout = () => {
    window.localStorage.removeItem(AUTH_KEY)
    window.sessionStorage.removeItem(AUTH_KEY)
    window.localStorage.removeItem(CURRENT_EMAIL_KEY)
    navigate('/login', { replace: true })
  }

  const handleCreateWorkspace = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()

    if (!name.trim()) {
      setError('Введите название пространства.')
      return
    }

    const email = window.localStorage.getItem(CURRENT_EMAIL_KEY) ?? ''
    const user = getRegisteredUsers().find((entry) => entry.email === email)
    const workspace: Workspace = {
      id: crypto.randomUUID(),
      name: name.trim(),
      description: description.trim(),
      createdAt: new Date().toISOString(),
      members: [{
        id: crypto.randomUUID(),
        email,
        nickname: user?.nickname ?? email.split('@')[0] ?? 'Участник',
        role: 'owner',
      }],
      tasks: [],
    }
    const nextWorkspaces = [...workspaces, workspace]

    saveWorkspaces(nextWorkspaces)
    setWorkspaces(nextWorkspaces)
    setIsCreateOpen(false)
    setName('')
    setDescription('')
    setError('')
    navigate(`/workspaces/${workspace.id}`)
  }

  return (
    <div className="workspace-shell">
      <header className="workspace-header">
        <Link className="product-name" to="/workspaces">Owlmighty</Link>
        <div className="workspace-header-actions">
          <button className="logout-button" type="button" onClick={handleLogout}>Выйти</button>
        </div>
      </header>

      <main className="workspace-main">
        <div className="workspace-heading">
          <div>
            <p className="eyebrow">Рабочее пространство</p>
            <h1>Мои пространства</h1>
            <p>Ваши команды и проекты в одном месте.</p>
          </div>
          <button className="secondary-button" type="button" onClick={() => setIsCreateOpen(true)}>
            Создать пространство
          </button>
        </div>

        {workspaces.length === 0 ? (
          <section className="empty-state" aria-labelledby="empty-state-title">
            <h2 id="empty-state-title">Пока здесь пусто</h2>
            <p>Создайте рабочее пространство, чтобы собрать команду и начать работу над проектами.</p>
            <button className="action-button empty-action" type="button" onClick={() => setIsCreateOpen(true)}>
              Создать пространство
            </button>
          </section>
        ) : (
          <section className="workspace-list" aria-label="Список пространств">
            {workspaces.map((workspace) => (
              <article className="workspace-row" key={workspace.id}>
                <div className="workspace-row-copy">
                  <h2>{workspace.name}</h2>
                  <p>{workspace.description || 'Без описания'}</p>
                  <span>{workspace.members.length} участника · {workspace.tasks.length} задач</span>
                </div>
                <Link className="secondary-button workspace-open-button" to={`/workspaces/${workspace.id}`}>
                  Открыть
                </Link>
              </article>
            ))}
          </section>
        )}
      </main>

      {isCreateOpen && (
        <Modal title="Новое пространство" onClose={() => setIsCreateOpen(false)}>
          <form className="modal-form" onSubmit={handleCreateWorkspace}>
            <label className="form-field">
              <span>Название</span>
              <input value={name} onChange={(event) => setName(event.target.value)} autoFocus />
            </label>
            <label className="form-field">
              <span>Описание <span className="optional-label">Необязательно</span></span>
              <textarea value={description} onChange={(event) => setDescription(event.target.value)} rows={3} />
            </label>
            {error && <p className="form-error" role="alert">{error}</p>}
            <div className="modal-actions">
              <button className="secondary-button" type="button" onClick={() => setIsCreateOpen(false)}>Отмена</button>
              <button className="action-button" type="submit">Создать</button>
            </div>
          </form>
        </Modal>
      )}
    </div>
  )
}

function WorkspaceDetailPage() {
  const navigate = useNavigate()
  const { workspaceId } = useParams()
  const [workspace, setWorkspace] = useState(() => getWorkspaces().find((entry) => entry.id === workspaceId))
  const [activeTab, setActiveTab] = useState<WorkspaceTab>('tasks')
  const [isTaskOpen, setIsTaskOpen] = useState(false)
  const [isMemberOpen, setIsMemberOpen] = useState(false)
  const [taskTitle, setTaskTitle] = useState('')
  const [taskDescription, setTaskDescription] = useState('')
  const [taskAssignee, setTaskAssignee] = useState('')
  const [memberName, setMemberName] = useState('')
  const [memberEmail, setMemberEmail] = useState('')
  const [memberRole, setMemberRole] = useState<MemberRole>('member')
  const [error, setError] = useState('')

  const updateWorkspace = (update: (current: Workspace) => Workspace) => {
    if (!workspace) return
    const nextWorkspaces = getWorkspaces().map((entry) => (
      entry.id === workspace.id ? update(entry) : entry
    ))
    saveWorkspaces(nextWorkspaces)
    setWorkspace(nextWorkspaces.find((entry) => entry.id === workspace.id))
  }

  if (!workspace) {
    return <Navigate to="/workspaces" replace />
  }

  const handleLogout = () => {
    window.localStorage.removeItem(AUTH_KEY)
    window.sessionStorage.removeItem(AUTH_KEY)
    window.localStorage.removeItem(CURRENT_EMAIL_KEY)
    navigate('/login', { replace: true })
  }

  const handleCreateTask = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()

    if (!taskTitle.trim()) {
      setError('Введите название задачи.')
      return
    }

    updateWorkspace((current) => ({
      ...current,
      tasks: [...current.tasks, {
        id: crypto.randomUUID(),
        title: taskTitle.trim(),
        description: taskDescription.trim(),
        status: 'todo',
        assigneeEmail: taskAssignee,
      }],
    }))
    setTaskTitle('')
    setTaskDescription('')
    setTaskAssignee('')
    setError('')
    setIsTaskOpen(false)
  }

  const handleAddMember = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    const normalizedEmail = memberEmail.trim().toLowerCase()

    if (!memberName.trim() || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(normalizedEmail)) {
      setError('Введите имя и корректный email участника.')
      return
    }

    if (workspace.members.some((member) => member.email === normalizedEmail)) {
      setError('Этот участник уже добавлен.')
      return
    }

    updateWorkspace((current) => ({
      ...current,
      members: [...current.members, {
        id: crypto.randomUUID(),
        email: normalizedEmail,
        nickname: memberName.trim(),
        role: memberRole,
      }],
    }))
    setMemberName('')
    setMemberEmail('')
    setMemberRole('member')
    setError('')
    setIsMemberOpen(false)
  }

  const handleTaskStatusChange = (taskId: string, status: Task['status']) => {
    updateWorkspace((current) => ({
      ...current,
      tasks: current.tasks.map((task) => task.id === taskId ? { ...task, status } : task),
    }))
  }

  const handleMemberRoleChange = (memberId: string, role: MemberRole) => {
    updateWorkspace((current) => ({
      ...current,
      members: current.members.map((member) => member.id === memberId ? { ...member, role } : member),
    }))
  }

  const handleRemoveMember = (memberId: string) => {
    updateWorkspace((current) => ({
      ...current,
      members: current.members.filter((member) => member.id !== memberId),
    }))
  }

  const handleRemoveTask = (taskId: string) => {
    updateWorkspace((current) => ({
      ...current,
      tasks: current.tasks.filter((task) => task.id !== taskId),
    }))
  }

  return (
    <div className="workspace-shell">
      <header className="workspace-header">
        <Link className="product-name" to="/workspaces">Owlmighty</Link>
        <div className="workspace-header-actions">
          <button className="logout-button" type="button" onClick={handleLogout}>Выйти</button>
        </div>
      </header>

      <main className="workspace-main detail-main">
        <Link className="back-to-workspaces" to="/workspaces">← Все пространства</Link>
        <div className="detail-heading">
          <div>
            <p className="eyebrow">Рабочее пространство</p>
            <h1>{workspace.name}</h1>
            {workspace.description && <p>{workspace.description}</p>}
          </div>
          <div className="workspace-stats">
            <span>{workspace.tasks.length} задач</span>
            <span>{workspace.members.length} участников</span>
          </div>
        </div>

        <div className="workspace-toolbar">
          <div className="tab-list" role="tablist" aria-label="Разделы пространства">
            <button
              className={activeTab === 'tasks' ? 'tab-button is-active' : 'tab-button'}
              type="button"
              role="tab"
              aria-selected={activeTab === 'tasks'}
              onClick={() => setActiveTab('tasks')}
            >
              Задачи <span>{workspace.tasks.length}</span>
            </button>
            <button
              className={activeTab === 'members' ? 'tab-button is-active' : 'tab-button'}
              type="button"
              role="tab"
              aria-selected={activeTab === 'members'}
              onClick={() => setActiveTab('members')}
            >
              Участники <span>{workspace.members.length}</span>
            </button>
          </div>
          <button
            className="secondary-button"
            type="button"
            onClick={() => {
              setError('')
              activeTab === 'tasks' ? setIsTaskOpen(true) : setIsMemberOpen(true)
            }}
          >
            {activeTab === 'tasks' ? 'Добавить задачу' : 'Добавить участника'}
          </button>
        </div>

        {activeTab === 'tasks' && (
          <section className="data-section" aria-label="Задачи пространства">
            {workspace.tasks.length === 0 ? (
              <div className="section-empty">
                <h2>Задач пока нет</h2>
                <p>Добавьте первую задачу для команды.</p>
                <button className="text-action" type="button" onClick={() => setIsTaskOpen(true)}>
                  Добавить задачу
                </button>
              </div>
            ) : (
              <div className="task-list">
                {workspace.tasks.map((task) => (
                  <article className="task-row" key={task.id}>
                    <div className="task-copy">
                      <h2>{task.title}</h2>
                      {task.description && <p>{task.description}</p>}
                      <span>{task.assigneeEmail ? `Исполнитель: ${task.assigneeEmail}` : 'Без исполнителя'}</span>
                    </div>
                    <label className="compact-field">
                      <span className="sr-only">Статус задачи {task.title}</span>
                      <select value={task.status} onChange={(event) => handleTaskStatusChange(task.id, event.target.value as Task['status'])}>
                        <option value="todo">К выполнению</option>
                        <option value="in_progress">В работе</option>
                        <option value="done">Готово</option>
                      </select>
                    </label>
                    <button className="icon-text-button" type="button" onClick={() => handleRemoveTask(task.id)}>Удалить</button>
                  </article>
                ))}
              </div>
            )}
          </section>
        )}

        {activeTab === 'members' && (
          <section className="data-section" aria-label="Участники пространства">
            <div className="member-list">
              {workspace.members.map((member) => (
                <article className="member-row" key={member.id}>
                  <div className="member-avatar" aria-hidden="true">{member.nickname.slice(0, 1).toUpperCase()}</div>
                  <div className="member-copy">
                    <h2>{member.nickname}</h2>
                    <p>{member.email}</p>
                  </div>
                  <label className="compact-field">
                    <span className="sr-only">Роль участника {member.nickname}</span>
                    <select value={member.role} onChange={(event) => handleMemberRoleChange(member.id, event.target.value as MemberRole)}>
                      <option value="owner">Владелец</option>
                      <option value="admin">Администратор</option>
                      <option value="member">Участник</option>
                      <option value="viewer">Наблюдатель</option>
                    </select>
                  </label>
                  {member.role !== 'owner' && (
                    <button className="icon-text-button" type="button" onClick={() => handleRemoveMember(member.id)}>
                      Удалить
                    </button>
                  )}
                </article>
              ))}
            </div>
          </section>
        )}
      </main>

      {isTaskOpen && (
        <Modal title="Новая задача" onClose={() => setIsTaskOpen(false)}>
          <form className="modal-form" onSubmit={handleCreateTask}>
            <label className="form-field">
              <span>Название</span>
              <input value={taskTitle} onChange={(event) => setTaskTitle(event.target.value)} autoFocus />
            </label>
            <label className="form-field">
              <span>Описание <span className="optional-label">Необязательно</span></span>
              <textarea value={taskDescription} onChange={(event) => setTaskDescription(event.target.value)} rows={3} />
            </label>
            <label className="form-field">
              <span>Исполнитель</span>
              <select value={taskAssignee} onChange={(event) => setTaskAssignee(event.target.value)}>
                <option value="">Не назначен</option>
                {workspace.members.map((member) => (
                  <option value={member.email} key={member.id}>{member.nickname}</option>
                ))}
              </select>
            </label>
            {error && <p className="form-error" role="alert">{error}</p>}
            <div className="modal-actions">
              <button className="secondary-button" type="button" onClick={() => setIsTaskOpen(false)}>Отмена</button>
              <button className="action-button" type="submit">Добавить задачу</button>
            </div>
          </form>
        </Modal>
      )}

      {isMemberOpen && (
        <Modal title="Новый участник" onClose={() => setIsMemberOpen(false)}>
          <form className="modal-form" onSubmit={handleAddMember}>
            <label className="form-field">
              <span>Имя</span>
              <input value={memberName} onChange={(event) => setMemberName(event.target.value)} autoFocus />
            </label>
            <label className="form-field">
              <span>Email</span>
              <input type="email" value={memberEmail} onChange={(event) => setMemberEmail(event.target.value)} />
            </label>
            <label className="form-field">
              <span>Роль</span>
              <select value={memberRole} onChange={(event) => setMemberRole(event.target.value as MemberRole)}>
                <option value="admin">Администратор</option>
                <option value="member">Участник</option>
                <option value="viewer">Наблюдатель</option>
              </select>
            </label>
            {error && <p className="form-error" role="alert">{error}</p>}
            <div className="modal-actions">
              <button className="secondary-button" type="button" onClick={() => setIsMemberOpen(false)}>Отмена</button>
              <button className="action-button" type="submit">Добавить участника</button>
            </div>
          </form>
        </Modal>
      )}
    </div>
  )
}

type ModalProps = {
  title: string
  onClose: () => void
  children: React.ReactNode
}

function Modal({ title, onClose, children }: ModalProps) {
  return (
    <div className="modal-backdrop" onMouseDown={(event) => event.target === event.currentTarget && onClose()}>
      <section className="modal-panel" role="dialog" aria-modal="true" aria-labelledby="modal-title">
        <header className="modal-header">
          <h2 id="modal-title">{title}</h2>
          <button className="modal-close" type="button" aria-label="Закрыть" onClick={onClose}>×</button>
        </header>
        {children}
      </section>
    </div>
  )
}

function App() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route element={<ProtectedRoute />}>
        <Route path="/workspaces" element={<WorkspaceListPage />} />
        <Route path="/workspaces/:workspaceId" element={<WorkspaceDetailPage />} />
        <Route path="*" element={<Navigate to="/workspaces" replace />} />
      </Route>
      <Route path="*" element={<Navigate to="/workspaces" replace />} />
    </Routes>
  )
}

export default App
