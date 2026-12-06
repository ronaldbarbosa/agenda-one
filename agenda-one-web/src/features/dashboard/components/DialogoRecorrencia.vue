<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import Button from 'primevue/button'
import DatePicker from 'primevue/datepicker'
import Dialog from 'primevue/dialog'
import Message from 'primevue/message'
import Select from 'primevue/select'
import type { Recorrencia, TipoRecorrencia } from '../types'

const props = defineProps<{
  visible: boolean
  recorrencia: Recorrencia | null
  tituloAtividade: string
  salvando: boolean
  erro: string
}>()

const emit = defineEmits<{
  'update:visible': [visible: boolean]
  submit: [dados: Pick<Recorrencia, 'tipoRecorrencia' | 'dataFim'>]
}>()

const tipoRecorrencia = ref<TipoRecorrencia>(2)
const dataFim = ref<Date | null>(null)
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
const formularioValido = computed(() => Boolean(props.recorrencia && dataFim.value))

watch(
  () => [props.visible, props.recorrencia] as const,
  ([visible, recorrencia]) => {
    if (!visible || !recorrencia) return
    tipoRecorrencia.value = recorrencia.tipoRecorrencia
    dataFim.value = new Date(recorrencia.dataFim)
  },
  { immediate: true },
)

function salvar() {
  if (!formularioValido.value || !dataFim.value) return
  const fim = new Date(dataFim.value)
  fim.setHours(23, 59, 59, 999)
  emit('submit', { tipoRecorrencia: tipoRecorrencia.value, dataFim: fim.toISOString() })
}
</script>

<template>
  <Dialog
    v-model:visible="dialogVisible"
    modal
    header="Editar recorrência"
    :style="{ width: 'min(480px, 95vw)' }"
    :breakpoints="{ '640px': '95vw' }"
  >
    <p class="dialog-intro">Altere a frequência ou a data final de {{ tituloAtividade }}.</p>
    <Message v-if="erro" severity="error" :closable="false">{{ erro }}</Message>
    <form class="dialog-form" @submit.prevent="salvar">
      <div class="form-field">
        <label for="recorrencia-frequencia">Frequência</label>
        <Select
          id="recorrencia-frequencia"
          v-model="tipoRecorrencia"
          :options="tiposRecorrencia"
          option-label="label"
          option-value="value"
          fluid
        />
      </div>
      <div class="form-field">
        <label for="recorrencia-data-fim">Repetir até</label>
        <DatePicker
          v-model="dataFim"
          input-id="recorrencia-data-fim"
          date-format="dd/mm/yy"
          show-icon
          icon-display="input"
          placeholder="dd/mm/aaaa"
          :manual-input="true"
          fluid
        />
        <small>A última data escolhida é inclusiva.</small>
      </div>
      <div class="dialog-actions">
        <Button
          type="button"
          label="Cancelar"
          severity="secondary"
          text
          @click="dialogVisible = false"
        />
        <Button type="submit" label="Salvar série" :loading="salvando" :disabled="!formularioValido" />
      </div>
    </form>
  </Dialog>
</template>

<style scoped>
.dialog-intro {
  margin: -5px 0 18px;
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
  gap: 17px;
}
.form-field label {
  color: #2b3851;
  font-size: 12px;
  font-weight: 620;
}
.form-field small {
  color: #7d899d;
  font-size: 11px;
}
.dialog-actions {
  display: flex;
  justify-content: flex-end;
  gap: 9px;
}
</style>
