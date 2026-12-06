import type { AccessSession } from '../../shared/types/session'
import type { Usuario } from '../../shared/types/user'

export type { Usuario } from '../../shared/types/user'

export type Sessao = AccessSession<Usuario>

export interface DadosCadastro {
  nome: string
  email: string
  senha: string
}

export interface DadosLogin {
  email: string
  senha: string
}
