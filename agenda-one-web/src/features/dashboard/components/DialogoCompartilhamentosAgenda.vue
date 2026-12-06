<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import Button from 'primevue/button'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import Message from 'primevue/message'
import type { Agenda, AgendaCompartilhamento } from '../types'

const props = defineProps<{
  visible: boolean
  agenda: Agenda | null
  compartilhamentos: AgendaCompartilhamento[]
  salvando: boolean
  erro: string
  sucesso: string
}>()

const emit = defineEmits<{
  'update:visible': [visible: boolean]
  compartilhar: [email: string]
  revogar: [email: string]
}>()

const email = ref('')
const dialogVisible = computed({
  get: () => props.visible,
  set: (value: boolean) => emit('update:visible', value),
})
const compartilhamentosOrdenados = computed(() =>
  [...props.compartilhamentos].sort((a, b) => Number(b.ativo) - Number(a.ativo)),
)

watch(
  () => props.visible,
  (visible) => {
    if (visible) email.value = ''
  },
)

function compartilhar() {
  const valor = email.value.trim()
  if (valor) emit('compartilhar', valor)
}
</script>

<template>
  <Dialog
    v-model:visible="dialogVisible"
    modal
    :header="agenda ? `Compartilhamentos · ${agenda.titulo}` : 'Compartilhamentos'"
    :style="{ width: 'min(540px, 95vw)' }"
    :breakpoints="{ '640px': '95vw' }"
  >
    <p class="dialog-intro">
      Pessoas com acesso podem consultar esta agenda e suas atividades, sem fazer alterações.
    </p>
    <Message v-if="erro" severity="error" :closable="false">{{ erro }}</Message>
    <Message v-if="sucesso" severity="success" :closable="false">{{ sucesso }}</Message>

    <form class="share-form" @submit.prevent="compartilhar">
      <div class="form-field">
        <label for="compartilhamento-email">Compartilhar com</label>
        <InputText
          id="compartilhamento-email"
          v-model="email"
          type="email"
          maxlength="256"
          placeholder="pessoa@exemplo.com"
          required
          fluid
        />
      </div>
      <Button type="submit" label="Conceder acesso" :loading="salvando" :disabled="!email.trim()" />
    </form>

    <section class="people-section" aria-labelledby="sharing-list-title">
      <div class="list-heading">
        <h2 id="sharing-list-title">Acessos concedidos</h2>
        <span>{{ compartilhamentosOrdenados.filter((item) => item.ativo).length }}</span>
      </div>
      <p v-if="compartilhamentos.length === 0" class="empty-list">
        Esta agenda ainda não foi compartilhada.
      </p>
      <ul v-else class="sharing-list">
        <li v-for="item in compartilhamentosOrdenados" :key="item.id">
          <div class="person-info">
            <span>{{ item.email }}</span>
            <small :class="{ inactive: !item.ativo }">
              {{ item.ativo ? 'Acesso ativo · somente leitura' : 'Acesso revogado' }}
            </small>
          </div>
          <Button
            v-if="item.ativo"
            label="Revogar"
            severity="danger"
            text
            size="small"
            :disabled="salvando"
            @click="emit('revogar', item.email)"
          />
          <Button
            v-else
            label="Reativar"
            severity="secondary"
            text
            size="small"
            :disabled="salvando"
            @click="emit('compartilhar', item.email)"
          />
        </li>
      </ul>
    </section>
  </Dialog>
</template>

<style scoped>
.dialog-intro {
  margin: -5px 0 18px;
  color: #72809a;
  font-size: 13px;
  line-height: 1.5;
}
.share-form {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: end;
  gap: 10px;
  border-bottom: 1px solid #edf0f5;
  padding-bottom: 20px;
}
.form-field {
  display: grid;
  gap: 7px;
}
.form-field label {
  color: #2b3851;
  font-size: 12px;
  font-weight: 620;
}
.people-section {
  display: grid;
  gap: 11px;
  padding-top: 17px;
}
.list-heading {
  display: flex;
  align-items: center;
  justify-content: space-between;
}
.list-heading h2 {
  margin: 0;
  color: #2b3851;
  font-size: 13px;
  font-weight: 650;
}
.list-heading span {
  color: #7d899d;
  font-size: 12px;
}
.empty-list {
  margin: 0;
  color: #7d899d;
  font-size: 12px;
}
.sharing-list {
  display: grid;
  gap: 4px;
  max-height: 250px;
  margin: 0;
  overflow: auto;
  padding: 0;
  list-style: none;
}
.sharing-list li {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  border-radius: 8px;
  padding: 9px 5px 9px 10px;
}
.sharing-list li:hover {
  background: #f7f8fb;
}
.person-info {
  display: grid;
  gap: 3px;
  min-width: 0;
  color: #46546d;
  font-size: 12px;
  overflow-wrap: anywhere;
}
.person-info small {
  color: #588a70;
  font-size: 10px;
}
.person-info small.inactive {
  color: #8a94a5;
}
@media (max-width: 480px) {
  .share-form {
    grid-template-columns: 1fr;
  }
  .share-form > :deep(.p-button) {
    justify-self: end;
  }
}
</style>
