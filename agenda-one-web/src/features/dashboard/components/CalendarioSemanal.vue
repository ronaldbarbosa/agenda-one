<script setup lang="ts">
import { computed, onBeforeUnmount, ref } from 'vue'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import MenuAcoesAtividade from './MenuAcoesAtividade.vue'
import type { AtividadeNaSemana } from '../utils'
import type { AcaoStatusAtividade } from '../types'
import { chaveDaData, formatarHora, formatarPeriodo, rotuloStatus } from '../utils'

const props = defineProps<{
  inicioSemana: Date
  dias: Date[]
  atividades: AtividadeNaSemana[]
  feriados: { data: string; nome: string }[]
  permiteFeriados: boolean
  carregando: boolean
  podeGerenciar: boolean
  salvando: boolean
}>()

const emit = defineEmits<{
  anterior: []
  proxima: []
  hoje: []
  novoHorario: [dia: Date, hora: number]
  moverAtividade: [atividade: AtividadeNaSemana, novoInicio: Date, novoFim: Date]
  editar: [atividade: AtividadeNaSemana]
  excluir: [atividade: AtividadeNaSemana]
  alterarStatus: [id: string, acao: AcaoStatusAtividade]
  gerenciarRecorrencia: [atividade: AtividadeNaSemana]
  encerrarRecorrencia: [atividade: AtividadeNaSemana]
}>()

const horas = Array.from({ length: 24 }, (_, hora) => hora)
const fimSemana = computed(() => props.dias.at(-1) ?? props.inicioSemana)
const periodo = computed(() => formatarPeriodo(props.inicioSemana, fimSemana.value))
const hoje = chaveDaData(new Date())
const alturaHora = 56
const alturaDia = horas.length * alturaHora
const tracksRef = ref<HTMLElement[]>([])

interface EstadoArrasto {
  chave: string
  titulo: string
  dia: Date
  diaChave: string
  inicioMinutos: number
  duracaoMinutos: number
  bloqueado: boolean
}

const arrasto = ref<EstadoArrasto | null>(null)
let limparListenersArrasto: (() => void) | null = null

function rotuloDoDia(data: Date) {
  return new Intl.DateTimeFormat('pt-BR', {
    weekday: 'short',
    day: 'numeric',
    month: 'short',
  }).format(data)
}

function rotuloHora(hora: number) {
  return `${String(hora).padStart(2, '0')}:00`
}

function corStatus(status: number): 'success' | 'info' | 'danger' | 'secondary' {
  if (status === 2) return 'info'
  if (status === 3) return 'danger'
  if (status === 4) return 'success'
  return 'secondary'
}

function encaminharMudancaStatus(id: string, acao: AcaoStatusAtividade) {
  emit('alterarStatus', id, acao)
}

function atividadesDoDia(data: Date) {
  const inicioDia = new Date(data)
  inicioDia.setHours(0, 0, 0, 0)
  const fimDia = new Date(inicioDia)
  fimDia.setDate(fimDia.getDate() + 1)

  const doDia = props.atividades
    .filter((atividade) => atividade.inicio < fimDia && atividade.fim > inicioDia)
    .map((atividade) => ({
      ...atividade,
      inicioVisivel: new Date(Math.max(atividade.inicio.getTime(), inicioDia.getTime())),
      fimVisivel: new Date(Math.min(atividade.fim.getTime(), fimDia.getTime())),
    }))
    .sort((a, b) => a.inicioVisivel.getTime() - b.inicioVisivel.getTime())

  const fimDaPista: number[] = []
  const intervalos = doDia.map((atividade) => {
    const inicioMinutos =
      atividade.inicioVisivel.getHours() * 60 + atividade.inicioVisivel.getMinutes()
    const fimMinutos =
      atividade.fimVisivel.getTime() === fimDia.getTime()
        ? 1440
        : atividade.fimVisivel.getHours() * 60 + atividade.fimVisivel.getMinutes()
    const duracao = Math.max(fimMinutos - inicioMinutos, 15)
    let pista = fimDaPista.findIndex((fim) => fim <= inicioMinutos)
    if (pista === -1) pista = fimDaPista.length
    fimDaPista[pista] = inicioMinutos + duracao
    return { atividade, inicioMinutos, duracao, pista }
  })
  const totalPistas = Math.max(fimDaPista.length, 1)

  return intervalos.map(({ atividade, inicioMinutos, duracao, pista }) => ({
    ...atividade,
    estilo: {
      top: `${(inicioMinutos / 60) * alturaHora + 2}px`,
      height: `${Math.max((duracao / 60) * alturaHora - 4, 20)}px`,
      left: `calc(${(pista / totalPistas) * 100}% + 2px)`,
      width: `calc(${100 / totalPistas}% - 4px)`,
    },
  }))
}

function quantidadeNoDia(data: Date) {
  return atividadesDoDia(data).length
}

function feriadoDoDia(data: Date) {
  return props.feriados.find((feriado) => feriado.data === chaveDaData(data))
}

function ehFeriado(data: Date) {
  return Boolean(feriadoDoDia(data))
}

function nomeFeriado(data: Date) {
  return feriadoDoDia(data)?.nome ?? ''
}

function horarioBloqueado(data: Date) {
  return ehFeriado(data) && !props.permiteFeriados
}

function formatarMinutos(totalMinutos: number) {
  const horasInt = Math.floor(totalMinutos / 60)
  const mins = totalMinutos % 60
  return `${String(horasInt).padStart(2, '0')}:${String(mins).padStart(2, '0')}`
}

function iniciarArrasto(evento: PointerEvent, atividade: AtividadeNaSemana) {
  if (!props.podeGerenciar || props.salvando) return
  if (evento.button !== 0) return
  if ((evento.target as HTMLElement | null)?.closest('.activity-actions')) return

  const bloco = evento.currentTarget as HTMLElement | null
  if (!bloco) return

  const rect = bloco.getBoundingClientRect()
  const offsetY = evento.clientY - rect.top
  const startX = evento.clientX
  const startY = evento.clientY
  const duracaoMs = Math.max(atividade.fim.getTime() - atividade.inicio.getTime(), 15 * 60 * 1000)
  const duracaoMinutos = Math.max(Math.round(duracaoMs / 60000), 15)
  let ativo = false

  function atualizarDestino(clientX: number, clientY: number) {
    const tracks = tracksRef.value
    if (tracks.length === 0 || props.dias.length === 0) return

    let indiceDia = tracks.findIndex((track) => {
      const r = track.getBoundingClientRect()
      return clientX >= r.left && clientX <= r.right
    })
    if (indiceDia === -1) {
      const primeiro = tracks[0]!.getBoundingClientRect()
      indiceDia = clientX < primeiro.left ? 0 : tracks.length - 1
    }

    const diaAlvo = props.dias[indiceDia]
    const trackAlvo = tracks[indiceDia]
    if (!diaAlvo || !trackAlvo) return

    const trackRect = trackAlvo.getBoundingClientRect()
    const relY = clientY - trackRect.top - offsetY
    const minutosBrutos = (relY / alturaHora) * 60
    const maximoInicio = Math.max(0, 1440 - Math.min(duracaoMinutos, 1440))
    const inicioMinutos = Math.min(
      Math.max(Math.round(minutosBrutos / 15) * 15, 0),
      maximoInicio,
    )

    arrasto.value = {
      chave: atividade.chave,
      titulo: atividade.titulo,
      dia: diaAlvo,
      diaChave: chaveDaData(diaAlvo),
      inicioMinutos,
      duracaoMinutos,
      bloqueado: horarioBloqueado(diaAlvo),
    }
  }

  function aoMover(e: PointerEvent) {
    if (!ativo) {
      if (Math.hypot(e.clientX - startX, e.clientY - startY) < 5) return
      ativo = true
    }
    e.preventDefault()
    atualizarDestino(e.clientX, e.clientY)
  }

  function encerrar() {
    limparListenersArrasto?.()
    limparListenersArrasto = null
    const destino = arrasto.value
    arrasto.value = null
    if (!ativo || !destino || destino.bloqueado) return

    const novoInicio = new Date(destino.dia)
    novoInicio.setHours(0, destino.inicioMinutos, 0, 0)
    if (novoInicio.getTime() === atividade.inicio.getTime()) return

    const novoFim = new Date(novoInicio.getTime() + duracaoMs)
    emit('moverAtividade', atividade, novoInicio, novoFim)
  }

  limparListenersArrasto?.()
  window.addEventListener('pointermove', aoMover)
  window.addEventListener('pointerup', encerrar)
  window.addEventListener('pointercancel', encerrar)
  limparListenersArrasto = () => {
    window.removeEventListener('pointermove', aoMover)
    window.removeEventListener('pointerup', encerrar)
    window.removeEventListener('pointercancel', encerrar)
  }
}

onBeforeUnmount(() => {
  limparListenersArrasto?.()
})
</script>

<template>
  <section class="week-panel" aria-labelledby="week-title">
    <div class="week-panel-heading">
      <div>
        <p class="section-kicker">CALENDÁRIO</p>
        <h2 id="week-title">{{ periodo }}</h2>
      </div>
      <div class="week-actions">
        <Button label="Hoje" text severity="secondary" @click="emit('hoje')" />
        <Button aria-label="Semana anterior" text severity="secondary" @click="emit('anterior')">
          ‹
        </Button>
        <Button aria-label="Próxima semana" text severity="secondary" @click="emit('proxima')">
          ›
        </Button>
      </div>
    </div>

    <div class="calendar-body">
      <div
        class="calendar-scroll"
        aria-label="Calendário semanal com horários na vertical e dias na horizontal"
      >
        <div class="calendar-grid" role="table" aria-label="Calendário semanal por dia e horário">
        <div class="corner-label" role="columnheader">Horário</div>
        <div
          v-for="dia in dias"
          :key="chaveDaData(dia)"
          class="day-label"
          :class="{ today: chaveDaData(dia) === hoje, holiday: ehFeriado(dia) }"
          role="columnheader"
        >
          <strong>{{ rotuloDoDia(dia) }}</strong>
          <span class="day-label-details">
            <small v-if="ehFeriado(dia)" class="holiday-label" :title="nomeFeriado(dia)">
              {{ nomeFeriado(dia) }}
            </small>
            <small>{{ quantidadeNoDia(dia) || '—' }}</small>
          </span>
        </div>

        <div class="time-axis" role="rowheader">
          <span v-for="hora in horas" :key="hora" class="hour-label">
            {{ rotuloHora(hora) }}
          </span>
        </div>
        <div
          v-for="dia in dias"
          :key="`track-${chaveDaData(dia)}`"
          ref="tracksRef"
          class="day-track"
          :class="{ 'holiday-blocked': horarioBloqueado(dia) }"
          role="gridcell"
          :style="{ height: `${alturaDia}px` }"
        >
          <button
            v-for="hora in horas"
            :key="hora"
            type="button"
            class="time-slot"
            :disabled="horarioBloqueado(dia)"
            :style="{ top: `${hora * alturaHora}px` }"
            :aria-label="
              horarioBloqueado(dia)
                ? `${nomeFeriado(dia)}: cadastro bloqueado em ${rotuloDoDia(dia)}`
                : `Criar atividade ${rotuloDoDia(dia)} às ${rotuloHora(hora)}`
            "
            @click="emit('novoHorario', dia, hora)"
          />
          <div
            v-for="atividade in atividadesDoDia(dia)"
            :key="atividade.chave"
            class="activity-block"
            :class="[
              `status-${atividade.status}`,
              {
                draggable: podeGerenciar && !salvando,
                dragging: arrasto?.chave === atividade.chave,
              },
            ]"
            :style="atividade.estilo"
            :title="`${atividade.titulo} · ${formatarHora(atividade.inicioVisivel)}–${formatarHora(atividade.fimVisivel)}`"
            @pointerdown="iniciarArrasto($event, atividade)"
          >
            <div class="activity-block-heading">
              <span class="activity-block-time">
                {{ formatarHora(atividade.inicioVisivel) }}–{{ formatarHora(atividade.fimVisivel) }}
              </span>
              <MenuAcoesAtividade
                v-if="podeGerenciar"
                :atividade="atividade"
                :disabled="salvando"
                @editar="emit('editar', $event)"
                @excluir="emit('excluir', $event)"
                @alterar-status="encaminharMudancaStatus"
                @gerenciar-recorrencia="emit('gerenciarRecorrencia', $event)"
                @encerrar-recorrencia="emit('encerrarRecorrencia', $event)"
              />
            </div>
            <strong>{{ atividade.titulo }}</strong>
            <Tag :value="rotuloStatus[atividade.status]" :severity="corStatus(atividade.status)" />
          </div>
          <div
            v-if="arrasto && arrasto.diaChave === chaveDaData(dia)"
            class="activity-drop-preview"
            :class="{ blocked: arrasto.bloqueado }"
            :style="{
              top: `${(arrasto.inicioMinutos / 60) * alturaHora + 2}px`,
              height: `${Math.max((arrasto.duracaoMinutos / 60) * alturaHora - 4, 20)}px`,
            }"
          >
            <span>
              {{ formatarMinutos(arrasto.inicioMinutos) }}–{{
                formatarMinutos(Math.min(arrasto.inicioMinutos + arrasto.duracaoMinutos, 1440))
              }}
            </span>
            <strong>{{ arrasto.bloqueado ? 'Feriado bloqueado' : arrasto.titulo }}</strong>
          </div>
          </div>
        </div>
      </div>
      <div v-if="carregando" class="calendar-loading" role="status">Carregando atividades…</div>
    </div>
    <p class="calendar-hint">
      Clique em um horário para criar uma atividade. Feriados nacionais são identificados na grade.
    </p>
  </section>
</template>

<style scoped>
.week-panel {
  overflow: hidden;
  border: 1px solid #e7ebf2;
  border-radius: 18px;
  background: #fff;
  box-shadow: 0 8px 28px rgb(25 41 80 / 4%);
}
.week-panel-heading {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 24px 28px 20px;
}
.section-kicker {
  margin: 0 0 7px;
  color: #8190a8;
  font-size: 10px;
  font-weight: 700;
  letter-spacing: 0.11em;
}
.week-panel-heading h2 {
  margin: 0;
  color: #1c2942;
  font-size: 20px;
  font-weight: 650;
  letter-spacing: -0.5px;
  text-transform: capitalize;
}
.week-actions {
  display: flex;
  align-items: center;
  gap: 2px;
}
.week-actions :deep(.p-button) {
  color: #5f6e87;
}
.calendar-body {
  position: relative;
}
.calendar-scroll {
  max-height: min(74vh, 780px);
  overflow: auto;
  border-top: 1px solid #edf0f5;
  scrollbar-color: #c8d0df #f5f7fb;
  scrollbar-width: thin;
}
.calendar-loading {
  position: absolute;
  inset: 0;
  z-index: 25;
  display: grid;
  place-items: center;
  background: rgb(255 255 255 / 72%);
  backdrop-filter: blur(1px);
  color: #5f6e87;
  font-size: 13px;
  font-weight: 550;
}
.calendar-grid {
  display: grid;
  grid-template-columns: 76px repeat(7, minmax(120px, 1fr));
  grid-template-rows: 46px max-content;
  min-width: 980px;
}
.corner-label,
.day-label {
  position: sticky;
  top: 0;
  z-index: 5;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 5px;
  border-right: 1px solid #e9edf4;
  border-bottom: 1px solid #e9edf4;
  padding: 8px;
  background: #f8f9fc;
  color: #5d6b83;
  font-size: 10px;
  text-transform: capitalize;
}
.corner-label {
  left: 0;
  z-index: 7;
  color: #7c899e;
  font-weight: 650;
}
.day-label strong {
  font-weight: 600;
}
.day-label small {
  color: #98a3b4;
  font-size: 10px;
}
.day-label-details {
  display: grid;
  justify-items: end;
  gap: 2px;
}
.day-label.holiday {
  background: #fff8ec;
}
.holiday-label {
  color: #a36513 !important;
  font-size: 8px !important;
  font-weight: 650;
  max-width: 96px;
  overflow: hidden;
  text-align: right;
  text-overflow: ellipsis;
  white-space: nowrap;
}
.day-label.today {
  color: #4e62d9;
}
.time-axis {
  position: sticky;
  left: 0;
  z-index: 4;
  display: grid;
  grid-template-rows: repeat(24, 56px);
  border-right: 1px solid #e9edf4;
  background: #fff;
}
.hour-label {
  transform: translateY(-7px);
  padding: 0 7px 0 0;
  color: #8b97aa;
  font-size: 10px;
  text-align: right;
}
.hour-label:first-child {
  transform: translateY(2px);
}
.day-track {
  position: relative;
  min-width: 0;
  border-right: 1px solid #edf0f5;
  background: repeating-linear-gradient(
    to bottom,
    transparent 0,
    transparent 55px,
    #edf0f5 55px,
    #edf0f5 56px
  );
}
.time-slot {
  position: absolute;
  left: 0;
  z-index: 1;
  width: 100%;
  height: 56px;
  border: 0;
  border-top: 1px solid transparent;
  padding: 0;
  background: transparent;
  cursor: pointer;
}
.time-slot:hover {
  background: rgb(78 98 217 / 8%);
}
.time-slot:focus-visible {
  z-index: 2;
  outline: 2px solid #5268db;
  outline-offset: -2px;
}
.day-track.holiday-blocked {
  background-color: #fffaf2;
}
.time-slot:disabled {
  background: repeating-linear-gradient(
    135deg,
    rgb(202 154 79 / 8%),
    rgb(202 154 79 / 8%) 5px,
    transparent 5px,
    transparent 10px
  );
  cursor: not-allowed;
}
.activity-block {
  position: absolute;
  z-index: 3;
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: 3px;
  overflow: visible;
  border: 1px solid #dce2ec;
  border-left: 3px solid #8793a8;
  border-radius: 6px;
  padding: 4px 5px;
  background: #f4f6fa;
  color: #364152;
  pointer-events: none;
}
.activity-block.draggable {
  pointer-events: auto;
  cursor: grab;
  touch-action: none;
  user-select: none;
}
.activity-block.draggable:active {
  cursor: grabbing;
}
.activity-block.dragging {
  opacity: 0.4;
}
.activity-drop-preview {
  position: absolute;
  left: 2px;
  right: 2px;
  z-index: 20;
  display: flex;
  flex-direction: column;
  gap: 2px;
  border: 2px dashed #4e62d9;
  border-radius: 6px;
  padding: 4px 6px;
  background: rgb(78 98 217 / 14%);
  color: #2d3e6f;
  font-size: 9px;
  pointer-events: none;
}
.activity-drop-preview strong {
  overflow: hidden;
  font-size: 10px;
  text-overflow: ellipsis;
  white-space: nowrap;
}
.activity-drop-preview.blocked {
  border-color: #c74a57;
  background: rgb(199 74 87 / 14%);
  color: #7d2932;
}
.activity-block:has(.activity-actions[open]),
.activity-block:focus-within {
  z-index: 30;
}
.activity-block.status-1 {
  border-color: #dce2ec;
  border-left-color: #8793a8;
  background: #f4f6fa;
  color: #364152;
}
.activity-block.status-1 .activity-block-time {
  color: #67748b;
}
.activity-block.status-2 {
  border-color: #d6dffb;
  border-left-color: #6478e4;
  background: #eef2ff;
  color: #2d3e6f;
}
.activity-block.status-2 .activity-block-time {
  color: #5468b8;
}
.activity-block.status-3 {
  border-color: #f2d5d8;
  border-left-color: #d87078;
  background: #fdf2f3;
  color: #6e2d34;
}
.activity-block.status-3 .activity-block-time {
  color: #a94f57;
}
.activity-block.status-4 {
  border-color: #cbe7d9;
  border-left-color: #4fa37a;
  background: #effaf4;
  color: #22543d;
}
.activity-block.status-4 .activity-block-time {
  color: #3b7d5d;
}
.activity-block-heading {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 2px;
  width: 100%;
  min-width: 0;
}
.activity-block-time {
  overflow: hidden;
  color: #6575b4;
  font-size: 9px;
  text-overflow: ellipsis;
  white-space: nowrap;
}
.activity-block strong {
  display: -webkit-box;
  overflow: hidden;
  font-size: 10px;
  font-weight: 620;
  -webkit-box-orient: vertical;
  -webkit-line-clamp: 2;
}
.activity-block :deep(.p-tag) {
  padding: 1px 5px;
  font-size: 8px;
}
.calendar-hint {
  margin: 0;
  padding: 12px 18px;
  color: #8b97aa;
  font-size: 11px;
}
.calendar-message {
  padding: 40px 24px;
  color: #79869c;
  text-align: center;
  font-size: 13px;
}
@media (max-width: 640px) {
  .week-panel-heading {
    align-items: flex-start;
    gap: 10px;
    padding: 20px 16px 15px;
  }
  .week-panel-heading h2 {
    font-size: 17px;
  }
  .week-actions {
    gap: 0;
  }
  .week-actions :deep(.p-button) {
    padding: 0.5rem;
    font-size: 12px;
  }
  .calendar-grid {
    grid-template-columns: 64px repeat(7, minmax(120px, 1fr));
  }
}
</style>
