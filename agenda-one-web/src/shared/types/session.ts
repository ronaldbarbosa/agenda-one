export interface AccessSession<TUser = unknown> {
  token: string
  expiraEm: string
  tokenRenovacao?: string
  renovacaoExpiraEm?: string
  usuario: TUser
}
