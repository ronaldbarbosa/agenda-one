<script setup lang="ts">
import { computed } from 'vue'
import { useRouter } from 'vue-router'
import LayoutComMarca from '../../../shared/ui/layouts/LayoutComMarca.vue'
import FormularioCadastro from '../components/FormularioCadastro.vue'
import { useAuth } from '../composables/useAuth'
import { useAuthStore } from '../stores/authStore'
import type { DadosCadastro } from '../types'

const router = useRouter()
const auth = useAuthStore()
const email = computed({ get: () => auth.email, set: (value: string) => (auth.email = value) })
const { carregando, erro, criarConta, limparErro } = useAuth()

async function cadastrar(dados: DadosCadastro) {
  if (await criarConta(dados)) {
    await router.replace({ name: 'login', query: { cadastro: 'sucesso' } })
  }
}

function irParaLogin() {
  limparErro()
  void router.push({ name: 'login' })
}
</script>

<template>
  <LayoutComMarca>
    <FormularioCadastro
      v-model:email="email"
      :carregando="carregando"
      :erro="erro"
      @submit="cadastrar"
      @login="irParaLogin"
    />
  </LayoutComMarca>
</template>
