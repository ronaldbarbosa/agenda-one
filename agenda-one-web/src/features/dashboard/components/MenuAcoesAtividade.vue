<script setup lang="ts">
import { onBeforeUnmount, onMounted, ref } from 'vue'
import type { AcaoStatusAtividade } from '../types'
import type { AtividadeNaSemana } from '../utils'

const props = defineProps<{
  atividade: AtividadeNaSemana
  disabled?: boolean
}>()

const emit = defineEmits<{
  editar: [atividade: AtividadeNaSemana]
  excluir: [atividade: AtividadeNaSemana]
  alterarStatus: [id: string, acao: AcaoStatusAtividade]
  gerenciarRecorrencia: [atividade: AtividadeNaSemana]
  encerrarRecorrencia: [atividade: AtividadeNaSemana]
}>()

const menu = ref<HTMLDetailsElement | null>(null)

function fecharMenu() {
  menu.value?.removeAttribute('open')
}

function aoClicarFora(evento: Event) {
  const elemento = menu.value
  if (!elemento?.open) return
  if (evento.target instanceof Node && elemento.contains(evento.target)) return
  fecharMenu()
}

function aoPressionarTecla(evento: KeyboardEvent) {
  if (evento.key === 'Escape' && menu.value?.open) {
    fecharMenu()
  }
}

onMounted(() => {
  document.addEventListener('click', aoClicarFora, true)
  document.addEventListener('keydown', aoPressionarTecla)
})

onBeforeUnmount(() => {
  document.removeEventListener('click', aoClicarFora, true)
  document.removeEventListener('keydown', aoPressionarTecla)
})

function executar(
  acao: 'editar' | 'excluir' | 'recorrencia' | 'encerrar-recorrencia' | AcaoStatusAtividade,
) {
  menu.value?.removeAttribute('open')
  if (acao === 'editar') emit('editar', props.atividade)
  else if (acao === 'excluir') emit('excluir', props.atividade)
  else if (acao === 'recorrencia') emit('gerenciarRecorrencia', props.atividade)
  else if (acao === 'encerrar-recorrencia') emit('encerrarRecorrencia', props.atividade)
  else emit('alterarStatus', props.atividade.id, acao)
}
</script>

<template>
  <details ref="menu" class="activity-actions" @click.stop>
    <summary
      :aria-label="`Opções de ${atividade.titulo}`"
      :aria-disabled="disabled"
      :tabindex="disabled ? -1 : 0"
    >
      ⋮
    </summary>
    <div class="activity-actions-popover">
      <button type="button" :disabled="disabled" @click="executar('editar')">Editar</button>
      <button
        v-if="atividade.status === 1"
        type="button"
        :disabled="disabled"
        @click="executar('confirmacao')"
      >
        {{ atividade.recorrente ? 'Confirmar série' : 'Confirmar' }}
      </button>
      <button
        v-if="atividade.status === 2"
        type="button"
        :disabled="disabled"
        @click="executar('conclusao')"
      >
        {{ atividade.recorrente ? 'Concluir série' : 'Concluir' }}
      </button>
      <button
        v-if="atividade.status === 1 || atividade.status === 2"
        type="button"
        :disabled="disabled"
        @click="executar('cancelamento')"
      >
        {{ atividade.recorrente ? 'Cancelar série' : 'Cancelar atividade' }}
      </button>
      <span class="menu-divider" aria-hidden="true"></span>
      <button
        v-if="atividade.recorrente"
        type="button"
        :disabled="disabled"
        @click="executar('recorrencia')"
      >
        Editar recorrência
      </button>
      <button
        v-if="atividade.recorrente"
        type="button"
        :disabled="disabled"
        @click="executar('encerrar-recorrencia')"
      >
        Encerrar série
      </button>
      <span v-if="atividade.recorrente" class="menu-divider" aria-hidden="true"></span>
      <button class="delete-action" type="button" :disabled="disabled" @click="executar('excluir')">
        Excluir
      </button>
    </div>
  </details>
</template>

<style scoped>
.activity-actions {
  position: relative;
  flex: 0 0 auto;
  color: #64718a;
  pointer-events: auto;
}
.activity-actions summary {
  display: grid;
  place-items: center;
  width: 26px;
  height: 26px;
  border-radius: 6px;
  color: inherit;
  font-size: 20px;
  line-height: 1;
  list-style: none;
  cursor: pointer;
}
.activity-actions summary::-webkit-details-marker {
  display: none;
}
.activity-actions summary:hover,
.activity-actions[open] summary {
  background: #edf0ff;
  color: #4358ce;
}
.activity-actions summary[aria-disabled='true'] {
  opacity: 0.45;
  pointer-events: none;
}
.activity-actions-popover {
  position: absolute;
  z-index: 20;
  top: calc(100% + 3px);
  right: 0;
  display: grid;
  min-width: 160px;
  border: 1px solid #e4e8f0;
  border-radius: 9px;
  padding: 5px;
  background: #fff;
  box-shadow: 0 10px 28px rgb(25 41 80 / 15%);
}
.activity-actions-popover button {
  border: 0;
  border-radius: 5px;
  padding: 8px 9px;
  background: transparent;
  color: #40506b;
  font: inherit;
  font-size: 12px;
  text-align: left;
  cursor: pointer;
}
.activity-actions-popover button:hover:not(:disabled) {
  background: #f3f5fa;
}
.activity-actions-popover button:disabled {
  opacity: 0.55;
  cursor: wait;
}
.activity-actions-popover .delete-action {
  color: #b94252;
}
.menu-divider {
  height: 1px;
  margin: 4px 2px;
  background: #edf0f5;
}
</style>
