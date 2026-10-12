

export type Task = {
  id: string
  apiId: number
  title: string
  description: string
  status: 'todo' | 'in_progress' | 'done'
  assigneeEmail: string
}
