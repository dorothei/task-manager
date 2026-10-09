import { useState, FormEvent } from "react"
import { useNavigate, useParams, Navigate, Link } from "react-router-dom"
import { Modal } from "../../components/Modal"
import { AUTH_KEY } from "../../constans/auth_key"
import { CURRENT_EMAIL_KEY } from "../../constans/email_key"
import { getWorkspaces } from "../../helpers/getworkpaces"
import { saveWorkspaces } from "../../helpers/saveworkspaces"
import { MemberRole } from "../../types/member"
import { Task } from "../../types/task"
import { Workspace } from "../../types/workspace"
import { WorkspaceTab } from "../../types/workspacetab"

export function WorkspaceDetailPage() {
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
