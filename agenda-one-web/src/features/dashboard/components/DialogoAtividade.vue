<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import Button from 'primevue/button'
import Checkbox from 'primevue/checkbox'
import DatePicker from 'primevue/datepicker'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import Message from 'primevue/message'
import Select from 'primevue/select'
import Textarea from 'primevue/textarea'
import type { Agenda, Atividade, SalvarAtividade, TipoRecorrencia } from '../types'

const props = defineProps<{
  visible: boolean
  agenda: Agenda | null
  atividade: Atividade | null
  horarioInicial: string | null
  inicioMinimo: string | null
  inicioMaximo: string | null
  salvando: boolean
  erro: string
}>()

const emit = defineEmits<{
  'update:visible': [visible: boolean]
  submit: [dados: SalvarAtividade]
}>()

const titulo = ref('')
const descricao = ref('')
const dataInicio = ref<Date | null>(null)
const dataFim = ref<Date | null>(null)
const permiteConflito = ref(false)
const antecedenciaNotificacao = ref<number | null>(null)
const recorrente = ref(false)
const tipoRecorrencia = ref<TipoRecorrencia>(2)
const dataFimRecorrencia = ref<Date | null>(null)
const tiposRecorrencia = [
  { label: 'Todos os dias', value: 1 },
  { label: 'Toda semana', value: 2 },
  { label: 'A cada duas semanas', value: 3 },
  { label: 'Todo mês', value: 4 },
]
const dialogVisible = computed({
  get: () => props.visible,
  set: (value: boolean) => emit('update:visible', value),
})
const inicioMinimoData = computed(() =>
  props.inicioMinimo ? new Date(props.inicioMinimo) : null,
)
const inicioMaximoData = computed(() =>
  props.inicioMaximo ? new Date(props.inicioMaximo) : null,
)
const inicioSerieErro = computed(() => {
  if (!props.atividade || !dataInicio.value) return ''
  if (inicioMinimoData.value && dataInicio.value < inicioMinimoData.value) {
    return 'A data de início da ocorrência deve ser igual ou posterior ao início da série.'
  }
  if (inicioMaximoData.value && dataInicio.value > inicioMaximoData.value) {
    return 'A data de início da ocorrência deve ser igual ou anterior ao fim da recorrência.'
  }
  return ''
})
const duracaoErro = computed(() => {
  if (!props.agenda || !dataInicio.value || !dataFim.value) return ''
  const inicio = dataInicio.value.getTime()
  const fim = dataFim.value.getTime()
  if (fim <= inicio) return 'A data de fim precisa ser posterior à de início.'

  const duracaoMinutos = (fim - inicio) / 60_000
  const duracaoMinima = props.agenda.duracaoMinimaAtividade
    ? minutosDaDuracao(props.agenda.duracaoMinimaAtividade)
    : null
  const duracaoMaxima = props.agenda.duracaoMaximaAtividade
    ? minutosDaDuracao(props.agenda.duracaoMaximaAtividade)
    : null
  if (
    (duracaoMinima !== null && duracaoMinutos < duracaoMinima) ||
    (duracaoMaxima !== null && duracaoMinutos > duracaoMaxima)
  ) {
    if (duracaoMinima !== null && duracaoMaxima !== null) {
      return `A duração precisa ficar entre ${duracaoMinima} e ${duracaoMaxima} minutos.`
    }
    if (duracaoMinima !== null) return `A duração mínima é de ${duracaoMinima} minutos.`
    if (duracaoMaxima !== null) return `A duração máxima é de ${duracaoMaxima} minutos.`
  }
  return ''
})
const formularioValido = computed(
  () =>
    Boolean(props.agenda) &&
    titulo.value.trim().length > 0 &&
    Boolean(dataInicio.value) &&
    Boolean(dataFim.value) &&
    !duracaoErro.value &&
    !inicioSerieErro.value &&
    (!recorrente.value || Boolean(dataFimRecorrencia.value && dataInicio.value)) &&
    (!recorrente.value ||
      !dataInicio.value ||
      !dataFimRecorrencia.value ||
      compararData(dataFimRecorrencia.value!, dataInicio.value) >= 0) &&
    (Boolean(props.atividade) || (dataInicio.value?.getTime() ?? 0) > Date.now()),
)

watch(
  () => props.visible,
  (visible) => {
    if (visible) {
      titulo.value = props.atividade?.titulo ?? ''
      descricao.value = props.atividade?.descricao ?? ''
      dataInicio.value = props.atividade
        ? new Date(props.atividade.dataInicio)
        : props.horarioInicial
          ? new Date(props.horarioInicial)
          : null
      dataFim.value = props.atividade ? new Date(props.atividade.dataFim) : null
      if (!props.atividade && dataInicio.value && props.agenda) {
        const fim = new Date(dataInicio.value)
        const duracaoMinima = props.agenda.duracaoMinimaAtividade
          ? minutosDaDuracao(props.agenda.duracaoMinimaAtividade)
          : null
        const duracaoMaxima = props.agenda.duracaoMaximaAtividade
          ? minutosDaDuracao(props.agenda.duracaoMaximaAtividade)
          : null
        const duracaoInicial = duracaoMinima ?? 30
        fim.setMinutes(
          fim.getMinutes() +
            (duracaoMaxima === null ? duracaoInicial : Math.min(duracaoInicial, duracaoMaxima)),
        )
        dataFim.value = fim
      }
      permiteConflito.value = props.atividade?.permiteConflito ?? false
      antecedenciaNotificacao.value = props.atividade?.antecedenciaNotificacaoMinutos ?? null
      recorrente.value = false
      tipoRecorrencia.value = 2
      dataFimRecorrencia.value = dataInicio.value
        ? dataFimInicial(dataInicio.value)
        : new Date(Date.now() + 30 * 24 * 60 * 60 * 1000)
    }
  },
)

watch(dataInicio, (inicio) => {
  if (
    recorrente.value &&
    inicio &&
    dataFimRecorrencia.value &&
    compararData(dataFimRecorrencia.value, inicio) < 0
  ) {
    dataFimRecorrencia.value = dataFimInicial(inicio)
  }
})

function enviar() {
  if (!props.agenda || !formularioValido.value) return
  if (!dataInicio.value || !dataFim.value) return
  const dataFimRecorrenciaLocal = dataFimRecorrencia.value
    ? fimDoDia(dataFimRecorrencia.value)
    : null
  emit('submit', {
    agendaId: props.agenda.id,
    titulo: titulo.value.trim(),
    descricao: descricao.value.trim() || null,
    dataInicio: dataInicio.value.toISOString(),
    dataFim: dataFim.value.toISOString(),
    permiteConflito: permiteConflito.value,
    antecedenciaNotificacaoMinutos: antecedenciaNotificacao.value,
    recorrencia:
      recorrente.value && dataFimRecorrenciaLocal
        ? { tipoRecorrencia: tipoRecorrencia.value, dataFim: dataFimRecorrenciaLocal.toISOString() }
        : null,
  })
}

function dataFimInicial(inicio: Date) {
  const fim = new Date(inicio)
  fim.setMonth(fim.getMonth() + 1)
  return fim
}

function compararData(primeira: Date, segunda: Date) {
  const primeiraDia = new Date(primeira.getFullYear(), primeira.getMonth(), primeira.getDate())
  const segundaDia = new Date(segunda.getFullYear(), segunda.getMonth(), segunda.getDate())
  return primeiraDia.getTime() - segundaDia.getTime()
}

function dataMinimaRecorrencia() {
  if (!dataInicio.value) return undefined
  return new Date(
    dataInicio.value.getFullYear(),
    dataInicio.value.getMonth(),
    dataInicio.value.getDate(),
  )
}

function fimDoDia(data: Date) {
  const fim = new Date(data)
  fim.setHours(23, 59, 59, 999)
  return fim
}

function minutosDaDuracao(duracao: string) {
  const correspondencia = /^(?:(\d+)\.)?(\d{1,2}):(\d{2}):(\d{2})/.exec(duracao)
  if (!correspondencia) return 0
  const dias = Number(correspondencia[1] ?? 0)
  const horas = Number(correspondencia[2])
  const minutos = Number(correspondencia[3])
  return dias * 24 * 60 + horas * 60 + minutos
}
</script>

<template>
  <Dialog
    v-model:visible="dialogVisible"
    modal
    :header="atividade ? 'Editar atividade' : 'Nova atividade'"
    :style="{ width: 'min(540px, 95vw)' }"
    :breakpoints="{ '640px': '95vw' }"
  >
    <template v-if="agenda">
      <p class="dialog-intro">
        {{ atividade ? 'Edite' : 'Adicione' }} uma atividade em <strong>{{ agenda.titulo }}</strong
        >.
      </p>
      <Message v-if="erro" severity="error" :closable="false" class="form-message">
        {{ erro }}
      </Message>

      <form class="dialog-form" @submit.prevent="enviar">
        <div class="form-field">
          <label for="atividade-titulo">Título</label>
          <InputText
            id="atividade-titulo"
            v-model="titulo"
            maxlength="150"
            placeholder="Ex.: Revisão semanal"
            required
            fluid
          />
        </div>
        <div class="form-field">
          <label for="atividade-descricao">Descrição <span>Opcional</span></label>
          <Textarea
            id="atividade-descricao"
            v-model="descricao"
            rows="2"
            maxlength="1000"
            placeholder="Inclua detalhes que ajudem você"
            fluid
          />
        </div>
        <div class="date-fields">
          <div class="form-field">
            <label for="atividade-inicio">Início</label>
            <DatePicker
              v-model="dataInicio"
              input-id="atividade-inicio"
              date-format="dd/mm/yy"
              show-time
              hour-format="24"
              show-icon
              icon-display="input"
              placeholder="dd/mm/aaaa hh:mm"
              :manual-input="true"
              :min-date="inicioMinimoData ?? undefined"
              :max-date="inicioMaximoData ?? undefined"
              fluid
            />
          </div>
          <div class="form-field">
            <label for="atividade-fim">Fim</label>
            <DatePicker
              v-model="dataFim"
              input-id="atividade-fim"
              date-format="dd/mm/yy"
              show-time
              hour-format="24"
              show-icon
              icon-display="input"
              placeholder="dd/mm/aaaa hh:mm"
              :manual-input="true"
              :min-date="dataInicio ?? undefined"
              fluid
            />
          </div>
        </div>
        <small v-if="duracaoErro" class="field-error">{{ duracaoErro }}</small>
        <small v-else-if="inicioSerieErro" class="field-error">{{ inicioSerieErro }}</small>
        <small
          v-else-if="!atividade && dataInicio && dataInicio.getTime() <= Date.now()"
          class="field-error"
        >
          O início precisa estar no futuro.
        </small>
        <div class="form-field">
          <label for="atividade-lembrete">Lembrete <span>Opcional</span></label>
          <InputNumber
            input-id="atividade-lembrete"
            v-model="antecedenciaNotificacao"
            suffix=" min antes"
            :min="0"
            :max-fraction-digits="0"
            placeholder="Sem lembrete"
            fluid
          />
        </div>
        <label class="check-row" for="atividade-conflito">
          <Checkbox input-id="atividade-conflito" v-model="permiteConflito" binary />
          <span>Permitir conflito de horário nesta atividade</span>
        </label>
        <label v-if="!atividade" class="check-row" for="atividade-recorrente">
          <Checkbox input-id="atividade-recorrente" v-model="recorrente" binary />
          <span>Repetir esta atividade</span>
        </label>
        <section v-if="!atividade && recorrente" class="recurrence-fields" aria-label="Recorrência">
          <div class="form-field">
            <label for="atividade-frequencia">Frequência</label>
            <Select
              id="atividade-frequencia"
              v-model="tipoRecorrencia"
              :options="tiposRecorrencia"
              option-label="label"
              option-value="value"
              fluid
            />
          </div>
          <div class="form-field">
            <label for="atividade-fim-recorrencia">Repetir até</label>
            <DatePicker
              v-model="dataFimRecorrencia"
              input-id="atividade-fim-recorrencia"
              date-format="dd/mm/yy"
              show-icon
              icon-display="input"
              placeholder="dd/mm/aaaa"
              :manual-input="true"
              :min-date="dataMinimaRecorrencia()"
              fluid
            />
          </div>
          <small class="recurrence-note">A última data escolhida é inclusiva.</small>
          <small v-if="!agenda.permiteFeriados" class="recurrence-note">
            Ocorrências em feriados nacionais serão ignoradas nesta agenda.
          </small>
        </section>
        <div class="dialog-actions">
          <Button
            type="button"
            label="Cancelar"
            severity="secondary"
            text
            @click="dialogVisible = false"
          />
          <Button
            type="submit"
            :label="atividade ? 'Salvar alterações' : 'Criar atividade'"
            :loading="salvando"
            :disabled="!formularioValido"
          />
        </div>
      </form>
    </template>
  </Dialog>
</template>

<style scoped>
.dialog-intro {
  margin: -5px 0 20px;
  color: #72809a;
  font-size: 13px;
  line-height: 1.5;
}
.dialog-intro strong {
  color: #35435c;
}
.dialog-form,
.form-field {
  display: grid;
  gap: 8px;
}
.dialog-form {
  gap: 17px;
}
.form-field label {
  color: #2b3851;
  font-size: 12px;
  font-weight: 620;
}
.form-field label span {
  color: #97a2b4;
  font-weight: 450;
}
.date-fields {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 12px;
}
.recurrence-fields {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 12px;
  padding: 14px;
  border: 1px solid #e2e8f1;
  border-radius: 10px;
  background: #f7f9fc;
}
.recurrence-note {
  grid-column: 1 / -1;
  color: #72809a;
  font-size: 11px;
}
.date-fields :deep(.p-datepicker),
.recurrence-fields :deep(.p-datepicker) {
  width: 100%;
}
.date-fields :deep(.p-inputtext),
.recurrence-fields :deep(.p-inputtext) {
  min-height: 42px;
  border: 1px solid #dce3ed;
  border-radius: 8px;
  padding: 0 10px;
  color: #27334d;
  font: inherit;
  font-size: 12px;
}
.date-fields :deep(.p-inputtext:focus),
.recurrence-fields :deep(.p-inputtext:focus) {
  border-color: #6478e4;
  outline: 3px solid rgb(100 120 228 / 12%);
}
.field-error {
  color: #b94252;
  font-size: 11px;
}
.check-row {
  display: flex;
  align-items: center;
  gap: 10px;
  color: #52617a;
  font-size: 12px;
  cursor: pointer;
}
.dialog-actions {
  display: flex;
  justify-content: flex-end;
  gap: 9px;
  margin-top: 4px;
}
@media (max-width: 480px) {
  .date-fields {
    grid-template-columns: 1fr;
  }
  .recurrence-fields {
    grid-template-columns: 1fr;
  }
}
</style>
