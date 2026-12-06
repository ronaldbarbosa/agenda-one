<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import Button from 'primevue/button'
import Checkbox from 'primevue/checkbox'
import Dialog from 'primevue/dialog'
import InputNumber from 'primevue/inputnumber'
import InputText from 'primevue/inputtext'
import Message from 'primevue/message'
import Textarea from 'primevue/textarea'
import type { Agenda, CriarAgenda } from '../types'

const props = defineProps<{
  visible: boolean
  salvando: boolean
  erro: string
  agenda?: Agenda | null
}>()

const emit = defineEmits<{
  'update:visible': [visible: boolean]
  submit: [dados: CriarAgenda]
}>()

const titulo = ref('')
const descricao = ref('')
const duracaoMinima = ref<number | null>(null)
const duracaoMaxima = ref<number | null>(null)
const permiteFeriados = ref(false)
const notificarCompartilhados = ref(false)
const dialogVisible = computed({
  get: () => props.visible,
  set: (value: boolean) => emit('update:visible', value),
})
const duracoesValidas = computed(() => {
  const minima = duracaoMinima.value
  const maxima = duracaoMaxima.value
  return (
    (minima === null || minima > 0) &&
    (maxima === null || maxima > 0) &&
    (minima === null || maxima === null || maxima >= minima)
  )
})
const duracaoErro = computed(() =>
  duracaoMinima.value !== null &&
  duracaoMaxima.value !== null &&
  duracaoMaxima.value < duracaoMinima.value
    ? 'A duração máxima deve ser igual ou maior que a mínima.'
    : '',
)
const formularioValido = computed(() => titulo.value.trim().length > 0 && duracoesValidas.value)

watch(
  [() => props.visible, () => props.agenda],
  ([visible, agenda]) => {
    if (!visible) return
    titulo.value = agenda?.titulo ?? ''
    descricao.value = agenda?.descricao ?? ''
    duracaoMinima.value = agenda?.duracaoMinimaAtividade
      ? deTimeSpanParaMinutos(agenda.duracaoMinimaAtividade)
      : null
    duracaoMaxima.value = agenda?.duracaoMaximaAtividade
      ? deTimeSpanParaMinutos(agenda.duracaoMaximaAtividade)
      : null
    permiteFeriados.value = agenda?.permiteFeriados ?? false
    notificarCompartilhados.value = agenda?.notificarCompartilhados ?? false
  },
)

function enviar() {
  if (!formularioValido.value) return

  emit('submit', {
    titulo: titulo.value.trim(),
    descricao: descricao.value.trim() || null,
    permiteFeriados: permiteFeriados.value,
    notificarCompartilhados: notificarCompartilhados.value,
    duracaoMinimaAtividade: duracaoMinima.value === null ? null : paraTimeSpan(duracaoMinima.value),
    duracaoMaximaAtividade: duracaoMaxima.value === null ? null : paraTimeSpan(duracaoMaxima.value),
  })
}

function paraTimeSpan(minutos: number) {
  const horas = Math.floor(minutos / 60)
  const minutosRestantes = minutos % 60
  return `${String(horas).padStart(2, '0')}:${String(minutosRestantes).padStart(2, '0')}:00`
}

function deTimeSpanParaMinutos(valor: string) {
  const [diasTexto, horario] = valor.split('.')
  const partes = (horario ?? diasTexto ?? '00:00:00').split(':').map(Number)
  const dias = horario ? Number(diasTexto) : 0
  return dias * 1440 + (partes[0] ?? 0) * 60 + (partes[1] ?? 0)
}
</script>

<template>
  <Dialog
    v-model:visible="dialogVisible"
    modal
    :header="agenda ? 'Editar agenda' : 'Criar agenda'"
    :style="{ width: 'min(520px, 95vw)' }"
    :breakpoints="{ '640px': '95vw' }"
  >
    <p class="dialog-intro">Defina como as atividades desta agenda podem ser organizadas.</p>
    <Message v-if="erro" severity="error" :closable="false" class="form-message">
      {{ erro }}
    </Message>

    <form class="dialog-form" @submit.prevent="enviar">
      <div class="form-field">
        <label for="agenda-titulo">Nome da agenda</label>
        <InputText
          id="agenda-titulo"
          v-model="titulo"
          maxlength="150"
          placeholder="Ex.: Pessoal"
          required
          fluid
        />
      </div>
      <div class="form-field">
        <label for="agenda-descricao">Descrição <span>Opcional</span></label>
        <Textarea
          id="agenda-descricao"
          v-model="descricao"
          rows="3"
          maxlength="1000"
          placeholder="Para que você usa esta agenda?"
          fluid
        />
      </div>
      <fieldset class="duration-fieldset">
        <legend>Duração das atividades</legend>
        <div class="duration-fields">
          <div class="form-field">
            <label for="duracao-minima">Mínima</label>
            <InputNumber
              input-id="duracao-minima"
              v-model="duracaoMinima"
              suffix=" min"
              :min="1"
              :max-fraction-digits="0"
              placeholder="Sem limite"
              fluid
            />
          </div>
          <div class="form-field">
            <label for="duracao-maxima">Máxima</label>
            <InputNumber
              input-id="duracao-maxima"
              v-model="duracaoMaxima"
              suffix=" min"
              :min="1"
              :max-fraction-digits="0"
              placeholder="Sem limite"
              fluid
            />
          </div>
        </div>
        <small v-if="duracaoErro" class="field-error">
          {{ duracaoErro }}
        </small>
      </fieldset>
      <small class="duration-hint">
        Deixe os campos vazios para não limitar a duração. Você pode informar apenas um dos limites.
      </small>
      <label class="check-row" for="permite-feriados">
        <Checkbox input-id="permite-feriados" v-model="permiteFeriados" binary />
        <span>Permitir atividades em feriados nacionais</span>
      </label>
      <label class="check-row" for="agenda-notificar-compartilhados">
        <Checkbox input-id="agenda-notificar-compartilhados" v-model="notificarCompartilhados" binary />
        <span>Enviar lembretes também para pessoas com acesso à agenda</span>
      </label>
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
          :label="agenda ? 'Salvar alterações' : 'Criar agenda'"
          :loading="salvando"
          :disabled="!formularioValido"
        />
      </div>
    </form>
  </Dialog>
</template>

<style scoped>
.dialog-intro {
  margin: -5px 0 20px;
  color: #72809a;
  font-size: 13px;
  line-height: 1.5;
}
.dialog-form,
.form-field {
  display: grid;
  gap: 8px;
}
.dialog-form {
  gap: 18px;
}
.form-field label,
.duration-fieldset legend {
  color: #2b3851;
  font-size: 12px;
  font-weight: 620;
}
.form-field label span {
  color: #97a2b4;
  font-weight: 450;
}
.duration-fieldset {
  display: grid;
  gap: 11px;
  margin: 0;
  border: 0;
  padding: 0;
}
.duration-fieldset legend {
  margin-bottom: 9px;
  padding: 0;
}
.duration-fields {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 12px;
}
.field-error {
  color: #b94252;
  font-size: 11px;
}
.duration-hint {
  margin-top: -12px;
  color: #72809a;
  font-size: 11px;
  line-height: 1.45;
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
@media (max-width: 450px) {
  .duration-fields {
    grid-template-columns: 1fr;
  }
}
</style>
