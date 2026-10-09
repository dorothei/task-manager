import { Member } from './member'
import { Task } from './task'


export type Workspace = {
  id: string
  name: string
  description: string
  createdAt: string
  members: Member[]
  tasks: Task[]
}