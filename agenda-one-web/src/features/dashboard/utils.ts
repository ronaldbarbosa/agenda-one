import type { Atividade, Ocorrencia, StatusAtividade } from './types'

export interface AtividadeNaSemana {
  chave: string
  id: string
  titulo: string
  descricao: string | null
  inicio: Date
  fim: Date
  status: StatusAtividade
  dataInicioOriginal: string
  permiteConflito: boolean
  antecedenciaNotificacaoMinutos: number | null
  recorrente: boolean
}

export const rotuloStatus: Record<StatusAtividade, string> = {
  1: 'Agendada',
  2: 'Confirmada',
  3: 'Cancelada',
  4: 'Concluída',
}

export function expandirAtividades(atividades: Atividade[]): AtividadeNaSemana[] {
  return atividades
    .flatMap((atividade) => {
      const ocorrencias: Ocorrencia[] = atividade.recorrente
        ? (atividade.ocorrencias ?? [])
        : [
            {
              dataInicioOriginal: atividade.dataInicio,
              dataInicio: atividade.dataInicio,
              dataFim: atividade.dataFim,
              titulo: atividade.titulo,
              descricao: atividade.descricao,
              permiteConflito: atividade.permiteConflito,
              antecedenciaNotificacaoMinutos: atividade.antecedenciaNotificacaoMinutos,
            },
          ]

      return ocorrencias.map((ocorrencia) => ({
        chave: `${atividade.id}-${ocorrencia.dataInicioOriginal}`,
        id: atividade.id,
        titulo: ocorrencia.titulo,
        descricao: ocorrencia.descricao,
        inicio: new Date(ocorrencia.dataInicio),
        fim: new Date(ocorrencia.dataFim),
        status: atividade.status,
        dataInicioOriginal: ocorrencia.dataInicioOriginal,
        permiteConflito: ocorrencia.permiteConflito,
        antecedenciaNotificacaoMinutos: ocorrencia.antecedenciaNotificacaoMinutos,
        recorrente: atividade.recorrente,
      }))
    })
    .sort((a, b) => a.inicio.getTime() - b.inicio.getTime())
}

export function chaveDaData(data: Date) {
  const ano = data.getFullYear()
  const mes = String(data.getMonth() + 1).padStart(2, '0')
  const dia = String(data.getDate()).padStart(2, '0')
  return `${ano}-${mes}-${dia}`
}

export function segundaDaSemana(data: Date) {
  const segunda = new Date(data.getFullYear(), data.getMonth(), data.getDate())
  const deslocamento = (segunda.getDay() + 6) % 7
  segunda.setDate(segunda.getDate() - deslocamento)
  segunda.setHours(0, 0, 0, 0)
  return segunda
}

export function gerarDiasDaSemana(inicio: Date) {
  return Array.from({ length: 7 }, (_, indice) => {
    const data = new Date(inicio)
    data.setDate(inicio.getDate() + indice)
    return data
  })
}

export function formatarHora(data: Date) {
  return new Intl.DateTimeFormat('pt-BR', { hour: '2-digit', minute: '2-digit' }).format(data)
}

export function formatarPeriodo(inicio: Date, fim: Date) {
  const options: Intl.DateTimeFormatOptions = { month: 'long', year: 'numeric' }
  if (inicio.getMonth() === fim.getMonth()) {
    const primeiroDia = new Intl.DateTimeFormat('pt-BR', { day: 'numeric' }).format(inicio)
    const ultimoDia = new Intl.DateTimeFormat('pt-BR', { day: 'numeric' }).format(fim)
    const mesAno = new Intl.DateTimeFormat('pt-BR', options).format(fim)
    return `${primeiroDia}–${ultimoDia} de ${mesAno}`
  }

  return `${new Intl.DateTimeFormat('pt-BR', { day: 'numeric', month: 'short' }).format(inicio)} – ${new Intl.DateTimeFormat('pt-BR', { day: 'numeric', month: 'short', year: 'numeric' }).format(fim)}`
}
