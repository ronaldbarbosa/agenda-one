<script setup lang="ts">
import LogoMarca from '../../../shared/ui/components/LogoMarca.vue'
import type { Usuario } from '../../../shared/types/user'

defineProps<{ usuario: Usuario }>()
const emit = defineEmits<{ logout: []; 'abrir-conta': [] }>()
</script>

<template>
  <header class="dashboard-header">
    <LogoMarca />
    <div class="user-controls">
      <div class="account-menu">
        <button
          type="button"
          class="account-trigger"
          aria-haspopup="menu"
          :aria-label="`Abrir menu da conta de ${usuario.nome}`"
        >
          <span class="user-name">{{ usuario.nome }}</span>
          <span class="user-avatar" aria-hidden="true">
            {{ usuario.nome.charAt(0).toUpperCase() }}
          </span>
        </button>
        <div class="account-dropdown" role="menu" aria-label="Menu da conta">
          <button type="button" role="menuitem" @click="emit('abrir-conta')">Minha conta</button>
          <button type="button" role="menuitem" @click="emit('logout')">Sair</button>
        </div>
      </div>
    </div>
  </header>
</template>

<style scoped>
.dashboard-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  min-height: 72px;
  border-bottom: 1px solid #e7ebf2;
  padding: 0 clamp(22px, 5vw, 72px);
  background: #fff;
}
.user-controls {
  display: flex;
  align-items: center;
}
.account-menu {
  position: relative;
}
.account-trigger {
  display: flex;
  align-items: center;
  gap: 12px;
  border: 0;
  border-radius: 10px;
  padding: 6px;
  background: transparent;
  cursor: pointer;
}
.account-trigger:hover,
.account-trigger:focus-visible {
  background: #f5f7fb;
}
.account-trigger:focus-visible,
.account-dropdown button:focus-visible {
  outline: 2px solid #7182e8;
  outline-offset: 2px;
}
.user-name {
  color: #5e6a80;
  font-size: 13px;
}
.user-avatar {
  display: grid;
  place-items: center;
  width: 34px;
  height: 34px;
  border-radius: 50%;
  background: #e9edff;
  color: #4d60d5;
  font-size: 13px;
  font-weight: 700;
}
.account-dropdown {
  position: absolute;
  z-index: 20;
  top: calc(100% + 6px);
  right: 0;
  display: grid;
  width: 176px;
  gap: 3px;
  border: 1px solid #e7ebf2;
  border-radius: 11px;
  padding: 6px;
  background: #fff;
  box-shadow: 0 12px 30px rgb(30 45 75 / 14%);
  opacity: 0;
  visibility: hidden;
  transform: translateY(-4px);
  transition:
    opacity 120ms ease,
    transform 120ms ease,
    visibility 120ms;
}
.account-dropdown::before {
  position: absolute;
  right: 0;
  bottom: 100%;
  left: 0;
  height: 7px;
  content: '';
}
.account-menu:hover .account-dropdown,
.account-menu:focus-within .account-dropdown {
  opacity: 1;
  visibility: visible;
  transform: translateY(0);
}
.account-dropdown button {
  border: 0;
  border-radius: 7px;
  padding: 10px 11px;
  background: transparent;
  color: #45536b;
  font: inherit;
  font-size: 13px;
  text-align: left;
  cursor: pointer;
}
.account-dropdown button:hover {
  background: #f2f4fb;
  color: #3449be;
}
@media (max-width: 560px) {
  .dashboard-header {
    min-height: 64px;
    padding: 0 16px;
  }
  .user-name {
    display: none;
  }
  .account-trigger {
    gap: 6px;
  }
}
</style>
