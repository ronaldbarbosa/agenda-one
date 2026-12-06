<script setup lang="ts">
import LogoMarca from '../components/LogoMarca.vue'
import PreviaAgendaSemanal from '../components/PreviaAgendaSemanal.vue'
</script>

<template>
  <main class="auth-layout">
    <section class="form-side" aria-label="Acesso ao Agenda One">
      <LogoMarca />
      <div class="form-wrap auth-form-area"><slot /></div>
      <p class="form-footer">© {{ new Date().getFullYear() }} Agenda One</p>
    </section>
    <PreviaAgendaSemanal />
  </main>
</template>

<style scoped>
.auth-layout {
  min-height: 100vh;
  display: grid;
  grid-template-columns: minmax(450px, 0.92fr) minmax(520px, 1.08fr);
  background: #fff;
}
.form-side {
  display: flex;
  flex-direction: column;
  min-height: 100vh;
  padding: 40px clamp(34px, 7vw, 112px) 26px;
}
.form-wrap {
  width: 100%;
  max-width: 390px;
  margin: auto;
  padding: 56px 0 46px;
}
.form-footer {
  margin: 0;
  color: #a1aaba;
  font-size: 11px;
}
@media (max-width: 1000px) {
  .auth-layout {
    grid-template-columns: minmax(390px, 0.95fr) minmax(400px, 1.05fr);
  }
  .form-side {
    padding-right: 48px;
    padding-left: 48px;
  }
}
@media (max-width: 780px) {
  .auth-layout {
    display: block;
  }
  .form-side {
    min-height: 100vh;
    padding: 28px clamp(24px, 8vw, 72px) 22px;
  }
  .form-wrap {
    max-width: 410px;
    padding: 54px 0 44px;
  }
}
@media (max-width: 400px) {
  .form-side {
    padding-right: 22px;
    padding-left: 22px;
  }
  .form-wrap {
    padding-top: 42px;
  }
}
</style>
