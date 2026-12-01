import { useCallback, useEffect, useMemo, useState, type FormEvent, type ReactNode } from 'react'
import {
  ArrowDownUp,
  ArrowRight,
  CalendarDays,
  Check,
  CheckCheck,
  ChevronDown,
  ClipboardList,
  Clock3,
  Command,
  LayoutDashboard,
  LoaderCircle,
  LogOut,
  MoreHorizontal,
  Plus,
  Search,
  Sparkles,
  SquareCheckBig,
  Trash2,
  X,
} from 'lucide-react'
import {
  api,
  ApiError,
  getToken,
  storeToken,
  type TaskItem,
  type TaskState,
  type User,
} from './api'

type Filter = 'All tasks' | 'To do' | 'In progress' | 'Completed'
type Draft = { title: string; description: string; status: TaskState; dueDate: string }
const emptyDraft: Draft = { title: '', description: '', status: 'Todo', dueDate: '' }
const statusLabel: Record<TaskState, string> = {
  Todo: 'To do',
  InProgress: 'In progress',
  Done: 'Completed',
}
const filterStatus: Partial<Record<Filter, TaskState>> = {
  'To do': 'Todo',
  'In progress': 'InProgress',
  Completed: 'Done',
}

function App() {
  const [user, setUser] = useState<User | null>(null)
  const [booting, setBooting] = useState(Boolean(getToken()))
  const [tasks, setTasks] = useState<TaskItem[]>([])
  const [filter, setFilter] = useState<Filter>('All tasks')
  const [query, setQuery] = useState('')
  const [modal, setModal] = useState<'create' | 'edit' | null>(null)
  const [selected, setSelected] = useState<TaskItem | null>(null)
  const [toast, setToast] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')

  const refresh = useCallback(async () => {
    try {
      setTasks(await api.listTasks(query))
      setError('')
    } catch (reason) {
      if (reason instanceof ApiError && reason.status === 401) {
        setTasks([])
        setUser(null)
        setError('Your session expired. Please sign in again.')
      } else setError(reason instanceof Error ? reason.message : 'Unable to load your tasks.')
    }
  }, [query])

  useEffect(() => {
    if (!getToken()) return
    api
      .me()
      .then(setUser)
      .catch(() => {
        storeToken(null)
        setUser(null)
      })
      .finally(() => setBooting(false))
  }, [])
  useEffect(() => {
    if (!user) return
    let current = true
    async function loadTasks() {
      try {
        const result = await api.listTasks(query)
        if (current) {
          setTasks(result)
          setError('')
        }
      } catch (reason) {
        if (current && reason instanceof ApiError && reason.status === 401) {
          setTasks([])
          setUser(null)
          setError('Your session expired. Please sign in again.')
        } else if (current)
          setError(reason instanceof Error ? reason.message : 'Unable to load your tasks.')
      }
    }
    void loadTasks()
    return () => {
      current = false
    }
  }, [user, query])
  useEffect(() => {
    if (!toast) return
    const timer = window.setTimeout(() => setToast(''), 3200)
    return () => window.clearTimeout(timer)
  }, [toast])

  const counts = useMemo(
    () => ({
      all: tasks.length,
      todo: tasks.filter((task) => task.status === 'Todo').length,
      inProgress: tasks.filter((task) => task.status === 'InProgress').length,
      done: tasks.filter((task) => task.status === 'Done').length,
    }),
    [tasks],
  )
  const visibleTasks = tasks.filter(
    (task) => !filterStatus[filter] || task.status === filterStatus[filter],
  )

  async function signIn(email: string, password: string) {
    setBusy(true)
    setError('')
    try {
      const result = await api.login(email, password)
      storeToken(result.accessToken)
      setUser(result.user)
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Unable to sign in.')
    } finally {
      setBusy(false)
    }
  }
  function signOut() {
    storeToken(null)
    setUser(null)
    setTasks([])
  }

  async function saveTask(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setBusy(true)
    setError('')
    const form = new FormData(event.currentTarget)
    const draft: Draft = {
      title: String(form.get('title') ?? '').trim(),
      description: String(form.get('description') ?? '').trim(),
      status: String(form.get('status') ?? 'Todo') as TaskState,
      dueDate: String(form.get('dueDate') ?? ''),
    }
    const payload = {
      ...draft,
      description: draft.description || null,
      dueDate: draft.dueDate || null,
    }
    try {
      if (modal === 'edit' && selected) {
        await api.updateTask(selected.id, payload)
        setToast('Task updated')
      } else {
        await api.createTask(payload)
        setToast('Task created')
      }
      setModal(null)
      setSelected(null)
      await refresh()
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Unable to save task.')
    } finally {
      setBusy(false)
    }
  }
  async function toggleTask(task: TaskItem) {
    const status: TaskState = task.status === 'Done' ? 'Todo' : 'Done'
    try {
      await api.updateTask(task.id, {
        title: task.title,
        description: task.description,
        status,
        dueDate: task.dueDate,
      })
      await refresh()
      setToast(status === 'Done' ? 'Nice work. Task completed!' : 'Task moved back to to do')
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Unable to update task.')
    }
  }
  async function removeTask(task: TaskItem) {
    if (!window.confirm(`Delete “${task.title}”? This cannot be undone.`)) return
    try {
      await api.deleteTask(task.id)
      await refresh()
      setToast('Task deleted')
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Unable to delete task.')
    }
  }

  if (booting)
    return (
      <div className="loading-screen">
        <LoaderCircle className="spin" size={28} />
        <span>Opening your workspace…</span>
      </div>
    )
  if (!user) return <Login onLogin={signIn} busy={busy} error={error} />

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <a className="brand" href="#home" aria-label="Taskflow home">
          <span className="brand-mark">
            <Command size={20} strokeWidth={2.4} />
          </span>
          <span>
            taskflow<span className="brand-dot">.</span>
          </span>
        </a>
        <div className="workspace-switch">
          <span className="workspace-icon">{user.displayName.slice(0, 1).toUpperCase()}</span>
          <span className="workspace-copy">
            <strong>Personal space</strong>
            <small>Free workspace</small>
          </span>
          <ChevronDown size={15} />
        </div>
        <p className="nav-label">WORKSPACE</p>
        <nav className="main-nav" aria-label="Main navigation">
          <a className="nav-item active" href="#overview">
            <LayoutDashboard size={17} />
            <span>Overview</span>
          </a>
          <a className="nav-item" href="#task-list" onClick={() => setFilter('All tasks')}>
            <ClipboardList size={17} />
            <span>My tasks</span>
            <span className="nav-count">{counts.all}</span>
          </a>
          <a className="nav-item" href="#task-list" onClick={() => setFilter('Completed')}>
            <CalendarDays size={17} />
            <span>Completed</span>
          </a>
        </nav>
        <div className="sidebar-bottom">
          <div className="upgrade-card">
            <div className="upgrade-icon">
              <Sparkles size={16} />
            </div>
            <strong>Need a next step?</strong>
            <p>Keep your week moving, one task at a time.</p>
            <button
              type="button"
              onClick={() => {
                setModal('create')
                setSelected(null)
              }}
            >
              Create a task <ArrowRight size={14} />
            </button>
          </div>
          <div className="profile">
            <span className="avatar">{user.displayName.slice(0, 1).toUpperCase()}</span>
            <span className="profile-copy">
              <strong>{user.displayName}</strong>
              <small>{user.email}</small>
            </span>
            <button
              className="icon-button logout"
              aria-label="Sign out"
              title="Sign out"
              onClick={signOut}
            >
              <LogOut size={16} />
            </button>
          </div>
        </div>
      </aside>

      <main className="main-content" id="overview">
        <header className="topbar">
          <div className="breadcrumbs">
            <span>Workspace</span>
            <span className="crumb-separator">/</span>
            <strong>Overview</strong>
          </div>
          <div className="topbar-actions">
            <div className="top-search">
              <Search size={15} />
              <input
                aria-label="Search tasks"
                placeholder="Search tasks…"
                value={query}
                onChange={(event) => setQuery(event.target.value)}
              />
              <kbd>⌘ K</kbd>
            </div>
            <span className="top-avatar" aria-hidden="true">
              {user.displayName.slice(0, 1).toUpperCase()}
            </span>
          </div>
        </header>
        <div className="page-wrap">
          <section className="welcome-row">
            <div>
              <div className="eyebrow">
                <span className="eyebrow-line" /> YOUR PERSONAL WORKSPACE
              </div>
              <h1>
                Good morning, {user.displayName.split(' ')[0]} <span className="wave">✳</span>
              </h1>
              <p className="subtitle">A clear mind starts with a clear plan. Here’s yours.</p>
            </div>
            <button
              className="primary-button"
              onClick={() => {
                setModal('create')
                setSelected(null)
                setError('')
              }}
            >
              <Plus size={17} /> New task
            </button>
          </section>
          {error && !modal && (
            <div className="inline-error" role="alert">
              <span>{error}</span>
              <button aria-label="Dismiss error" onClick={() => setError('')}>
                <X size={16} />
              </button>
            </div>
          )}
          <section className="stats-grid" aria-label="Task summary">
            <StatCard
              label="Total tasks"
              value={counts.all}
              detail="in your workspace"
              icon={<ClipboardList size={17} />}
              color="blue"
            />
            <StatCard
              label="To do"
              value={counts.todo}
              detail="ready when you are"
              icon={<Clock3 size={17} />}
              color="amber"
            />
            <StatCard
              label="In progress"
              value={counts.inProgress}
              detail="currently underway"
              icon={<ArrowDownUp size={17} />}
              color="violet"
            />
            <StatCard
              label="Completed"
              value={counts.done}
              detail="look at you go"
              icon={<CheckCheck size={17} />}
              color="green"
            />
          </section>
          <section className="focus-banner">
            <div className="focus-orb">
              <Sparkles size={20} />
            </div>
            <div className="focus-copy">
              <strong>
                {counts.todo > 0
                  ? `${counts.todo} ${counts.todo === 1 ? 'task' : 'tasks'} waiting for you`
                  : 'You’re all caught up'}
              </strong>
              <span>
                {counts.todo > 0
                  ? 'Small steps add up. Pick one thing and get started.'
                  : 'Enjoy the breathing room, or plan what’s next.'}
              </span>
            </div>
            <div className="focus-progress">
              <span>{counts.all ? Math.round((counts.done / counts.all) * 100) : 0}%</span>
              <small>COMPLETE</small>
              <div className="progress-track">
                <i style={{ width: `${counts.all ? (counts.done / counts.all) * 100 : 0}%` }} />
              </div>
            </div>
          </section>
          <section className="tasks-panel" id="task-list">
            <div className="panel-heading">
              <div>
                <div className="section-kicker">YOUR WORK</div>
                <h2>
                  Tasks <span className="task-total">{counts.all}</span>
                </h2>
              </div>
            </div>
            <div className="task-tabs" role="tablist" aria-label="Filter tasks">
              {(['All tasks', 'To do', 'In progress', 'Completed'] as Filter[]).map(
                (item, index) => (
                  <button
                    key={item}
                    role="tab"
                    aria-selected={filter === item}
                    className={filter === item ? 'tab active' : 'tab'}
                    onClick={() => setFilter(item)}
                  >
                    {item}
                    <span>{[counts.all, counts.todo, counts.inProgress, counts.done][index]}</span>
                  </button>
                ),
              )}
            </div>
            {visibleTasks.length ? (
              <div className="task-list">
                {visibleTasks.map((task) => (
                  <TaskRow
                    key={task.id}
                    task={task}
                    onToggle={toggleTask}
                    onEdit={() => {
                      setSelected(task)
                      setModal('edit')
                      setError('')
                    }}
                    onDelete={removeTask}
                  />
                ))}
              </div>
            ) : (
              <div className="empty-state">
                <div className="empty-icon">
                  <SquareCheckBig size={23} />
                </div>
                <strong>
                  {query
                    ? 'No tasks match that search'
                    : filter === 'All tasks'
                      ? 'Nothing on your list yet'
                      : 'Nothing here for now'}
                </strong>
                <p>
                  {query
                    ? 'Try another search term.'
                    : 'Add a task and make a little progress today.'}
                </p>
                {!query && filter === 'All tasks' && (
                  <button
                    className="secondary-button"
                    onClick={() => {
                      setModal('create')
                      setSelected(null)
                    }}
                  >
                    <Plus size={15} /> Add your first task
                  </button>
                )}
              </div>
            )}
            <footer className="list-footer">
              <span>
                Showing <b>{visibleTasks.length}</b> of <b>{counts.all}</b> tasks
              </span>
              <span className="privacy-note">
                <span /> Your tasks are private
              </span>
            </footer>
          </section>
          <footer className="page-footer">
            <span>Made for calmer workdays.</span>
            <span>Taskflow © 2026</span>
          </footer>
        </div>
      </main>
      {modal && (
        <TaskModal
          mode={modal}
          task={selected}
          busy={busy}
          error={error}
          onClose={() => {
            setModal(null)
            setSelected(null)
            setError('')
          }}
          onSave={saveTask}
        />
      )}
      {toast && (
        <div className="toast" role="status">
          <span className="toast-check">
            <Check size={14} />
          </span>
          {toast}
        </div>
      )}
    </div>
  )
}

function StatCard({
  label,
  value,
  detail,
  icon,
  color,
}: {
  label: string
  value: number
  detail: string
  icon: ReactNode
  color: string
}) {
  return (
    <article className="stat-card">
      <div className={`stat-icon ${color}`}>{icon}</div>
      <div className="stat-copy">
        <span>{label}</span>
        <strong>{value.toString().padStart(2, '0')}</strong>
        <small>{detail}</small>
      </div>
      <div className={`stat-spark ${color}`}>
        <i />
        <i />
        <i />
        <i />
        <i />
        <i />
        <i />
      </div>
    </article>
  )
}

function TaskRow({
  task,
  onToggle,
  onEdit,
  onDelete,
}: {
  task: TaskItem
  onToggle: (task: TaskItem) => void
  onEdit: () => void
  onDelete: (task: TaskItem) => void
}) {
  const [today] = useState(() => {
    const now = new Date()
    return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}-${String(now.getDate()).padStart(2, '0')}`
  })
  const isOverdue = task.dueDate && task.status !== 'Done' && task.dueDate < today
  const due = task.dueDate
    ? new Date(`${task.dueDate}T00:00:00`).toLocaleDateString('en-US', {
        month: 'short',
        day: 'numeric',
      })
    : 'No due date'
  return (
    <article className={`task-row ${task.status === 'Done' ? 'is-done' : ''}`}>
      <button
        className={`task-checkbox ${task.status === 'Done' ? 'checked' : ''}`}
        aria-label={task.status === 'Done' ? `Reopen ${task.title}` : `Complete ${task.title}`}
        onClick={() => onToggle(task)}
      >
        {task.status === 'Done' && <Check size={13} strokeWidth={3} />}
      </button>
      <div className="task-detail">
        <strong>{task.title}</strong>
        <span>{task.description || 'No description added'}</span>
      </div>
      <span className={`status-badge ${task.status.toLowerCase()}`}>
        <i />
        {statusLabel[task.status]}
      </span>
      <span className={`due-date ${isOverdue ? 'overdue' : ''}`}>
        <CalendarDays size={14} />
        {due}
        {isOverdue && <em>Overdue</em>}
      </span>
      <div className="task-actions">
        <button
          className="icon-button"
          title="Edit task"
          aria-label={`Edit ${task.title}`}
          onClick={onEdit}
        >
          <MoreHorizontal size={18} />
        </button>
        <button
          className="icon-button delete-action"
          title="Delete task"
          aria-label={`Delete ${task.title}`}
          onClick={() => onDelete(task)}
        >
          <Trash2 size={15} />
        </button>
      </div>
    </article>
  )
}

function TaskModal({
  mode,
  task,
  busy,
  error,
  onClose,
  onSave,
}: {
  mode: 'create' | 'edit'
  task: TaskItem | null
  busy: boolean
  error: string
  onClose: () => void
  onSave: (event: FormEvent<HTMLFormElement>) => void
}) {
  const draft = task ?? emptyDraft
  return (
    <div
      className="modal-backdrop"
      onMouseDown={(event) => {
        if (event.target === event.currentTarget) onClose()
      }}
    >
      <section className="task-modal" role="dialog" aria-modal="true" aria-labelledby="modal-title">
        <header className="modal-header">
          <div>
            <div className="section-kicker">
              {mode === 'create' ? 'MAKE IT HAPPEN' : 'KEEP IT MOVING'}
            </div>
            <h2 id="modal-title">{mode === 'create' ? 'Create a task' : 'Edit task'}</h2>
          </div>
          <button className="icon-button" aria-label="Close dialog" onClick={onClose}>
            <X size={19} />
          </button>
        </header>
        <form onSubmit={onSave}>
          <label className="field-label" htmlFor="title">
            Task name <span>Required</span>
          </label>
          <input
            id="title"
            name="title"
            className="form-input"
            placeholder="e.g. Plan the product launch"
            defaultValue={draft.title}
            required
            minLength={3}
            maxLength={120}
            autoFocus
          />
          <label className="field-label" htmlFor="description">
            Description <span>Optional</span>
          </label>
          <textarea
            id="description"
            name="description"
            className="form-input textarea"
            placeholder="Add a few details to make the next step clear…"
            defaultValue={draft.description ?? ''}
            maxLength={1000}
            rows={3}
          />
          <div className="form-row">
            <div>
              <label className="field-label" htmlFor="status">
                Status
              </label>
              <select id="status" name="status" className="form-input" defaultValue={draft.status}>
                <option value="Todo">To do</option>
                <option value="InProgress">In progress</option>
                <option value="Done">Completed</option>
              </select>
            </div>
            <div>
              <label className="field-label" htmlFor="dueDate">
                Due date <span>Optional</span>
              </label>
              <input
                id="dueDate"
                name="dueDate"
                type="date"
                className="form-input"
                defaultValue={draft.dueDate ?? ''}
              />
            </div>
          </div>
          {error && (
            <div className="form-error" role="alert">
              {error}
            </div>
          )}
          <footer className="modal-footer">
            <button type="button" className="secondary-button" onClick={onClose}>
              Cancel
            </button>
            <button type="submit" className="primary-button" disabled={busy}>
              {busy ? (
                <LoaderCircle className="spin" size={16} />
              ) : mode === 'create' ? (
                <Plus size={16} />
              ) : (
                <Check size={16} />
              )}
              {mode === 'create' ? 'Create task' : 'Save changes'}
            </button>
          </footer>
        </form>
      </section>
    </div>
  )
}

function Login({
  onLogin,
  busy,
  error,
}: {
  onLogin: (email: string, password: string) => void
  busy: boolean
  error: string
}) {
  const [email, setEmail] = useState('demo@taskflow.app')
  const [password, setPassword] = useState('TaskFlow123!')
  function submit(event: FormEvent) {
    event.preventDefault()
    onLogin(email, password)
  }
  return (
    <main className="login-page">
      <div className="login-glow glow-one" />
      <div className="login-glow glow-two" />
      <section className="login-card">
        <a className="brand login-brand" href="#home">
          <span className="brand-mark">
            <Command size={20} strokeWidth={2.4} />
          </span>
          <span>
            taskflow<span className="brand-dot">.</span>
          </span>
        </a>
        <div className="login-art">
          <div className="art-orbit orbit-one" />
          <div className="art-orbit orbit-two" />
          <div className="art-check">
            <CheckCheck size={35} />
          </div>
          <span className="art-star star-one">✦</span>
          <span className="art-star star-two">✧</span>
        </div>
        <p className="section-kicker">A CLEARER WAY TO WORK</p>
        <h1>
          Make room for
          <br />
          what matters.
        </h1>
        <p className="login-subtitle">Your day, with a little more intention.</p>
        <form onSubmit={submit}>
          <label className="field-label" htmlFor="email">
            Email address
          </label>
          <input
            id="email"
            className="form-input"
            type="email"
            autoComplete="username"
            value={email}
            onChange={(event) => setEmail(event.target.value)}
            required
          />
          <label className="field-label" htmlFor="password">
            Password
          </label>
          <input
            id="password"
            className="form-input"
            type="password"
            autoComplete="current-password"
            value={password}
            onChange={(event) => setPassword(event.target.value)}
            required
          />
          {error && (
            <div className="form-error" role="alert">
              {error}
            </div>
          )}
          <button className="primary-button sign-in-button" disabled={busy}>
            {busy ? <LoaderCircle size={17} className="spin" /> : null}Sign in to your workspace{' '}
            <ArrowRight size={16} />
          </button>
        </form>
        <div className="demo-note">
          <span className="demo-dot" />
          <div>
            <strong>Demo account</strong>
            <small>Credentials are pre-filled so you can explore.</small>
          </div>
        </div>
        <p className="login-foot">
          Private by design <span>·</span> Made for calmer workdays
        </p>
      </section>
      <div className="login-side-note">
        <span className="side-note-star">✳</span>
        <p>
          Good work happens
          <br />
          one thing at a time.
        </p>
        <small>YOUR SPACE. YOUR PACE.</small>
      </div>
    </main>
  )
}

export default App
