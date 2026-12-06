<script setup lang="ts">
import { computed } from 'vue'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import MenuAcoesAtividade from './MenuAcoesAtividade.vue'
import type { AtividadeNaSemana } from '../utils'
import type { AcaoStatusAtividade } from '../types'
import { chaveDaData, formatarHora, formatarPeriodo, rotuloStatus } from '../utils'

const props = defineProps<{
  inicioSemana: Date
  dias: Date[]
  selecionado: string
  atividades: AtividadeNaSemana[]
  feriados: { data: string; nome: string }[]
  carregando: boolean
  podeGerenciar: boolean
  salvando: boolean
}>()

const emit = defineEmits<{
  anterior: []
  proxima: []
  hoje: []
  selecionarDia: [dia: string]
  editar: [atividade: AtividadeNaSemana]
  excluir: [atividade: AtividadeNaSemana]
  alterarStatus: [id: string, acao: AcaoStatusAtividade]
  gerenciarRecorrencia: [atividade: AtividadeNaSemana]
  encerrarRecorrencia: [atividade: AtividadeNaSemana]
}>()

const fimSemana = computed(() => props.dias.at(-1) ?? props.inicioSemana)
const periodo = computed(() => formatarPeriodo(props.inicioSemana, fimSemana.value))
const atividadesDoDia = computed(() =>
  props.atividades.filter((atividade) => chaveDaData(atividade.inicio) === props.selecionado),
)
const dataSelecionada = computed(() =>
  props.dias.find((dia) => chaveDaData(dia) === props.selecionado),
)
const feriadoSelecionado = computed(() =>
  props.feriados.find((feriado) => feriado.data === props.selecionado),
)
const hoje = chaveDaData(new Date())

function rotuloDia(data: Date, extenso = false) {
  return new Intl.DateTimeFormat('pt-BR', {
    weekday: extenso ? 'long' : 'short',
    ...(extenso ? { day: 'numeric', month: 'long' } : { day: 'numeric' }),
  })
    .format(data)
    .replace('.', '')
}

function quantidadeNoDia(data: Date) {
  const chave = chaveDaData(data)
  return props.atividades.filter((atividade) => chaveDaData(atividade.inicio) === chave).length
}

function numeroDia(data: Date) {
  return new Intl.DateTimeFormat('pt-BR', { day: 'numeric' }).format(data)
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
</script>

<template>
  <section class="week-panel" aria-labelledby="week-list-title">
    <div class="week-panel-heading">
      <div>
        <p class="section-kicker">AGENDA DA SEMANA</p>
        <h2 id="week-list-title">{{ periodo }}</h2>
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

    <div class="week-days" role="group" aria-label="Dias da semana">
      <button
        v-for="dia in dias"
        :key="chaveDaData(dia)"
        type="button"
        class="day-button"
        :class="{ selected: selecionado === chaveDaData(dia), today: chaveDaData(dia) === hoje }"
        :aria-pressed="selecionado === chaveDaData(dia)"
        @click="emit('selecionarDia', chaveDaData(dia))"
      >
        <span class="day-name">{{ rotuloDia(dia) }}</span>
        <span class="day-number">{{ numeroDia(dia) }}</span>
        <span class="day-count">{{ quantidadeNoDia(dia) || '·' }}</span>
      </button>
    </div>

    <div class="day-heading">
      <div>
        <h3>{{ dataSelecionada ? rotuloDia(dataSelecionada, true) : 'Atividades' }}</h3>
        <span v-if="feriadoSelecionado" class="day-holiday" :title="feriadoSelecionado.nome">
          {{ feriadoSelecionado.nome }}
        </span>
        <span class="activity-count">
          {{ atividadesDoDia.length }}
          {{ atividadesDoDia.length === 1 ? 'atividade' : 'atividades' }}
        </span>
      </div>
    </div>

    <div v-if="carregando" class="calendar-message" role="status">Carregando atividades…</div>
    <div v-else-if="atividadesDoDia.length === 0" class="calendar-empty">
      <span class="empty-mark" aria-hidden="true">＋</span>
      <p>Nenhuma atividade neste dia.</p>
      <small>Escolha outro dia ou crie uma nova atividade.</small>
    </div>
    <ul v-else class="activity-list">
      <li v-for="atividade in atividadesDoDia" :key="atividade.chave" class="activity-row">
        <div class="activity-time">
          <strong>{{ formatarHora(atividade.inicio) }}</strong>
          <span>{{ formatarHora(atividade.fim) }}</span>
        </div>
        <span class="activity-bar" :class="`status-${atividade.status}`"></span>
        <div class="activity-copy">
          <strong>{{ atividade.titulo }}</strong>
          <span v-if="atividade.descricao">{{ atividade.descricao }}</span>
        </div>
        <Tag
          :value="rotuloStatus[atividade.status]"
          :severity="corStatus(atividade.status)"
          rounded
        />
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
      </li>
    </ul>
  </section>
</template>

<style scoped>
.week-panel {
  border: 1px solid #e7ebf2;
  border-radius: 18px;
  background: #fff;
  box-shadow: 0 8px 28px rgb(25 41 80 / 4%);
}
.week-panel-heading,
.day-heading {
  display: flex;
  align-items: center;
  justify-content: space-between;
}
.week-panel-heading {
  padding: 24px 28px 20px;
}
.section-kicker {
  margin: 0 0 7px;
  color: #8190a8;
  font-size: 10px;
  font-weight: 700;
  letter-spacing: 0.11em;
}
.week-panel-heading h2,
.day-heading h3 {
  margin: 0;
  color: #1c2942;
  font-weight: 650;
  letter-spacing: -0.5px;
}
.week-panel-heading h2 {
  font-size: 20px;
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
.week-days {
  display: grid;
  grid-template-columns: repeat(7, minmax(0, 1fr));
  gap: 8px;
  padding: 0 28px 23px;
}
.day-button {
  display: grid;
  justify-items: center;
  gap: 7px;
  border: 1px solid transparent;
  border-radius: 12px;
  padding: 11px 7px 9px;
  background: #f7f8fc;
  color: #596880;
  cursor: pointer;
  transition:
    border-color 0.15s ease,
    background 0.15s ease;
}
.day-button:hover {
  border-color: #dce2f5;
}
.day-button.selected {
  border-color: #4e62d9;
  background: #4e62d9;
  color: #fff;
}
.day-button.today:not(.selected) {
  border-color: #c9d1ff;
}
.day-name {
  color: inherit;
  font-size: 11px;
  text-transform: capitalize;
}
.day-number {
  font-size: 17px;
  font-weight: 650;
}
.day-count {
  min-height: 13px;
  color: inherit;
  font-size: 10px;
  opacity: 0.72;
}
.day-heading {
  border-top: 1px solid #edf0f5;
  padding: 19px 28px 13px;
}
.day-heading h3 {
  font-size: 15px;
  text-transform: capitalize;
}
.day-heading .activity-count {
  display: block;
  margin-top: 4px;
  color: #909bb0;
  font-size: 11px;
}
.day-heading .day-holiday {
  display: inline-block;
  margin-top: 5px;
  border-radius: 5px;
  padding: 4px 7px;
  background: #fff5e5;
  color: #99600f;
  font-size: 11px;
  font-weight: 600;
}
.calendar-message,
.calendar-empty {
  padding: 32px 28px 38px;
  color: #79869c;
  text-align: center;
  font-size: 13px;
}
.calendar-empty p {
  margin: 8px 0 4px;
  color: #45536c;
  font-size: 14px;
  font-weight: 600;
}
.calendar-empty small {
  color: #8c98ac;
  font-size: 12px;
}
.empty-mark {
  display: inline-grid;
  place-items: center;
  width: 34px;
  height: 34px;
  border-radius: 50%;
  background: #edf0ff;
  color: #5368df;
  font-size: 19px;
}
.activity-list {
  display: grid;
  gap: 2px;
  margin: 0;
  padding: 0 16px 16px;
  list-style: none;
}
.activity-row {
  display: grid;
  grid-template-columns: 56px 3px minmax(0, 1fr) auto auto;
  align-items: center;
  gap: 14px;
  min-height: 66px;
  border-radius: 10px;
  padding: 8px 12px;
}
.activity-row:hover {
  background: #f8f9fc;
}
.activity-time {
  display: grid;
  gap: 3px;
  color: #8591a5;
  font-size: 10px;
}
.activity-time strong {
  color: #35435c;
  font-size: 12px;
}
.activity-bar {
  align-self: stretch;
  border-radius: 4px;
  background: #8793a8;
}
.activity-bar.status-2 {
  background: #6884e8;
}
.activity-bar.status-3 {
  background: #d8878b;
}
.activity-bar.status-4 {
  background: #66aa89;
}
.activity-copy {
  display: grid;
  gap: 4px;
  min-width: 0;
}
.activity-copy strong,
.activity-copy span {
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}
.activity-copy strong {
  color: #293750;
  font-size: 13px;
  font-weight: 610;
}
.activity-copy span {
  color: #8b97aa;
  font-size: 11px;
}
.activity-row :deep(.p-tag) {
  font-size: 10px;
}
@media (max-width: 640px) {
  .week-panel-heading {
    align-items: flex-start;
    gap: 10px;
    padding: 21px 18px 16px;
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
  .week-days {
    gap: 4px;
    padding: 0 12px 18px;
  }
  .day-button {
    gap: 6px;
    padding: 9px 2px 7px;
  }
  .day-name {
    font-size: 9px;
  }
  .day-number {
    font-size: 15px;
  }
  .day-heading {
    padding: 16px 18px 11px;
  }
  .activity-list {
    padding: 0 7px 9px;
  }
  .activity-row {
    grid-template-columns: 45px 3px minmax(0, 1fr) auto;
    gap: 9px;
    padding: 8px;
  }
  .activity-row :deep(.p-tag) {
    grid-column: 4;
    grid-row: 1;
    justify-self: end;
  }
  .activity-row :deep(.activity-actions) {
    grid-column: 4;
    grid-row: 2;
    justify-self: end;
  }
  .activity-copy {
    grid-row: span 2;
  }
}
</style>
