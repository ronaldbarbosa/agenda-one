<script setup lang="ts">
import { computed } from 'vue'
import Button from 'primevue/button'
import Dialog from 'primevue/dialog'
import Message from 'primevue/message'

const props = defineProps<{
  visible: boolean
  titulo: string
  salvando: boolean
  erro: string
}>()

const emit = defineEmits<{
  'update:visible': [visible: boolean]
  confirmar: []
}>()

const dialogVisible = computed({
  get: () => props.visible,
  set: (value: boolean) => emit('update:visible', value),
})
</script>

<template>
  <Dialog
    v-model:visible="dialogVisible"
    modal
    header="Excluir agenda"
    :style="{ width: 'min(440px, 95vw)' }"
    :breakpoints="{ '640px': '95vw' }"
  >
    <p class="delete-copy">
      A agenda <strong>{{ titulo }}</strong>, suas atividades e séries recorrentes serão excluídas.
      Essa ação não pode ser desfeita.
    </p>
    <Message v-if="erro" severity="error" :closable="false">{{ erro }}</Message>
    <div class="dialog-actions">
      <Button
        type="button"
        label="Manter agenda"
        severity="secondary"
        text
        :disabled="salvando"
        @click="dialogVisible = false"
      />
      <Button
        type="button"
        label="Excluir agenda"
        severity="danger"
        :loading="salvando"
        @click="emit('confirmar')"
      />
    </div>
  </Dialog>
</template>

<style scoped>
.delete-copy {
  margin: 0 0 20px;
  color: #66738a;
  font-size: 13px;
  line-height: 1.6;
}
.delete-copy strong {
  color: #2b3851;
}
.dialog-actions {
  display: flex;
  justify-content: flex-end;
  gap: 8px;
  margin-top: 20px;
}
</style>
