export type TaskState = 'Todo' | 'InProgress' | 'Done'

export interface TaskItem {
  id: string
  title: string
  description: string | null
  status: TaskState
  dueDate: string | null
  userId: string
  createdAt: string
  updatedAt: string
}

export interface User {
  id: string
  email: string
  displayName: string
}
export interface AuthResponse {
  accessToken: string
  tokenType: string
  expiresAt: string
  user: User
}

const baseUrl = (import.meta.env.VITE_API_URL ?? 'http://localhost:5229').replace(/\/$/, '')
const tokenKey = 'taskflow.accessToken'
export class ApiError extends Error {
  readonly status: number
  constructor(message: string, status: number) {
    super(message)
    this.status = status
    this.name = 'ApiError'
  }
}

export function getToken() {
  return localStorage.getItem(tokenKey)
}
export function storeToken(token: string | null) {
  if (token) localStorage.setItem(tokenKey, token)
  else localStorage.removeItem(tokenKey)
}

async function request<T>(path: string, init: RequestInit = {}): Promise<T> {
  const headers = new Headers(init.headers)
  if (init.body) headers.set('Content-Type', 'application/json')
  const token = getToken()
  if (token) headers.set('Authorization', `Bearer ${token}`)
  const response = await fetch(`${baseUrl}${path}`, { ...init, headers })
  if (response.status === 204) return undefined as T
  const body = await response.json().catch(() => null)
  if (!response.ok) {
    if (response.status === 401) storeToken(null)
    throw new ApiError(
      body?.detail ?? body?.title ?? 'Something went wrong. Please try again.',
      response.status,
    )
  }
  return body as T
}

export const api = {
  login: (email: string, password: string) =>
    request<AuthResponse>('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify({ email, password }),
    }),
  me: () => request<User>('/api/auth/me'),
  listTasks: (search = '') =>
    request<TaskItem[]>(`/api/tasks${search ? `?search=${encodeURIComponent(search)}` : ''}`),
  createTask: (task: Pick<TaskItem, 'title' | 'description' | 'status' | 'dueDate'>) =>
    request<TaskItem>('/api/tasks', { method: 'POST', body: JSON.stringify(task) }),
  updateTask: (id: string, task: Pick<TaskItem, 'title' | 'description' | 'status' | 'dueDate'>) =>
    request<TaskItem>(`/api/tasks/${id}`, { method: 'PUT', body: JSON.stringify(task) }),
  deleteTask: (id: string) => request<void>(`/api/tasks/${id}`, { method: 'DELETE' }),
}
