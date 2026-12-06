<script setup lang="ts">
import { computed, ref } from 'vue'
import Button from 'primevue/button'
import InputText from 'primevue/inputtext'
import Message from 'primevue/message'
import Password from 'primevue/password'
import type { DadosCadastro } from '../types'

const props = defineProps<{
  email: string
  carregando: boolean
  erro: string
}>()

const emit = defineEmits<{
  'update:email': [value: string]
  submit: [dados: DadosCadastro]
  login: []
}>()

const nome = ref('')
const senha = ref('')
const confirmarSenha = ref('')
const email = computed({
  get: () => props.email,
  set: (value: string) => emit('update:email', value),
})
const senhasConferem = computed(() => senha.value === confirmarSenha.value)
const requisitosSenha = computed(() => [
  { chave: 'tamanho', texto: 'Mínimo de 6 caracteres', atendido: senha.value.length >= 6 },
  { chave: 'minuscula', texto: 'Uma letra minúscula', atendido: /[a-z]/.test(senha.value) },
  { chave: 'maiuscula', texto: 'Uma letra maiúscula', atendido: /[A-Z]/.test(senha.value) },
  { chave: 'numero', texto: 'Um número', atendido: /\d/.test(senha.value) },
  {
    chave: 'especial',
    texto: 'Um caractere especial',
    atendido: /[^A-Za-z0-9]/.test(senha.value),
  },
])
const senhaAtendeRequisitos = computed(() =>
  requisitosSenha.value.every((requisito) => requisito.atendido),
)

function enviar() {
  if (!senhasConferem.value) return
  emit('submit', { nome: nome.value, email: email.value, senha: senha.value })
}
</script>

<template>
  <p class="eyebrow">Um começo mais organizado</p>
  <h1>Crie sua<br />conta.</h1>
  <p class="form-intro">Leva só um minuto. Depois, sua agenda começa a ganhar forma.</p>

  <Message v-if="erro" severity="error" :closable="false" class="form-message">
    {{ erro }}
  </Message>

  <form class="auth-form" @submit.prevent="enviar">
    <div class="field">
      <label for="nome-cadastro">Nome</label>
      <InputText
        id="nome-cadastro"
        v-model="nome"
        autocomplete="name"
        placeholder="Como podemos chamar você?"
        maxlength="150"
        required
        fluid
      />
    </div>
    <div class="field">
      <label for="email-cadastro">Email</label>
      <InputText
        id="email-cadastro"
        v-model="email"
        type="email"
        autocomplete="email"
        placeholder="voce@exemplo.com"
        maxlength="256"
        required
        fluid
      />
    </div>
    <div class="field">
      <label for="senha-cadastro">Senha</label>
      <Password
        input-id="senha-cadastro"
        v-model="senha"
        autocomplete="new-password"
        placeholder="Crie uma senha"
        :feedback="false"
        toggle-mask
        required
        fluid
      />
      <div
        class="password-requirements-box"
        :class="{ 'is-valid': senhaAtendeRequisitos }"
        aria-live="polite"
      >
        <p class="password-requirements-status">
          <span aria-hidden="true">{{ senhaAtendeRequisitos ? '✓' : '•' }}</span>
          {{
            senhaAtendeRequisitos
              ? 'Senha atende aos requisitos'
              : 'Requisitos para criar sua senha'
          }}
        </p>
        <ul class="password-requirements" aria-label="Requisitos da senha">
          <li
            v-for="requisito in requisitosSenha"
            :key="requisito.chave"
            :class="{ met: requisito.atendido }"
          >
            <span aria-hidden="true">{{ requisito.atendido ? '✓' : '○' }}</span>
            <span>{{ requisito.texto }}</span>
          </li>
        </ul>
      </div>
    </div>
    <div class="field">
      <label for="confirmar-senha">Confirmar senha</label>
      <Password
        input-id="confirmar-senha"
        v-model="confirmarSenha"
        autocomplete="new-password"
        placeholder="Digite a senha novamente"
        :feedback="false"
        toggle-mask
        required
        fluid
      />
      <small v-if="confirmarSenha && !senhasConferem" class="field-error">
        As senhas não coincidem.
      </small>
    </div>
    <Button
      type="submit"
      label="Criar minha conta"
      :loading="carregando"
      :disabled="!senhasConferem"
      class="submit-button"
    />
  </form>

  <p class="switch-prompt">
    Já tem uma conta?
    <button class="text-button" type="button" @click="emit('login')">Entrar</button>
  </p>
</template>

<style scoped>
.password-requirements-box {
  display: grid;
  gap: 8px;
  border: 1px solid #e3e8f1;
  border-radius: 9px;
  padding: 10px 12px;
  background: #f8faff;
  transition:
    border-color 0.15s ease,
    background-color 0.15s ease;
}
.password-requirements-box.is-valid {
  border-color: #9ad7b9;
  background: #effaf4;
}
.password-requirements-status {
  display: flex;
  align-items: center;
  gap: 6px;
  margin: 0;
  color: #52617a;
  font-size: 12px;
  font-weight: 620;
}
.password-requirements-box.is-valid .password-requirements-status {
  color: #246b48;
}
.password-requirements {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 5px 10px;
  margin: 0;
  padding: 0;
  list-style: none;
}
.password-requirements li {
  display: flex;
  align-items: center;
  gap: 6px;
  color: #77839a;
  font-size: 11px;
}
.password-requirements li.met {
  color: #246b48;
  font-weight: 560;
}
@media (max-width: 480px) {
  .password-requirements {
    grid-template-columns: 1fr;
  }
}
</style>
