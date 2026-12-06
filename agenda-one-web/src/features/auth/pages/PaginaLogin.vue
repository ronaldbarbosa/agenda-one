<script setup lang="ts">
import { computed } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import LayoutComMarca from '../../../shared/ui/layouts/LayoutComMarca.vue'
import FormularioLogin from '../components/FormularioLogin.vue'
import { useAuth } from '../composables/useAuth'
import { useAuthStore } from '../stores/authStore'
import type { DadosLogin } from '../types'

const route = useRoute()
const router = useRouter()
const auth = useAuthStore()
const email = computed({ get: () => auth.email, set: (value: string) => (auth.email = value) })
const sucessoCadastro = computed(() => route.query.cadastro === 'sucesso')
const { carregando, erro, entrarNaConta, limparErro } = useAuth()

async function entrar(dados: DadosLogin) {
  if (!(await entrarNaConta(dados))) return

  const destino = route.query.redirect
  const destinoInterno =
    typeof destino === 'string' && destino.startsWith('/') && !destino.startsWith('//')
      ? destino
      : { name: 'dashboard' }
  await router.replace(destinoInterno)
}

function irParaCadastro() {
  limparErro()
  void router.push({ name: 'cadastro' })
}
</script>

<template>
  <LayoutComMarca>
    <FormularioLogin
      v-model:email="email"
      :carregando="carregando"
      :erro="erro"
      :sucesso-cadastro="sucessoCadastro"
      @submit="entrar"
      @cadastro="irParaCadastro"
    />
  </LayoutComMarca>
</template>
