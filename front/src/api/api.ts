import { z } from 'zod'
import { AUTH_KEY } from '../constans/auth_key'

const API_BASE_URL = (import.meta.env.VITE_API_URL ?? '').replace(/\/$/, '')

export class ApiError extends Error {
  constructor(public readonly status: number, message: string) {
    super(message)
    this.name = 'ApiError'
  }
}

const roleSchema = z.enum(['Owner', 'Admin', 'Member', 'Viewer'])
const workspaceMemberSchema = z.object({
  userId: z.number().int().positive(),
  role: roleSchema,
  joinedAt: z.string(),
})

const workspaceSchema = z.object({
  id: z.number().int().positive(),
  name: z.string(),
  description: z.string().nullable(),
  avatar: z.string().nullable(),
  createdAt: z.string(),
  updatedAt: z.string(),
  members: z.array(workspaceMemberSchema),
})

const projectSchema = z.object({
  id: z.number().int().positive(),
  workspaceId: z.number().int().positive(),
  name: z.string(),
  description: z.string().nullable(),
  color: z.string().nullable(),
  startDate: z.string().nullable(),
  deadline: z.string().nullable(),
  status: z.enum(['Active', 'Archived']),
  createdAt: z.string(),
  updatedAt: z.string(),
})

const taskSchema = z.object({
  id: z.number().int().positive(),
  projectId: z.number().int().positive(),
  title: z.string(),
  description: z.string().nullable(),
  status: z.enum(['Backlog', 'Todo', 'InProgress', 'Review', 'Done']),
  priority: z.enum(['Low', 'Medium', 'High', 'Critical']),
  assigneeId: z.number().int().positive().nullable(),
  deadline: z.string().nullable(),
  progress: z.number(),
  tags: z.array(z.string()),
  createdById: z.number().int().positive(),
  createdAt: z.string(),
  updatedAt: z.string(),
})

const jsonHeaders = { 'Content-Type': 'application/json' }

async function request<T>(path: string, init: RequestInit, schema: z.ZodType<T>): Promise<T> {
  const response = await fetch(`${API_BASE_URL}${path}`, {
    ...init,
    headers: {
      ...jsonHeaders,
      ...((localStorage.getItem(AUTH_KEY) || sessionStorage.getItem(AUTH_KEY)) ? { Authorization: 'Bearer ' + (localStorage.getItem(AUTH_KEY) || sessionStorage.getItem(AUTH_KEY)) } : {}),
      ...init.headers,
    },
  })

  if (!response.ok) {
    let message = `Ошибка API (${response.status})`
    try {
      const body = await response.json() as { message?: string; title?: string }
      message = body.message ?? body.title ?? message
    } catch {
      // Some API errors intentionally have no response body.
    }
    throw new ApiError(response.status, message)
  }

  if (response.status === 204) return undefined as T
  return schema.parse(await response.json())
}

const array = <T>(schema: z.ZodType<T>) => z.array(schema)

export type ApiWorkspace = z.infer<typeof workspaceSchema>
export type ApiWorkspaceMember = z.infer<typeof workspaceMemberSchema>
export type ApiProject = z.infer<typeof projectSchema>
export type ApiTask = z.infer<typeof taskSchema>

import type { MemberRole } from '../types/member'
import type { Task } from '../types/task'
import type { Workspace } from '../types/workspace'

export function toWorkspaceView(workspace: ApiWorkspace, tasks: ApiTask[] = []): Workspace {
  return {
    id: String(workspace.id),
    name: workspace.name,
    description: workspace.description ?? '',
    createdAt: workspace.createdAt,
    members: workspace.members.map((member) => ({
      id: String(member.userId),
      userId: member.userId,
      email: `Пользователь #${member.userId}`,
      nickname: `Пользователь #${member.userId}`,
      role: member.role.toLowerCase() as MemberRole,
    })),
    tasks: tasks.map(toTaskView),
  }
}

export function toTaskView(task: ApiTask): Task {
  const status = task.status === 'InProgress'
    ? 'in_progress'
    : task.status === 'Done'
      ? 'done'
      : 'todo'

  return {
    id: String(task.id),
    apiId: task.id,
    title: task.title,
    description: task.description ?? '',
    status,
    assigneeEmail: task.assigneeId ? `Пользователь #${task.assigneeId}` : '',
  }
}

const authSchema = z.object({ accessToken: z.string().min(1), email: z.string() })

export const api = {
  login: (email: string, password: string) => request('/api/auth/login', { method: 'POST', body: JSON.stringify({ email, password }) }, authSchema),
  register: (email: string, name: string, password: string) => request('/api/auth/register', { method: 'POST', body: JSON.stringify({ email, name, password }) }, authSchema),
  listWorkspaces: () => request('/api/workspaces', { method: 'GET' }, array(workspaceSchema)),
  getWorkspace: (id: number) => request(`/api/workspaces/${id}`, { method: 'GET' }, workspaceSchema),
  createWorkspace: (payload: { name: string; description?: string }) => request(
    '/api/workspaces',
    { method: 'POST', body: JSON.stringify(payload) },
    workspaceSchema,
  ),
  getProjects: (workspaceId: number) => request(
    `/api/workspaces/${workspaceId}/projects`,
    { method: 'GET' },
    array(projectSchema),
  ),
  createProject: (workspaceId: number, payload: { name: string }) => request(
    `/api/workspaces/${workspaceId}/projects`,
    { method: 'POST', body: JSON.stringify(payload) },
    projectSchema,
  ),
  listTasks: (projectId: number) => request(
    `/api/tasks?projectId=${projectId}`,
    { method: 'GET' },
    array(taskSchema),
  ),
  createTask: (payload: { title: string; description?: string; projectId: number; assigneeId?: number }) => request(
    '/api/tasks',
    { method: 'POST', body: JSON.stringify({ ...payload, tags: [] }) },
    taskSchema,
  ),
  updateTask: (id: number, payload: { status: 'Backlog' | 'Todo' | 'InProgress' | 'Review' | 'Done' }) => request(
    `/api/tasks/${id}`,
    { method: 'PATCH', body: JSON.stringify(payload) },
    taskSchema,
  ),
  deleteTask: (id: number) => request(`/api/tasks/${id}`, { method: 'DELETE' }, z.undefined()),
  inviteMember: (workspaceId: number, payload: { userId: number; role: 'Admin' | 'Member' | 'Viewer' }) => request(
    `/api/workspaces/${workspaceId}/members`,
    { method: 'POST', body: JSON.stringify(payload) },
    workspaceMemberSchema,
  ),
  changeMemberRole: (workspaceId: number, userId: number, role: 'Owner' | 'Admin' | 'Member' | 'Viewer') => request(
    `/api/workspaces/${workspaceId}/members/${userId}`,
    { method: 'PUT', body: JSON.stringify({ role }) },
    workspaceMemberSchema,
  ),
  removeMember: (workspaceId: number, userId: number) => request(
    `/api/workspaces/${workspaceId}/members/${userId}`,
    { method: 'DELETE' },
    z.undefined(),
  ),
}
