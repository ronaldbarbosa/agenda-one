<script setup lang="ts">
import { computed, ref } from 'vue'
import Button from 'primevue/button'
import InputText from 'primevue/inputtext'
import Message from 'primevue/message'
import Password from 'primevue/password'
import type { DadosLogin } from '../types'

const props = defineProps<{
  email: string
  carregando: boolean
  erro: string
  sucessoCadastro: boolean
}>()

const emit = defineEmits<{
  'update:email': [value: string]
  submit: [dados: DadosLogin]
  cadastro: []
}>()

const email = computed({
  get: () => props.email,
  set: (value: string) => emit('update:email', value),
})
const senha = ref('')

function enviar() {
  emit('submit', { email: email.value, senha: senha.value })
}
</script>

<template>
  <p class="eyebrow">Seu tempo, no seu ritmo</p>
  <h1>Bom ter você<br />por aqui.</h1>
  <p class="form-intro">
    Entre para organizar seus compromissos e abrir espaço para o que importa.
  </p>

  <Message v-if="sucessoCadastro" severity="success" :closable="false" class="form-message">
    Conta criada. Entre com seu email e senha.
  </Message>
  <Message v-if="erro" severity="error" :closable="false" class="form-message">
    {{ erro }}
  </Message>

  <form class="auth-form" @submit.prevent="enviar">
    <div class="field">
      <label for="email-login">Email</label>
      <InputText
        id="email-login"
        v-model="email"
        type="email"
        autocomplete="email"
        placeholder="voce@exemplo.com"
        required
        fluid
      />
    </div>
    <div class="field">
      <label for="senha-login">Senha</label>
      <Password
        input-id="senha-login"
        v-model="senha"
        autocomplete="current-password"
        placeholder="Sua senha"
        :feedback="false"
        toggle-mask
        required
        fluid
      />
    </div>
    <Button type="submit" label="Entrar" :loading="carregando" class="submit-button" />
  </form>

  <p class="switch-prompt">
    Ainda não tem uma conta?
    <button class="text-button" type="button" @click="emit('cadastro')">Criar conta</button>
  </p>
</template>
