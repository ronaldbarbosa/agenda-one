<script setup lang="ts">
import { computed } from 'vue'
import Button from 'primevue/button'
import Dialog from 'primevue/dialog'

const props = defineProps<{
  visible: boolean
  titulo: string
  acao: 'editar' | 'excluir'
}>()

const emit = defineEmits<{
  'update:visible': [visible: boolean]
  selecionar: [escopo: 'serie' | 'ocorrencia']
}>()

const dialogVisible = computed({
  get: () => props.visible,
  set: (value: boolean) => emit('update:visible', value),
})
const verbo = computed(() => (props.acao === 'editar' ? 'editar' : 'excluir'))
</script>

<template>
  <Dialog
    v-model:visible="dialogVisible"
    modal
    header="Atividade recorrente"
    :style="{ width: 'min(440px, 95vw)' }"
    :breakpoints="{ '640px': '95vw' }"
  >
    <p class="scope-copy">
      {{ verbo === 'editar' ? 'Onde deseja aplicar a edição de' : 'O que deseja excluir de' }}
      <strong>{{ titulo }}</strong
      >?
    </p>
    <p v-if="acao === 'editar'" class="scope-note">
      Editar a série inteira aplica as alterações a todas as ocorrências e remove os ajustes ou as
      exclusões individuais existentes.
    </p>
    <div class="scope-actions">
      <Button
        type="button"
        :label="`${acao === 'editar' ? 'Editar' : 'Excluir'} somente esta ocorrência`"
        severity="secondary"
        outlined
        @click="emit('selecionar', 'ocorrencia')"
      />
      <Button
        type="button"
        :label="`${acao === 'editar' ? 'Editar' : 'Excluir'} a série inteira`"
        @click="emit('selecionar', 'serie')"
      />
    </div>
  </Dialog>
</template>

<style scoped>
.scope-copy {
  margin: 0 0 20px;
  color: #66738a;
  font-size: 13px;
  line-height: 1.6;
}
.scope-copy strong {
  color: #2b3851;
}
.scope-actions {
  display: grid;
  gap: 9px;
}
.scope-note {
  margin: -8px 0 18px;
  color: #8b97aa;
  font-size: 11px;
  line-height: 1.5;
}
.scope-actions :deep(.p-button) {
  justify-content: center;
}
</style>
