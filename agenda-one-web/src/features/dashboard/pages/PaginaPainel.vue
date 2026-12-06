<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import Button from 'primevue/button'
import Message from 'primevue/message'
import Select from 'primevue/select'
import Menu from 'primevue/menu'
import { useAuthStore } from '../../auth/stores/authStore'
import DialogoEscopoAtividade from '../components/DialogoEscopoAtividade.vue'
import DialogoAtividade from '../components/DialogoAtividade.vue'
import DialogoExcluirAtividade from '../components/DialogoExcluirAtividade.vue'
import DialogoExcluirAgenda from '../components/DialogoExcluirAgenda.vue'
import DialogoCompartilhamentosAgenda from '../components/DialogoCompartilhamentosAgenda.vue'
import DialogoRecorrencia from '../components/DialogoRecorrencia.vue'
import DialogoEncerrarRecorrencia from '../components/DialogoEncerrarRecorrencia.vue'
import DialogoAgenda from '../components/DialogoAgenda.vue'
import CabecalhoPainel from '../components/CabecalhoPainel.vue'
import ListaAgendaSemanal from '../components/ListaAgendaSemanal.vue'
import CalendarioSemanal from '../components/CalendarioSemanal.vue'
import { useDashboard } from '../composables/useDashboard'
import type {
  AcaoStatusAtividade,
  Agenda,
  AgendaCompartilhamento,
  Atividade,
  CriarAgenda,
  CriarAtividade,
  Recorrencia,
  SalvarAtividade,
} from '../types'
import {
  chaveDaData,
  expandirAtividades,
  gerarDiasDaSemana,
  segundaDaSemana,
  type AtividadeNaSemana,
} from '../utils'

const auth = useAuthStore()
const router = useRouter()
const {
  agendas,
  atividades,
  feriados,
  erroFeriados,
  carregandoAgendas,
  carregandoAtividades,
  salvando,
  erro,
  carregarAgendas,
  carregarAtividades,
  carregarFeriados,
  salvarAgenda,
  editarAgenda,
  definirAgendaAtiva,
  removerAgenda,
  carregarCompartilhamentos,
  compartilharComUsuario,
  revogarAcessoAgenda,
  carregarRecorrencia,
  salvarRecorrencia,
  encerrarSerieRecorrente,
  salvarAtividade,
  salvarOcorrencia,
  mudarStatusAtividade,
  removerAtividade,
  removerOcorrencia,
  limparErro,
} = useDashboard()

const agendaId = ref('')
const hoje = new Date()
const inicioSemana = ref(segundaDaSemana(hoje))
const diaSelecionado = ref(chaveDaData(hoje))
const agendaDialogVisivel = ref(false)
const excluirAgendaDialogVisivel = ref(false)
const compartilhamentosDialogVisivel = ref(false)
const recorrenciaDialogVisivel = ref(false)
const encerrarRecorrenciaDialogVisivel = ref(false)
const atividadeDialogVisivel = ref(false)
const excluirDialogVisivel = ref(false)
const escopoDialogVisivel = ref(false)
const horarioInicialAtividade = ref<string | null>(null)
const inicioOriginalEdicao = ref<string | null>(null)
const inicioOriginalExclusao = ref<string | null>(null)
const atividadeEmEdicao = ref<Atividade | null>(null)
const atividadeParaExcluir = ref<Atividade | null>(null)
const agendaEmEdicao = ref<Agenda | null>(null)
const agendaParaExcluir = ref<Agenda | null>(null)
const agendaMenu = ref<InstanceType<typeof Menu> | null>(null)
const compartilhamentosAgenda = ref<AgendaCompartilhamento[]>([])
const sucessoCompartilhamento = ref('')
const recorrenciaEmEdicao = ref<Recorrencia | null>(null)
const atividadeDaRecorrencia = ref<Atividade | null>(null)
const atividadeParaEncerrarRecorrencia = ref<AtividadeNaSemana | null>(null)
const ocorrenciaSelecionada = ref<AtividadeNaSemana | null>(null)
const acaoDeEscopo = ref<'editar' | 'excluir'>('editar')
const escopoExclusao = ref<'serie' | 'ocorrencia'>('serie')
const limitesOcorrencia = ref<{ inicioMinimo: string; inicioMaximo: string | null } | null>(null)
const CHAVE_VISUALIZACAO_CALENDARIO = 'agenda-one:visualizacao-calendario'

function lerVisualizacaoInicial(): 'grade-horaria' | 'lista-diaria' {
  try {
    const salvo = localStorage.getItem(CHAVE_VISUALIZACAO_CALENDARIO)
    if (salvo === 'grade-horaria' || salvo === 'lista-diaria') return salvo
  } catch {
    // ignore storage errors
  }
  return 'grade-horaria'
}

const visualizacaoCalendario = ref<'grade-horaria' | 'lista-diaria'>(lerVisualizacaoInicial())

watch(visualizacaoCalendario, (valor) => {
  try {
    localStorage.setItem(CHAVE_VISUALIZACAO_CALENDARIO, valor)
  } catch {
    // ignore storage errors
  }
})
const agendasCarregadas = ref(false)
const dias = computed(() => gerarDiasDaSemana(inicioSemana.value))
const atividadesDaSemana = computed(() => expandirAtividades(atividades.value))
const agendaSelecionada = computed(
  () => agendas.value.find((agenda) => agenda.id === agendaId.value) ?? null,
)
const podeCriarAtividade = computed(
  () =>
    agendaSelecionada.value?.ativo === true &&
    agendaSelecionada.value.usuarioId === auth.usuario?.id,
)
const nomeCurto = computed(() => auth.usuario?.nome.trim().split(/\s+/)[0] ?? 'sua agenda')
const dataPorExtenso = new Intl.DateTimeFormat('pt-BR', { dateStyle: 'full' }).format(hoje)
const opcoesAgenda = computed(() => {
  const agenda = agendaSelecionada.value
  if (!agenda || agenda.usuarioId !== auth.usuario?.id) return []
  const opcoes = []
  if (agenda.ativo) {
    opcoes.push({ label: 'Editar agenda', command: abrirEdicaoAgenda })
    opcoes.push({ label: 'Gerenciar compartilhamentos', command: abrirCompartilhamentos })
    opcoes.push({
      label: 'Desativar agenda',
      command: () => void definirAgendaAtiva(agenda.id, false),
    })
    opcoes.push({
      separator: true,
    })
    opcoes.push({ label: 'Excluir agenda', command: pedirExclusaoAgenda })
  } else {
    opcoes.push({
      label: 'Reativar agenda',
      command: () => void definirAgendaAtiva(agenda.id, true),
    })
    opcoes.push({
      label: 'Editar ou excluir: reative a agenda primeiro',
      disabled: true,
    })
  }
  return opcoes
})

watch([agendaId, inicioSemana], ([id, inicio]) => {
  if (!id) return
  const fim = new Date(inicio)
  fim.setDate(fim.getDate() + 7)
  fim.setMilliseconds(-1)
  void carregarAtividades(id, inicio, fim)
  void carregarFeriados(inicio, fim)
})

watch(
  () => auth.autenticado,
  (autenticado) => {
    if (!autenticado) void router.replace({ name: 'login' })
  },
)

onMounted(carregarAgendasIniciais)

async function carregarAgendasIniciais() {
  if (!(await carregarAgendas())) return
  agendasCarregadas.value = true
  const inicial = agendas.value.find((agenda) => agenda.ativo) ?? agendas.value[0]
  if (inicial) agendaId.value = inicial.id
}

function moverSemana(diasDeDeslocamento: number) {
  const novaSemana = new Date(inicioSemana.value)
  novaSemana.setDate(novaSemana.getDate() + diasDeDeslocamento)
  inicioSemana.value = novaSemana
  diaSelecionado.value = chaveDaData(novaSemana)
}

function irParaHoje() {
  inicioSemana.value = segundaDaSemana(new Date())
  diaSelecionado.value = chaveDaData(new Date())
}

function abrirDialogoAgenda() {
  limparErro()
  agendaEmEdicao.value = null
  agendaDialogVisivel.value = true
}

function abrirEdicaoAgenda() {
  if (!agendaSelecionada.value?.ativo) return
  limparErro()
  agendaEmEdicao.value = agendaSelecionada.value
  agendaDialogVisivel.value = true
}

function pedirExclusaoAgenda() {
  if (!agendaSelecionada.value?.ativo) return
  limparErro()
  agendaParaExcluir.value = agendaSelecionada.value
  excluirAgendaDialogVisivel.value = true
}

async function confirmarExclusaoAgenda() {
  if (!agendaParaExcluir.value) return
  const idRemovido = agendaParaExcluir.value.id
  if (!(await removerAgenda(idRemovido))) return
  excluirAgendaDialogVisivel.value = false
  agendaParaExcluir.value = null
  if (agendaId.value === idRemovido) {
    const proxima = agendas.value.find((agenda) => agenda.ativo) ?? agendas.value[0]
    agendaId.value = proxima?.id ?? ''
  }
}

async function abrirCompartilhamentos() {
  const agenda = agendaSelecionada.value
  if (!agenda?.ativo || agenda.usuarioId !== auth.usuario?.id) return
  limparErro()
  sucessoCompartilhamento.value = ''
  compartilhamentosAgenda.value = []
  compartilhamentosDialogVisivel.value = true
  compartilhamentosAgenda.value = (await carregarCompartilhamentos(agenda.id)) ?? []
}

async function compartilharPessoa(email: string) {
  const agenda = agendaSelecionada.value
  if (!agenda) return
  limparErro()
  sucessoCompartilhamento.value = ''
  if (!(await compartilharComUsuario(agenda.id, email))) return
  sucessoCompartilhamento.value = `Acesso concedido para ${email}.`
  compartilhamentosAgenda.value = (await carregarCompartilhamentos(agenda.id)) ?? []
}

async function revogarAcessoPessoa(email: string) {
  const agenda = agendaSelecionada.value
  if (!agenda) return
  limparErro()
  sucessoCompartilhamento.value = ''
  if (!(await revogarAcessoAgenda(agenda.id, email))) return
  sucessoCompartilhamento.value = `O acesso de ${email} foi revogado.`
  compartilhamentosAgenda.value = (await carregarCompartilhamentos(agenda.id)) ?? []
}

function abrirDialogoAtividade() {
  limparErro()
  atividadeEmEdicao.value = null
  inicioOriginalEdicao.value = null
  limitesOcorrencia.value = null
  horarioInicialAtividade.value = null
  atividadeDialogVisivel.value = true
}

function editarAtividade(ocorrencia: AtividadeNaSemana) {
  const atividade = atividades.value.find((item) => item.id === ocorrencia.id)
  if (!atividade) return
  limparErro()
  if (atividade.recorrente) {
    atividadeEmEdicao.value = atividade
    ocorrenciaSelecionada.value = ocorrencia
    acaoDeEscopo.value = 'editar'
    escopoDialogVisivel.value = true
    return
  }
  abrirEdicao(atividade)
}

function abrirEdicao(atividade: Atividade) {
  atividadeEmEdicao.value = atividade
  inicioOriginalEdicao.value = null
  limitesOcorrencia.value = null
  horarioInicialAtividade.value = null
  atividadeDialogVisivel.value = true
}

function pedirExclusaoAtividade(ocorrencia: AtividadeNaSemana) {
  const atividade = atividades.value.find((item) => item.id === ocorrencia.id)
  if (!atividade) return
  limparErro()
  if (atividade.recorrente) {
    atividadeParaExcluir.value = atividade
    ocorrenciaSelecionada.value = ocorrencia
    acaoDeEscopo.value = 'excluir'
    escopoDialogVisivel.value = true
    return
  }
  atividadeParaExcluir.value = atividade
  escopoExclusao.value = 'serie'
  inicioOriginalExclusao.value = null
  excluirDialogVisivel.value = true
}

async function selecionarEscopo(escopo: 'serie' | 'ocorrencia') {
  escopoDialogVisivel.value = false
  const atividade =
    acaoDeEscopo.value === 'editar' ? atividadeEmEdicao.value : atividadeParaExcluir.value
  const ocorrencia = ocorrenciaSelecionada.value
  if (!atividade) return

  if (acaoDeEscopo.value === 'editar') {
    if (escopo === 'serie' || !ocorrencia) {
      abrirEdicao(atividade)
    } else {
      const recorrencia = (await carregarRecorrencia(atividade.id)) ?? null
      atividadeEmEdicao.value = {
        ...atividade,
        titulo: ocorrencia.titulo,
        descricao: ocorrencia.descricao,
        dataInicio: ocorrencia.inicio.toISOString(),
        dataFim: ocorrencia.fim.toISOString(),
        permiteConflito: ocorrencia.permiteConflito,
        antecedenciaNotificacaoMinutos: ocorrencia.antecedenciaNotificacaoMinutos,
      }
      inicioOriginalEdicao.value = ocorrencia.dataInicioOriginal
      limitesOcorrencia.value = {
        inicioMinimo: atividade.dataInicio,
        inicioMaximo: recorrencia?.dataFim ?? null,
      }
      horarioInicialAtividade.value = null
      atividadeDialogVisivel.value = true
    }
  } else {
    escopoExclusao.value = escopo
    inicioOriginalExclusao.value =
      escopo === 'ocorrencia' ? (ocorrencia?.dataInicioOriginal ?? null) : null
    excluirDialogVisivel.value = true
  }
  ocorrenciaSelecionada.value = null
}

async function confirmarExclusaoAtividade() {
  if (!atividadeParaExcluir.value) return
  const removida = inicioOriginalExclusao.value
    ? await removerOcorrencia(atividadeParaExcluir.value.id, inicioOriginalExclusao.value)
    : await removerAtividade(atividadeParaExcluir.value.id)
  if (!removida) return
  excluirDialogVisivel.value = false
  atividadeParaExcluir.value = null
  inicioOriginalExclusao.value = null
}

async function alterarStatus(id: string, acao: AcaoStatusAtividade) {
  await mudarStatusAtividade(id, acao)
}

async function abrirEdicaoRecorrencia(ocorrencia: AtividadeNaSemana) {
  const atividade = atividades.value.find((item) => item.id === ocorrencia.id)
  if (!atividade?.recorrente) return
  limparErro()
  const recorrencia = await carregarRecorrencia(atividade.id)
  if (!recorrencia) return
  atividadeDaRecorrencia.value = atividade
  recorrenciaEmEdicao.value = recorrencia
  recorrenciaDialogVisivel.value = true
}

async function salvarConfiguracaoRecorrencia(
  dados: Pick<Recorrencia, 'tipoRecorrencia' | 'dataFim'>,
) {
  if (!atividadeDaRecorrencia.value) return
  if (!(await salvarRecorrencia(atividadeDaRecorrencia.value.id, dados))) return
  recorrenciaDialogVisivel.value = false
  await recarregarSemanaSelecionada()
}

function pedirEncerramentoRecorrencia(ocorrencia: AtividadeNaSemana) {
  if (!ocorrencia.recorrente) return
  limparErro()
  atividadeParaEncerrarRecorrencia.value = ocorrencia
  encerrarRecorrenciaDialogVisivel.value = true
}

async function confirmarEncerramentoRecorrencia() {
  const atividade = atividadeParaEncerrarRecorrencia.value
  if (!atividade) return
  if (!(await encerrarSerieRecorrente(atividade.id))) return
  encerrarRecorrenciaDialogVisivel.value = false
  atividadeParaEncerrarRecorrencia.value = null
  await recarregarSemanaSelecionada()
}

async function recarregarSemanaSelecionada() {
  const inicio = inicioSemana.value
  const fim = new Date(inicio)
  fim.setDate(fim.getDate() + 7)
  fim.setMilliseconds(-1)
  if (agendaId.value) await carregarAtividades(agendaId.value, inicio, fim)
}

function abrirDialogoNoHorario(dia: Date, hora: number) {
  limparErro()
  atividadeEmEdicao.value = null
  inicioOriginalEdicao.value = null
  const inicio = new Date(dia)
  inicio.setHours(hora, 0, 0, 0)
  horarioInicialAtividade.value = paraDateTimeLocal(inicio)
  atividadeDialogVisivel.value = true
}

async function criarNovaAgenda(dados: CriarAgenda) {
  const agenda = agendaEmEdicao.value
    ? await editarAgenda(agendaEmEdicao.value.id, dados)
    : await salvarAgenda(dados)
  if (!agenda) return
  if (!agendaEmEdicao.value) agendaId.value = agenda.id
  agendaDialogVisivel.value = false
  agendaEmEdicao.value = null
}

async function criarNovaAtividade(formulario: SalvarAtividade) {
  const { recorrencia, ...dados } = formulario
  const atualizaSerieRecorrente =
    Boolean(atividadeEmEdicao.value?.recorrente) && !inicioOriginalEdicao.value
  const edicaoOcorrencia = Boolean(inicioOriginalEdicao.value && atividadeEmEdicao.value)
  const semanaAnterior = inicioSemana.value.getTime()
  const salva =
    inicioOriginalEdicao.value && atividadeEmEdicao.value
      ? await salvarOcorrencia(atividadeEmEdicao.value.id, inicioOriginalEdicao.value, dados)
      : await salvarAtividade(dados, atividadeEmEdicao.value?.id, recorrencia)
  if (!salva) return
  const inicio = new Date(dados.dataInicio)
  const novaSemana = segundaDaSemana(inicio)
  if (!edicaoOcorrencia) {
    inicioSemana.value = novaSemana
    diaSelecionado.value = chaveDaData(inicio)
  }
  if (
    (edicaoOcorrencia ||
      (atualizaSerieRecorrente && semanaAnterior === novaSemana.getTime())) &&
    agendaId.value
  ) {
    const fimSemana = new Date(inicioSemana.value)
    fimSemana.setDate(fimSemana.getDate() + 7)
    fimSemana.setMilliseconds(-1)
    await carregarAtividades(agendaId.value, inicioSemana.value, fimSemana)
  }
  atividadeDialogVisivel.value = false
  atividadeEmEdicao.value = null
  inicioOriginalEdicao.value = null
}

async function sair() {
  auth.sair()
  await router.replace({ name: 'login' })
}

async function moverAtividadeCalendario(
  ocorrencia: AtividadeNaSemana,
  novoInicio: Date,
  novoFim: Date,
) {
  const atividade = atividades.value.find((item) => item.id === ocorrencia.id)
  if (!atividade || !agendaId.value) return

  const dados: CriarAtividade = {
    agendaId: agendaId.value,
    titulo: ocorrencia.titulo,
    descricao: ocorrencia.descricao,
    dataInicio: novoInicio.toISOString(),
    dataFim: novoFim.toISOString(),
    permiteConflito: ocorrencia.permiteConflito,
    antecedenciaNotificacaoMinutos: ocorrencia.antecedenciaNotificacaoMinutos,
  }

  if (ocorrencia.recorrente) {
    await salvarOcorrencia(atividade.id, ocorrencia.dataInicioOriginal, dados)
    return
  }

  await salvarAtividade(dados, atividade.id)
}

function paraDateTimeLocal(data: Date) {
  const pad = (valor: number) => String(valor).padStart(2, '0')
  return `${data.getFullYear()}-${pad(data.getMonth() + 1)}-${pad(data.getDate())}T${pad(data.getHours())}:${pad(data.getMinutes())}`
}
</script>

<template>
  <div class="dashboard-page">
    <CabecalhoPainel
      v-if="auth.usuario"
      :usuario="auth.usuario"
      @logout="sair"
      @abrir-conta="router.push({ name: 'minha-conta' })"
    />

    <main class="dashboard-content">
      <section class="page-heading">
        <div>
          <p class="eyebrow">SEU ESPAÇO DE ORGANIZAÇÃO</p>
          <h1>Olá, {{ nomeCurto }}.</h1>
          <p class="subtitle">Veja sua semana e escolha o que vem a seguir.</p>
        </div>
        <span class="date-stamp">{{ dataPorExtenso }}</span>
      </section>

      <section class="dashboard-toolbar" aria-label="Ações da agenda">
        <div class="agenda-select">
          <label for="agenda-selecionada">Agenda</label>
          <Select
            id="agenda-selecionada"
            v-model="agendaId"
            :options="agendas"
            option-label="titulo"
            option-value="id"
            placeholder="Escolha uma agenda"
            :loading="carregandoAgendas"
            :disabled="agendas.length === 0"
            fluid
          >
            <template #option="slotProps">
              <span>{{ slotProps.option.titulo }}</span>
              <small v-if="!slotProps.option.ativo" class="inactive-label">Inativa</small>
            </template>
          </Select>
          <Button
            v-if="agendaSelecionada?.usuarioId === auth.usuario?.id"
            label="Gerenciar"
            severity="secondary"
            outlined
            :disabled="salvando"
            @click="agendaMenu?.toggle($event)"
          />
          <Menu ref="agendaMenu" :model="opcoesAgenda" popup />
        </div>
        <div class="toolbar-actions">
          <Button label="Nova agenda" severity="secondary" outlined @click="abrirDialogoAgenda" />
          <Button
            label="Nova atividade"
            :disabled="!podeCriarAtividade"
            @click="abrirDialogoAtividade"
          />
        </div>
      </section>

      <Message
        v-if="
          erro &&
          agendasCarregadas &&
          !agendaDialogVisivel &&
          !excluirAgendaDialogVisivel &&
          !compartilhamentosDialogVisivel &&
          !recorrenciaDialogVisivel &&
          !encerrarRecorrenciaDialogVisivel &&
          !atividadeDialogVisivel &&
          !excluirDialogVisivel
        "
        severity="error"
        :closable="false"
      >
        {{ erro }}
      </Message>

      <section v-if="carregandoAgendas" class="empty-panel" role="status">
        Carregando suas agendas…
      </section>
      <section v-else-if="erro && !agendasCarregadas" class="empty-panel load-error">
        <h2>Não foi possível carregar suas agendas</h2>
        <p>{{ erro }}</p>
        <Button
          label="Tentar novamente"
          severity="secondary"
          outlined
          @click="carregarAgendasIniciais"
        />
      </section>
      <section v-else-if="agendas.length === 0" class="empty-panel no-agendas">
        <span class="empty-icon" aria-hidden="true">▦</span>
        <h2>Comece criando uma agenda</h2>
        <p>Separe seus compromissos por contexto e organize sua semana em um só lugar.</p>
        <Button label="Criar minha primeira agenda" @click="agendaDialogVisivel = true" />
      </section>
      <template v-else-if="agendaSelecionada">
        <Message
          v-if="!agendaSelecionada.ativo"
          severity="warn"
          :closable="false"
          class="readonly-message"
        >
          Esta agenda está inativa e pode ser consultada, mas não recebe novas atividades.
        </Message>
        <Message
          v-else-if="agendaSelecionada.usuarioId !== auth.usuario?.id"
          severity="info"
          :closable="false"
          class="readonly-message"
        >
          Esta agenda foi compartilhada com você e está disponível apenas para consulta.
        </Message>
        <div class="calendar-view-toolbar">
          <span>Visualização</span>
          <div role="group" aria-label="Visualização do calendário" class="calendar-view-switch">
            <button
              type="button"
              :aria-pressed="visualizacaoCalendario === 'grade-horaria'"
              @click="visualizacaoCalendario = 'grade-horaria'"
            >
              Grade horária
            </button>
            <button
              type="button"
              :aria-pressed="visualizacaoCalendario === 'lista-diaria'"
              @click="visualizacaoCalendario = 'lista-diaria'"
            >
              Lista do dia
            </button>
          </div>
        </div>
        <Message v-if="erroFeriados" severity="warn" :closable="false" class="holiday-warning">
          Não foi possível carregar os feriados desta semana. A API ainda validará as atividades ao
          salvar.
        </Message>
        <CalendarioSemanal
          v-if="visualizacaoCalendario === 'grade-horaria'"
          :inicio-semana="inicioSemana"
          :dias="dias"
          :atividades="atividadesDaSemana"
          :feriados="feriados"
          :permite-feriados="agendaSelecionada.permiteFeriados"
          :carregando="carregandoAtividades"
          :pode-gerenciar="podeCriarAtividade"
          :salvando="salvando"
          @anterior="moverSemana(-7)"
          @proxima="moverSemana(7)"
          @hoje="irParaHoje"
          @novo-horario="abrirDialogoNoHorario"
          @mover-atividade="moverAtividadeCalendario"
          @editar="editarAtividade"
          @excluir="pedirExclusaoAtividade"
          @alterar-status="alterarStatus"
          @gerenciar-recorrencia="abrirEdicaoRecorrencia"
          @encerrar-recorrencia="pedirEncerramentoRecorrencia"
        />
        <ListaAgendaSemanal
          v-else
          :inicio-semana="inicioSemana"
          :dias="dias"
          :selecionado="diaSelecionado"
          :atividades="atividadesDaSemana"
          :feriados="feriados"
          :carregando="carregandoAtividades"
          :pode-gerenciar="podeCriarAtividade"
          :salvando="salvando"
          @anterior="moverSemana(-7)"
          @proxima="moverSemana(7)"
          @hoje="irParaHoje"
          @selecionar-dia="diaSelecionado = $event"
          @editar="editarAtividade"
          @excluir="pedirExclusaoAtividade"
          @alterar-status="alterarStatus"
          @gerenciar-recorrencia="abrirEdicaoRecorrencia"
          @encerrar-recorrencia="pedirEncerramentoRecorrencia"
        />
      </template>
      <section v-else class="empty-panel choose-agenda">
        <h2>Escolha uma agenda</h2>
        <p>Selecione uma agenda para carregar as atividades da semana.</p>
      </section>
    </main>

    <DialogoAgenda
      v-model:visible="agendaDialogVisivel"
      :agenda="agendaEmEdicao"
      :salvando="salvando"
      :erro="erro"
      @submit="criarNovaAgenda"
    />
    <DialogoExcluirAgenda
      v-model:visible="excluirAgendaDialogVisivel"
      :titulo="agendaParaExcluir?.titulo ?? ''"
      :salvando="salvando"
      :erro="erro"
      @confirmar="confirmarExclusaoAgenda"
    />
    <DialogoCompartilhamentosAgenda
      v-model:visible="compartilhamentosDialogVisivel"
      :agenda="agendaSelecionada"
      :compartilhamentos="compartilhamentosAgenda"
      :salvando="salvando"
      :erro="erro"
      :sucesso="sucessoCompartilhamento"
      @compartilhar="compartilharPessoa"
      @revogar="revogarAcessoPessoa"
    />
    <DialogoRecorrencia
      v-model:visible="recorrenciaDialogVisivel"
      :recorrencia="recorrenciaEmEdicao"
      :titulo-atividade="atividadeDaRecorrencia?.titulo ?? ''"
      :salvando="salvando"
      :erro="erro"
      @submit="salvarConfiguracaoRecorrencia"
    />
    <DialogoEncerrarRecorrencia
      v-model:visible="encerrarRecorrenciaDialogVisivel"
      :titulo-atividade="atividadeParaEncerrarRecorrencia?.titulo ?? ''"
      :salvando="salvando"
      :erro="erro"
      @confirmar="confirmarEncerramentoRecorrencia"
    />
    <DialogoAtividade
      v-model:visible="atividadeDialogVisivel"
      :agenda="agendaSelecionada"
      :atividade="atividadeEmEdicao"
      :horario-inicial="horarioInicialAtividade"
      :inicio-minimo="limitesOcorrencia?.inicioMinimo ?? null"
      :inicio-maximo="limitesOcorrencia?.inicioMaximo ?? null"
      :salvando="salvando"
      :erro="erro"
      @submit="criarNovaAtividade"
    />
    <DialogoEscopoAtividade
      v-model:visible="escopoDialogVisivel"
      :titulo="
        ocorrenciaSelecionada?.titulo ??
        atividadeEmEdicao?.titulo ??
        atividadeParaExcluir?.titulo ??
        ''
      "
      :acao="acaoDeEscopo"
      @selecionar="selecionarEscopo"
    />
    <DialogoExcluirAtividade
      v-model:visible="excluirDialogVisivel"
      :titulo="atividadeParaExcluir?.titulo ?? ''"
      :escopo="escopoExclusao"
      :salvando="salvando"
      :erro="erro"
      @confirmar="confirmarExclusaoAtividade"
    />
  </div>
</template>

<style scoped>
.dashboard-page {
  min-height: 100vh;
  background: #f5f7fb;
}
.dashboard-content {
  display: grid;
  gap: 22px;
  width: min(1160px, calc(100% - 48px));
  margin: 0 auto;
  padding: 42px 0 64px;
}
.page-heading {
  display: flex;
  justify-content: space-between;
  align-items: end;
  gap: 20px;
}
.eyebrow {
  margin: 0 0 8px;
  color: #6375d9;
  font-size: 10px;
  font-weight: 720;
  letter-spacing: 0.1em;
}
.page-heading h1 {
  margin: 0;
  color: #1b2943;
  font-size: clamp(30px, 4vw, 38px);
  font-weight: 650;
  letter-spacing: -1.6px;
}
.subtitle {
  margin: 8px 0 0;
  color: #79869c;
  font-size: 13px;
}
.date-stamp {
  padding-bottom: 3px;
  color: #8c97aa;
  font-size: 11px;
  text-transform: capitalize;
}
.dashboard-toolbar {
  display: flex;
  justify-content: space-between;
  align-items: end;
  gap: 20px;
  border: 1px solid #e7ebf2;
  border-radius: 14px;
  padding: 15px 18px;
  background: #fff;
}
.agenda-select {
  display: grid;
  gap: 7px;
  width: min(100%, 330px);
}
.agenda-select label {
  color: #67748b;
  font-size: 11px;
  font-weight: 600;
}
.agenda-select :deep(.p-select) {
  min-height: 42px;
  border-color: #e1e6ef;
}
.inactive-label {
  margin-left: auto;
  color: #929daf;
  font-size: 10px;
}
.toolbar-actions {
  display: flex;
  justify-content: flex-end;
  gap: 9px;
}
.empty-panel {
  display: grid;
  justify-items: center;
  align-content: center;
  min-height: 280px;
  border: 1px dashed #d8deeb;
  border-radius: 18px;
  padding: 32px;
  background: #fff;
  text-align: center;
}
.no-agendas {
  min-height: 350px;
}
.empty-icon {
  display: grid;
  place-items: center;
  width: 48px;
  height: 48px;
  border-radius: 14px;
  background: #edf0ff;
  color: #5268db;
  font-size: 23px;
}
.empty-panel h2 {
  margin: 15px 0 6px;
  color: #25334d;
  font-size: 19px;
  letter-spacing: -0.4px;
}
.empty-panel p {
  max-width: 380px;
  margin: 0 0 19px;
  color: #828ea2;
  font-size: 13px;
  line-height: 1.55;
}
.choose-agenda h2 {
  margin-top: 0;
}
.readonly-message {
  margin-bottom: -4px;
}
.calendar-view-toolbar {
  display: flex;
  align-items: center;
  justify-content: flex-end;
  gap: 10px;
  margin-bottom: -14px;
  color: #7d899d;
  font-size: 11px;
}
.calendar-view-switch {
  display: flex;
  gap: 2px;
  border: 1px solid #e3e8f1;
  border-radius: 9px;
  padding: 3px;
  background: #fff;
}
.calendar-view-switch button {
  border: 0;
  border-radius: 6px;
  padding: 6px 9px;
  background: transparent;
  color: #6f7c92;
  font: inherit;
  cursor: pointer;
}
.calendar-view-switch button[aria-pressed='true'] {
  background: #edf0ff;
  color: #4358ce;
  font-weight: 650;
}
@media (max-width: 720px) {
  .dashboard-content {
    width: calc(100% - 28px);
    gap: 16px;
    padding-top: 28px;
  }
  .page-heading {
    align-items: flex-start;
  }
  .date-stamp {
    display: none;
  }
  .dashboard-toolbar {
    display: grid;
    align-items: stretch;
    gap: 13px;
    padding: 13px;
  }
  .agenda-select {
    width: 100%;
  }
  .toolbar-actions {
    display: grid;
    grid-template-columns: 1fr 1fr;
  }
}
@media (max-width: 420px) {
  .toolbar-actions :deep(.p-button) {
    padding: 0.65rem 0.5rem;
    font-size: 11px;
  }
  .empty-panel {
    padding: 23px 17px;
  }
}
</style>
