<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import Button from 'primevue/button'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import Message from 'primevue/message'
import Password from 'primevue/password'
import Tag from 'primevue/tag'
import { useNotificacoesPush } from '../composables/useNotificacoesPush'
import { useAuthStore } from '../stores/authStore'
import LogoMarca from '../../../shared/ui/components/LogoMarca.vue'

const auth = useAuthStore()
const router = useRouter()
const push = useNotificacoesPush()
const usuario = computed(() => auth.usuario)
const erroPush = ref('')
const sucessoPush = ref('')
const nome = ref('')
const email = ref('')
const senhaAtual = ref('')
const novaSenha = ref('')
const confirmarSenha = ref('')
const salvandoPerfil = ref(false)
const salvandoSenha = ref(false)
const alterandoAtivacao = ref(false)
const excluindoConta = ref(false)
const excluirContaDialogVisivel = ref(false)
const erroPerfil = ref('')
const erroSenha = ref('')
const erroConta = ref('')
const sucessoPerfil = ref('')
const sucessoSenha = ref('')
const sucessoConta = ref('')
const erroConfirmacao = computed(() =>
  confirmarSenha.value && novaSenha.value !== confirmarSenha.value
    ? 'As senhas informadas não coincidem.'
    : '',
)
watch(
  usuario,
  (atual) => {
    if (!atual) return
    nome.value = atual.nome
    email.value = atual.email
    senhaAtual.value = ''
    novaSenha.value = ''
    confirmarSenha.value = ''
    erroPerfil.value = ''
    erroSenha.value = ''
    sucessoPerfil.value = ''
    sucessoSenha.value = ''
    erroPush.value = ''
    sucessoPush.value = ''
  },
  { immediate: true },
)

watch(
  usuario,
  (atual) => {
    if (atual) {
      void push.carregar().catch((error: unknown) => {
        erroPush.value = mensagem(error)
      })
    }
  },
  { immediate: true },
)

async function salvarPerfil() {
  if (!nome.value.trim() || !email.value.trim()) return
  salvandoPerfil.value = true
  erroPerfil.value = ''
  sucessoPerfil.value = ''
  try {
    await auth.atualizarPerfil({ nome: nome.value.trim(), email: email.value.trim() })
    sucessoPerfil.value = 'Seus dados foram atualizados.'
  } catch (error) {
    erroPerfil.value = mensagem(error)
  } finally {
    salvandoPerfil.value = false
  }
}

async function alterarNotificacoes() {
  erroPush.value = ''
  sucessoPush.value = ''
  try {
    if (push.inscrito.value) {
      await push.desativar()
      sucessoPush.value = 'Os lembretes foram desativados neste navegador.'
    } else {
      await push.ativar()
      if (push.inscrito.value) sucessoPush.value = 'Os lembretes foram ativados neste navegador.'
    }
  } catch (error) {
    erroPush.value = mensagem(error)
  }
}

async function salvarSenha() {
  if (!senhaAtual.value || !novaSenha.value || erroConfirmacao.value) return
  salvandoSenha.value = true
  erroSenha.value = ''
  sucessoSenha.value = ''
  try {
    await auth.alterarSenha({ senhaAtual: senhaAtual.value, novaSenha: novaSenha.value })
    senhaAtual.value = ''
    novaSenha.value = ''
    confirmarSenha.value = ''
    sucessoSenha.value = 'Sua senha foi alterada.'
  } catch (error) {
    erroSenha.value = mensagem(error)
  } finally {
    salvandoSenha.value = false
  }
}

async function alterarEstadoConta() {
  if (!usuario.value) return
  const proximoEstado = !usuario.value.ativo
  alterandoAtivacao.value = true
  erroConta.value = ''
  sucessoConta.value = ''
  try {
    const atualizado = await auth.alterarAtivacao(proximoEstado)
    sucessoConta.value = atualizado.ativo
      ? 'Sua conta foi reativada.'
      : 'Sua conta foi desativada.'
  } catch (error) {
    erroConta.value = mensagem(error)
  } finally {
    alterandoAtivacao.value = false
  }
}

function abrirExclusaoConta() {
  if (!usuario.value?.ativo) return
  erroConta.value = ''
  excluirContaDialogVisivel.value = true
}

async function confirmarExclusaoConta() {
  excluindoConta.value = true
  erroConta.value = ''
  try {
    await auth.excluirConta()
    excluirContaDialogVisivel.value = false
    await router.replace({ name: 'login' })
  } catch (error) {
    erroConta.value = mensagem(error)
  } finally {
    excluindoConta.value = false
  }
}

function mensagem(error: unknown) {
  return error instanceof Error ? error.message : 'Ocorreu um erro. Tente novamente.'
}
</script>

<template>
  <div class="account-page">
    <header class="account-topbar">
      <div class="topbar-inner">
        <LogoMarca />
        <RouterLink class="back-link" :to="{ name: 'dashboard' }">
          <span aria-hidden="true">←</span>
          Voltar ao painel
        </RouterLink>
      </div>
    </header>

    <main class="account-content">
      <div class="page-heading">
        <div class="user-avatar" aria-hidden="true">
          {{ usuario?.nome.charAt(0).toUpperCase() }}
        </div>
        <div>
          <p class="eyebrow">PREFERÊNCIAS PESSOAIS</p>
          <h1>Minha conta</h1>
          <p class="page-description">
            Gerencie seus dados de acesso e os lembretes da sua agenda.
          </p>
        </div>
      </div>

      <div class="account-sections">
        <form class="account-section" @submit.prevent="salvarPerfil">
          <div class="section-heading">
            <h2>Dados pessoais</h2>
            <p>Atualize seu nome e email de acesso.</p>
          </div>
          <Message v-if="erroPerfil" severity="error" :closable="false">{{ erroPerfil }}</Message>
          <Message v-if="sucessoPerfil" severity="success" :closable="false">{{
            sucessoPerfil
          }}</Message>
          <div class="form-field">
            <label for="perfil-nome">Nome</label>
            <InputText id="perfil-nome" v-model="nome" maxlength="150" required fluid />
          </div>
          <div class="form-field">
            <label for="perfil-email">Email</label>
            <InputText
              id="perfil-email"
              v-model="email"
              type="email"
              maxlength="256"
              required
              fluid
            />
          </div>
          <div class="actions">
            <Button type="submit" label="Salvar dados" :loading="salvandoPerfil" />
          </div>
        </form>

        <form class="account-section" @submit.prevent="salvarSenha">
          <div class="section-heading">
            <h2>Alterar senha</h2>
            <p>Informe sua senha atual para definir uma nova.</p>
          </div>
          <Message v-if="erroSenha" severity="error" :closable="false">{{ erroSenha }}</Message>
          <Message v-if="sucessoSenha" severity="success" :closable="false">{{
            sucessoSenha
          }}</Message>
          <div class="form-field">
            <label for="senha-atual">Senha atual</label>
            <Password
              input-id="senha-atual"
              v-model="senhaAtual"
              :feedback="false"
              toggle-mask
              autocomplete="current-password"
              fluid
              required
            />
          </div>
          <div class="form-field">
            <label for="senha-nova">Nova senha</label>
            <Password
              input-id="senha-nova"
              v-model="novaSenha"
              :feedback="false"
              toggle-mask
              autocomplete="new-password"
              fluid
              required
            />
          </div>
          <div class="form-field">
            <label for="senha-confirmacao">Confirmar nova senha</label>
            <Password
              input-id="senha-confirmacao"
              v-model="confirmarSenha"
              :feedback="false"
              toggle-mask
              autocomplete="new-password"
              fluid
              required
            />
            <small v-if="erroConfirmacao" class="field-error">{{ erroConfirmacao }}</small>
          </div>
          <div class="actions">
            <Button
              type="submit"
              label="Alterar senha"
              severity="secondary"
              outlined
              :loading="salvandoSenha"
              :disabled="!senhaAtual || !novaSenha || !confirmarSenha || Boolean(erroConfirmacao)"
            />
          </div>
        </form>

        <section
          class="account-section notification-section"
          aria-label="Lembretes por notificação"
        >
          <div class="section-heading">
            <h2>Lembretes por notificação</h2>
            <p>{{ push.estado.value }}</p>
          </div>
          <Message v-if="erroPush" severity="error" :closable="false">{{ erroPush }}</Message>
          <Message v-if="sucessoPush" severity="success" :closable="false">{{
            sucessoPush
          }}</Message>
            <div class="actions">
            <Button
              :label="push.inscrito.value ? 'Desativar neste navegador' : 'Ativar neste navegador'"
              :severity="push.inscrito.value ? 'secondary' : 'primary'"
              :outlined="push.inscrito.value"
              :loading="push.processando.value || push.carregando.value"
              :disabled="
                !push.suportado ||
                !push.habilitadoNoServidor.value ||
                push.permissao.value === 'denied'
              "
              @click="alterarNotificacoes"
            />
          </div>
        </section>

        <section class="account-section account-danger-section" aria-label="Gerenciamento da conta">
          <div class="section-heading">
            <div class="account-status-heading">
              <h2>Status e exclusão da conta</h2>
              <Tag
                :value="usuario?.ativo ? 'Ativa' : 'Inativa'"
                :severity="usuario?.ativo ? 'success' : 'secondary'"
                rounded
              />
            </div>
            <p>
              {{
                usuario?.ativo
                  ? 'Você pode desativar sua conta temporariamente ou excluí-la de forma permanente.'
                  : 'Sua conta está inativa. Reative-a para voltar a editar dados ou excluir a conta.'
              }}
            </p>
          </div>
          <Message v-if="erroConta" severity="error" :closable="false">{{ erroConta }}</Message>
          <Message v-if="sucessoConta" severity="success" :closable="false">{{
            sucessoConta
          }}</Message>
          <div class="actions account-danger-actions">
            <Button
              :label="usuario?.ativo ? 'Desativar conta' : 'Reativar conta'"
              :severity="usuario?.ativo ? 'secondary' : 'primary'"
              :outlined="Boolean(usuario?.ativo)"
              :loading="alterandoAtivacao"
              :disabled="!usuario || excluindoConta"
              @click="alterarEstadoConta"
            />
            <Button
              label="Excluir conta"
              severity="danger"
              outlined
              :disabled="!usuario?.ativo || alterandoAtivacao || excluindoConta"
              @click="abrirExclusaoConta"
            />
          </div>
        </section>
      </div>
    </main>

    <Dialog
      v-model:visible="excluirContaDialogVisivel"
      modal
      header="Excluir conta"
      :style="{ width: 'min(440px, 95vw)' }"
      :breakpoints="{ '640px': '95vw' }"
    >
      <p class="delete-copy">
        Sua conta e seus dados de acesso serão excluídos permanentemente. Essa ação não pode ser
        desfeita.
      </p>
      <Message v-if="erroConta" severity="error" :closable="false">{{ erroConta }}</Message>
      <div class="dialog-actions">
        <Button
          type="button"
          label="Manter conta"
          severity="secondary"
          text
          :disabled="excluindoConta"
          @click="excluirContaDialogVisivel = false"
        />
        <Button
          type="button"
          label="Confirmar exclusão"
          severity="danger"
          :loading="excluindoConta"
          @click="confirmarExclusaoConta"
        />
      </div>
    </Dialog>
  </div>
</template>

<style scoped>
.account-page {
  min-height: 100vh;
  background: #f4f7fb;
}
.account-topbar {
  min-height: 72px;
  border-bottom: 1px solid #e7ebf2;
  background: #fff;
}
.topbar-inner {
  display: flex;
  align-items: center;
  justify-content: space-between;
  width: min(1120px, 100%);
  min-height: inherit;
  margin: 0 auto;
  padding: 0 28px;
}
.back-link {
  display: inline-flex;
  align-items: center;
  gap: 9px;
  border-radius: 8px;
  padding: 9px 11px;
  color: #52617a;
  font-size: 13px;
  text-decoration: none;
}
.back-link:hover {
  background: #f4f6fb;
  color: #3449be;
}
.account-content {
  width: min(960px, 100%);
  margin: 0 auto;
  padding: 48px 28px 72px;
}
.page-heading {
  display: flex;
  align-items: center;
  gap: 18px;
  margin-bottom: 28px;
}
.user-avatar {
  display: grid;
  flex: 0 0 54px;
  place-items: center;
  width: 54px;
  height: 54px;
  border: 1px solid #dfe5ff;
  border-radius: 16px;
  background: #e9edff;
  color: #4d60d5;
  font-size: 21px;
  font-weight: 700;
}
.eyebrow {
  margin: 0 0 5px;
  color: #7180a0;
  font-size: 10px;
  font-weight: 700;
  letter-spacing: 0.09em;
}
.page-heading h1 {
  margin: 0;
  color: #1e2b45;
  font-size: clamp(26px, 4vw, 34px);
  font-weight: 680;
  letter-spacing: -0.04em;
}
.page-description {
  margin: 6px 0 0;
  color: #72809a;
  font-size: 13px;
}
.account-sections {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  align-items: start;
  gap: 16px;
}
.account-section {
  display: grid;
  align-content: start;
  gap: 14px;
  border: 1px solid #e7ebf2;
  border-radius: 14px;
  padding: 22px;
  background: #fff;
}
.notification-section {
  grid-column: 1 / -1;
  grid-template-columns: 1fr auto;
  align-items: center;
  gap: 10px 24px;
}
.notification-section .section-heading {
  grid-column: 1;
}
.notification-section .actions {
  grid-column: 2;
  grid-row: 1;
}
.notification-section > :deep(.p-message),
.account-danger-section > :deep(.p-message) {
  grid-column: 1 / -1;
}
.account-danger-section {
  grid-column: 1 / -1;
  grid-template-columns: 1fr auto;
  align-items: center;
  gap: 10px 24px;
}
.account-danger-section .section-heading {
  grid-column: 1;
}
.account-danger-section .actions {
  grid-column: 2;
  grid-row: 1;
}
.account-status-heading {
  display: flex;
  align-items: center;
  gap: 8px;
}
.account-danger-actions {
  display: flex;
  flex-wrap: wrap;
  gap: 10px;
}
.delete-copy {
  margin: 0 0 20px;
  color: #66738a;
  font-size: 13px;
  line-height: 1.6;
}
.dialog-actions {
  display: flex;
  justify-content: flex-end;
  gap: 8px;
  margin-top: 20px;
}
.section-heading h2 {
  margin: 0;
  color: #25334d;
  font-size: 15px;
  font-weight: 650;
}
.section-heading p {
  margin: 5px 0 0;
  color: #7d899d;
  font-size: 12px;
}
.form-field {
  display: grid;
  gap: 7px;
}
.form-field label {
  color: #52617a;
  font-size: 12px;
  font-weight: 600;
}
.field-error {
  color: #b94252;
  font-size: 11px;
}
.actions {
  display: flex;
  justify-content: flex-end;
}
@media (max-width: 700px) {
  .account-content {
    padding: 34px 18px 52px;
  }
  .account-sections {
    grid-template-columns: 1fr;
  }
  .notification-section,
  .account-danger-section {
    grid-column: auto;
    grid-template-columns: 1fr;
  }
  .notification-section .section-heading,
  .notification-section .actions,
  .notification-section > :deep(.p-message),
  .account-danger-section .section-heading,
  .account-danger-section .actions,
  .account-danger-section > :deep(.p-message) {
    grid-column: 1;
  }
  .notification-section .actions,
  .account-danger-section .actions {
    grid-row: auto;
    justify-content: flex-start;
  }
}
@media (max-width: 460px) {
  .topbar-inner {
    padding: 0 16px;
  }
  .back-link {
    gap: 6px;
    padding: 8px 4px;
    font-size: 12px;
  }
  .page-heading {
    align-items: flex-start;
    gap: 13px;
  }
  .user-avatar {
    flex-basis: 44px;
    width: 44px;
    height: 44px;
  }
  .account-section {
    padding: 18px;
  }
}
</style>
