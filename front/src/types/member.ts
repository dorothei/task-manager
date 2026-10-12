export type MemberRole = 'owner' | 'admin' | 'member' | 'viewer'

export type Member = {
  id: string
  userId: number
  email: string
  nickname: string
  role: MemberRole
}
