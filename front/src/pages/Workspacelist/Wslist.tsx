import { FormEvent, useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { api, toWorkspaceView } from '../../api/api'
import { Modal } from '../../components/Modal'
import { AUTH_KEY } from '../../constans/auth_key'
import { CURRENT_EMAIL_KEY } from '../../constans/email_key'
import { Workspace } from '../../types/workspace'

export function WorkspaceListPage() {
  const navigate = useNavigate()
  const [workspaces, setWorkspaces] = useState<Workspace[]>([])
  const [isLoading, setIsLoading] = useState(true)
  const [isCreateOpen, setIsCreateOpen] = useState(false)
  const [name, setName] = useState('')
  const [description, setDescription] = useState('')
  const [error, setError] = useState('')

  useEffect(() => {
    let active = true
    api.listWorkspaces()
      .then((items) => {
        if (active) setWorkspaces(items.map((item) => toWorkspaceView(item)))
      })
      .catch((requestError: Error) => {
        if (active) setError(requestError.message)
      })
      .finally(() => {
        if (active) setIsLoading(false)
      })
    return () => { active = false }
  }, [])

  const handleLogout = () => {
    window.localStorage.removeItem(AUTH_KEY)
    window.sessionStorage.removeItem(AUTH_KEY)
    window.localStorage.removeItem(CURRENT_EMAIL_KEY)
    navigate('/login', { replace: true })
  }

  const handleCreateWorkspace = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (!name.trim()) {
      setError('Введите название рабочего пространства.')
      return
    }

    try {
      const created = await api.createWorkspace({
        name: name.trim(),
        description: description.trim() || undefined,
      })
      const workspace = toWorkspaceView(created)
      setWorkspaces((current) => [...current, workspace])
      setIsCreateOpen(false)
      setName('')
      setDescription('')
      setError('')
      navigate(`/workspaces/${workspace.id}`)
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : 'Не удалось создать пространство.')
    }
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

        {isLoading ? (
          <section className="empty-state"><p>Загрузка рабочих пространств...</p></section>
        ) : error && workspaces.length === 0 ? (
          <section className="empty-state"><p className="form-error" role="alert">{error}</p></section>
        ) : workspaces.length === 0 ? (
          <section className="empty-state" aria-labelledby="empty-state-title">
            <h2 id="empty-state-title">Пока здесь пусто</h2>
            <p>Создайте рабочее пространство, чтобы начать работу.</p>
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
                  <span>{workspace.members.length} участников · {workspace.tasks.length} задач</span>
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
              <span>Описание <span className="optional-label">необязательно</span></span>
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
