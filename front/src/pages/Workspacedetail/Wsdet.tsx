import { FormEvent, useEffect, useState } from 'react'
import { Link, Navigate, useNavigate, useParams } from 'react-router-dom'
import { api, toTaskView, toWorkspaceView } from '../../api/api'
import { Modal } from '../../components/Modal'
import { AUTH_KEY } from '../../constans/auth_key'
import { CURRENT_EMAIL_KEY } from '../../constans/email_key'
import { MemberRole } from '../../types/member'
import { Task } from '../../types/task'
import { Workspace } from '../../types/workspace'
import { WorkspaceTab } from '../../types/workspacetab'

const statusToApi = {
  todo: 'Todo',
  in_progress: 'InProgress',
  done: 'Done',
} as const

const roleToApi = {
  owner: 'Owner',
  admin: 'Admin',
  member: 'Member',
  viewer: 'Viewer',
} as const

export function WorkspaceDetailPage() {
  const navigate = useNavigate()
  const { workspaceId } = useParams()
  const numericWorkspaceId = Number(workspaceId)
  const [workspace, setWorkspace] = useState<Workspace | null>(null)
  const [projectId, setProjectId] = useState<number | null>(null)
  const [isLoading, setIsLoading] = useState(true)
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
  const [transferRole, setTransferRole] = useState<MemberRole | null>(null)
  const [newOwnerId, setNewOwnerId] = useState('')
  const [transferError, setTransferError] = useState('')
  const [isTransferring, setIsTransferring] = useState(false)
  const token = localStorage.getItem(AUTH_KEY) || sessionStorage.getItem(AUTH_KEY)
  let currentUserId = 0
  try {
    currentUserId = Number(JSON.parse(atob((token || '').split('.')[1].replace(/-/g, '+').replace(/_/g, '/'))).sub)
  } catch {
    currentUserId = 0
  }
  const currentRole = workspace?.members.find((member) => member.userId === currentUserId)?.role
  const canManageMembers = currentRole === 'owner' || currentRole === 'admin'

  useEffect(() => {
    let active = true
    if (!Number.isInteger(numericWorkspaceId) || numericWorkspaceId <= 0) {
      setIsLoading(false)
      return
    }

    Promise.all([api.getWorkspace(numericWorkspaceId), api.getProjects(numericWorkspaceId)])
      .then(async ([apiWorkspace, projects]) => {
        const firstProject = projects[0]
        const tasks = firstProject ? await api.listTasks(firstProject.id) : []
        if (!active) return
        setProjectId(firstProject?.id ?? null)
        setWorkspace(toWorkspaceView(apiWorkspace, tasks))
      })
      .catch((requestError: Error) => {
        if (active) setError(requestError.message)
      })
      .finally(() => {
        if (active) setIsLoading(false)
      })

    return () => { active = false }
  }, [numericWorkspaceId])

  const handleLogout = () => {
    window.localStorage.removeItem(AUTH_KEY)
    window.sessionStorage.removeItem(AUTH_KEY)
    window.localStorage.removeItem(CURRENT_EMAIL_KEY)
    navigate('/login', { replace: true })
  }

  const handleCreateTask = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (!workspace || !taskTitle.trim()) {
      setError('Введите название задачи.')
      return
    }

    try {
      let currentProjectId = projectId
      if (!currentProjectId) {
        const project = await api.createProject(numericWorkspaceId, { name: 'Общие задачи' })
        currentProjectId = project.id
        setProjectId(currentProjectId)
      }

      const assigneeId = Number(taskAssignee)
      const created = await api.createTask({
        title: taskTitle.trim(),
        description: taskDescription.trim() || undefined,
        projectId: currentProjectId,
        ...(Number.isInteger(assigneeId) && assigneeId > 0 ? { assigneeId } : {}),
      })
      setWorkspace((current) => current ? { ...current, tasks: [...current.tasks, toTaskView(created)] } : current)
      setTaskTitle('')
      setTaskDescription('')
      setTaskAssignee('')
      setError('')
      setIsTaskOpen(false)
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : 'Не удалось создать задачу.')
    }
  }

  const handleAddMember = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    const userId = Number(memberEmail.trim())
    if (!memberName.trim() || !Number.isInteger(userId) || userId <= 0) {
      setError('Введите имя и положительный ID пользователя.')
      return
    }

    try {
      const created = await api.inviteMember(numericWorkspaceId, { userId, role: roleToApi[memberRole] as 'Admin' | 'Member' | 'Viewer' })
      setWorkspace((current) => current ? {
        ...current,
        members: [...current.members, {
          id: String(created.userId),
          userId: created.userId,
          email: `Пользователь #${created.userId}`,
          nickname: memberName.trim(),
          role: created.role.toLowerCase() as MemberRole,
        }],
      } : current)
      setMemberName('')
      setMemberEmail('')
      setMemberRole('member')
      setError('')
      setIsMemberOpen(false)
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : 'Не удалось добавить участника.')
    }
  }

  const handleTaskStatusChange = async (task: Task, status: Task['status']) => {
    try {
      const updated = await api.updateTask(task.apiId, { status: statusToApi[status] })
      setWorkspace((current) => current ? {
        ...current,
        tasks: current.tasks.map((item) => item.apiId === task.apiId ? toTaskView(updated) : item),
      } : current)
      setError('')
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : 'Не удалось изменить статус задачи.')
    }
  }

  const handleMemberRoleChange = async (userId: number, role: MemberRole) => {
    if (userId === currentUserId && currentRole === 'owner' && role !== 'owner') {
      setTransferRole(role)
      setNewOwnerId('')
      setTransferError('')
      return
    }
    try {
      const updated = await api.changeMemberRole(numericWorkspaceId, userId, roleToApi[role])
      setWorkspace((current) => current ? {
        ...current,
        members: current.members.map((member) => member.userId === userId
          ? { ...member, role: updated.role.toLowerCase() as MemberRole }
          : member),
      } : current)
      setError('')
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : 'Не удалось изменить роль.')
    }
  }

  const handleTransferOwnership = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    const userId = Number(newOwnerId)
    if (!transferRole || !workspace?.members.some((member) => member.userId === userId && userId !== currentUserId)) {
      setTransferError('Выберите нового владельца.')
      return
    }

    setIsTransferring(true)
    setTransferError('')
    try {
      await api.changeMemberRole(numericWorkspaceId, userId, 'Owner')
      setWorkspace((current) => current ? {
        ...current,
        members: current.members.map((member) => member.userId === userId ? { ...member, role: 'owner' } : member),
      } : current)
      const updated = await api.changeMemberRole(numericWorkspaceId, currentUserId, roleToApi[transferRole])
      setWorkspace((current) => current ? {
        ...current,
        members: current.members.map((member) => member.userId === currentUserId
          ? { ...member, role: updated.role.toLowerCase() as MemberRole }
          : member),
      } : current)
      setTransferRole(null)
      setError('')
    } catch {
      try {
        const updated = await api.getWorkspace(numericWorkspaceId)
        setWorkspace((current) => current ? { ...current, members: toWorkspaceView(updated).members } : current)
        const newOwner = updated.members.find((member) => member.userId === userId)
        const currentMember = updated.members.find((member) => member.userId === currentUserId)
        if (newOwner?.role === 'Owner' && currentMember?.role === roleToApi[transferRole]) {
          setTransferRole(null)
          setError('')
        } else if (newOwner?.role === 'Owner') {
          setTransferError('Новый владелец назначен, но изменить вашу роль не удалось. Повторите попытку.')
        } else {
          setTransferError('Не удалось передать владение. Проверьте соединение и повторите попытку.')
        }
      } catch {
        setTransferError('Не удалось проверить результат передачи. Обновите страницу перед повторной попыткой.')
      }
    } finally {
      setIsTransferring(false)
    }
  }

  const handleRemoveMember = async (userId: number) => {
    try {
      await api.removeMember(numericWorkspaceId, userId)
      setWorkspace((current) => current ? {
        ...current,
        members: current.members.filter((member) => member.userId !== userId),
      } : current)
      setError('')
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : 'Не удалось удалить участника.')
    }
  }

  const handleRemoveTask = async (taskId: number) => {
    try {
      await api.deleteTask(taskId)
      setWorkspace((current) => current ? {
        ...current,
        tasks: current.tasks.filter((task) => task.apiId !== taskId),
      } : current)
      setError('')
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : 'Не удалось удалить задачу.')
    }
  }

  if (isLoading) {
    return <main className="workspace-main"><p>Загрузка...</p></main>
  }

  if (!workspace) {
    return error
      ? <main className="workspace-main"><p className="form-error" role="alert">{error}</p></main>
      : <Navigate to="/workspaces" replace />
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
            <button className={activeTab === 'tasks' ? 'tab-button is-active' : 'tab-button'} type="button" role="tab" aria-selected={activeTab === 'tasks'} onClick={() => setActiveTab('tasks')}>
              Задачи <span>{workspace.tasks.length}</span>
            </button>
            <button className={activeTab === 'members' ? 'tab-button is-active' : 'tab-button'} type="button" role="tab" aria-selected={activeTab === 'members'} onClick={() => setActiveTab('members')}>
              Участники <span>{workspace.members.length}</span>
            </button>
          </div>
          {(activeTab === 'tasks' || canManageMembers) && <button className="secondary-button" type="button" onClick={() => { setError(''); activeTab === 'tasks' ? setIsTaskOpen(true) : setIsMemberOpen(true) }}>
            {activeTab === 'tasks' ? 'Добавить задачу' : 'Добавить участника'}
          </button>}
        </div>

        {error && <p className="form-error" role="alert">{error}</p>}

        {activeTab === 'tasks' && (
          <section className="data-section" aria-label="Задачи пространства">
            {workspace.tasks.length === 0 ? (
              <div className="section-empty">
                <h2>Задач пока нет</h2>
                <p>Добавьте первую задачу для команды.</p>
                <button className="text-action" type="button" onClick={() => setIsTaskOpen(true)}>Добавить задачу</button>
              </div>
            ) : (
              <div className="task-list">
                {workspace.tasks.map((task) => (
                  <article className="task-row" key={task.apiId}>
                    <div className="task-copy">
                      <h2>{task.title}</h2>
                      {task.description && <p>{task.description}</p>}
                      <span>{task.assigneeEmail ? `Исполнитель: ${task.assigneeEmail}` : 'Без исполнителя'}</span>
                    </div>
                    <label className="compact-field">
                      <span className="sr-only">Статус задачи {task.title}</span>
                      <select value={task.status} onChange={(event) => void handleTaskStatusChange(task, event.target.value as Task['status'])}>
                        <option value="todo">К выполнению</option>
                        <option value="in_progress">В работе</option>
                        <option value="done">Готово</option>
                      </select>
                    </label>
                    <button className="icon-text-button" type="button" onClick={() => void handleRemoveTask(task.apiId)}>Удалить</button>
                  </article>
                ))}
              </div>
            )}
          </section>
        )}

        {activeTab === 'members' && (
          <section className="data-section" aria-label="Участники пространства">
            {!canManageMembers && <p>Добавлять участников и изменять роли могут владелец и администратор пространства.</p>}
            <div className="member-list">
              {workspace.members.map((member) => (
                <article className="member-row" key={member.userId}>
                  <div className="member-avatar" aria-hidden="true">{member.nickname.slice(0, 1).toUpperCase()}</div>
                  <div className="member-copy">
                    <h2>{member.nickname}</h2>
                    <p>{member.email}</p>
                  </div>
                  <label className="compact-field">
                    <span className="sr-only">Роль участника {member.nickname}</span>
                    <select value={member.role} disabled={!canManageMembers || (currentRole === 'admin' && member.role === 'owner')} onChange={(event) => void handleMemberRoleChange(member.userId, event.target.value as MemberRole)}>
                      <option value="owner" disabled={currentRole !== 'owner'}>Владелец</option>
                      <option value="admin">Администратор</option>
                      <option value="member">Участник</option>
                      <option value="viewer">Наблюдатель</option>
                    </select>
                  </label>
                  {canManageMembers && member.role !== 'owner' && <button className="icon-text-button" type="button" onClick={() => void handleRemoveMember(member.userId)}>Удалить</button>}
                </article>
              ))}
            </div>
          </section>
        )}
      </main>

      {transferRole && (
        <Modal title="Передача владения" onClose={() => { if (!isTransferring) setTransferRole(null) }}>
          <form className="modal-form" onSubmit={handleTransferOwnership}>
            {workspace.members.some((member) => member.userId !== currentUserId) ? (
              <>
                <p>Чтобы изменить свою роль, передайте владение другому участнику. Выберите нового владельца.</p>
                <label className="form-field"><span>Новый владелец</span><select value={newOwnerId} onChange={(event) => setNewOwnerId(event.target.value)} disabled={isTransferring}><option value="">Выберите участника</option>{workspace.members.filter((member) => member.userId !== currentUserId).map((member) => <option value={member.userId} key={member.userId}>{member.nickname}</option>)}</select></label>
              </>
            ) : <p>В пространстве нет других участников. Сначала добавьте участника, которому сможете передать владение.</p>}
            {transferError && <p className="form-error" role="alert">{transferError}</p>}
            <div className="modal-actions"><button className="secondary-button" type="button" disabled={isTransferring} onClick={() => setTransferRole(null)}>Отмена</button>{workspace.members.some((member) => member.userId !== currentUserId) && <button className="action-button" type="submit" disabled={isTransferring || !newOwnerId}>{isTransferring ? 'Передача...' : 'Передать владение'}</button>}</div>
          </form>
        </Modal>
      )}

      {isTaskOpen && (
        <Modal title="Новая задача" onClose={() => setIsTaskOpen(false)}>
          <form className="modal-form" onSubmit={handleCreateTask}>
            <label className="form-field"><span>Название</span><input value={taskTitle} onChange={(event) => setTaskTitle(event.target.value)} autoFocus /></label>
            <label className="form-field"><span>Описание <span className="optional-label">необязательно</span></span><textarea value={taskDescription} onChange={(event) => setTaskDescription(event.target.value)} rows={3} /></label>
            <label className="form-field"><span>Исполнитель</span><select value={taskAssignee} onChange={(event) => setTaskAssignee(event.target.value)}><option value="">Не назначен</option>{workspace.members.map((member) => <option value={member.userId} key={member.userId}>{member.nickname}</option>)}</select></label>
            <div className="modal-actions"><button className="secondary-button" type="button" onClick={() => setIsTaskOpen(false)}>Отмена</button><button className="action-button" type="submit">Добавить задачу</button></div>
          </form>
        </Modal>
      )}

      {isMemberOpen && (
        <Modal title="Новый участник" onClose={() => setIsMemberOpen(false)}>
          <form className="modal-form" onSubmit={handleAddMember}>
            <label className="form-field"><span>Имя</span><input value={memberName} onChange={(event) => setMemberName(event.target.value)} autoFocus /></label>
            <label className="form-field"><span>ID пользователя</span><input inputMode="numeric" value={memberEmail} onChange={(event) => setMemberEmail(event.target.value)} /></label>
            <label className="form-field"><span>Роль</span><select value={memberRole} onChange={(event) => setMemberRole(event.target.value as MemberRole)}><option value="admin">Администратор</option><option value="member">Участник</option><option value="viewer">Наблюдатель</option></select></label>
            <div className="modal-actions"><button className="secondary-button" type="button" onClick={() => setIsMemberOpen(false)}>Отмена</button><button className="action-button" type="submit">Добавить участника</button></div>
          </form>
        </Modal>
      )}
    </div>
  )
}
