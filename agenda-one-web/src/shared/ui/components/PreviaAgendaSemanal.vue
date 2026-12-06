<template>
  <aside class="visual-side" aria-label="Prévia de uma agenda semanal">
    <div class="visual-grid" aria-hidden="true"></div>
    <div class="visual-copy">
      <span class="today-pill"><span></span> Sua semana, com mais espaço</span>
      <h2>Planos claros.<br /><em>Dias mais leves.</em></h2>
      <p>Um lugar simples para reunir compromissos, ideias e tempo para você.</p>
    </div>

    <div class="week-card" aria-hidden="true">
      <div class="week-heading">
        <div><small>VISÃO DA SEMANA</small><strong>Minha semana</strong></div>
        <span class="week-menu">···</span>
      </div>
      <div class="week-days">
        <span><small>SEG</small><b>14</b></span>
        <span class="selected-day"><small>TER</small><b>15</b></span>
        <span><small>QUA</small><b>16</b></span>
        <span><small>QUI</small><b>17</b></span>
        <span><small>SEX</small><b>18</b></span>
      </div>
      <div class="schedule">
        <div class="time">09:00</div>
        <div class="event event-teal">
          <i></i><span><b>Revisão da semana</b><small>09:00 — 09:45</small></span>
        </div>
        <div class="time">11:00</div>
        <div class="event event-lime">
          <i></i><span><b>Almoço com a Marina</b><small>11:30 — 12:30</small></span>
        </div>
        <div class="time">14:00</div>
        <div class="event event-blue">
          <i></i><span><b>Tempo para focar</b><small>14:00 — 15:30</small></span>
        </div>
      </div>
      <div class="week-card-footer">
        <span class="mini-avatars"><i>A</i><i>M</i><i>+</i></span>
        <small>Agenda compartilhada</small>
        <span class="live-dot"></span>
      </div>
    </div>

    <div class="visual-footer">
      <span>O dia a dia, no lugar certo.</span><span>AGENDA ONE <b>✳</b></span>
    </div>
  </aside>
</template>

<style scoped>
.visual-side {
  position: relative;
  display: flex;
  flex-direction: column;
  justify-content: space-between;
  min-height: 100vh;
  overflow: hidden;
  padding: 9.5% 8% 30px;
  background: #202b52;
  color: #fff;
}
.visual-grid {
  position: absolute;
  inset: 0;
  opacity: 0.11;
  background-image:
    linear-gradient(rgb(255 255 255 / 13%) 1px, transparent 1px),
    linear-gradient(90deg, rgb(255 255 255 / 13%) 1px, transparent 1px);
  background-size: 54px 54px;
  mask-image: linear-gradient(to bottom, #000 0%, transparent 88%);
}
.visual-side::before {
  position: absolute;
  top: 13%;
  right: -20%;
  width: 420px;
  height: 420px;
  border: 1px solid rgb(209 231 102 / 20%);
  border-radius: 50%;
  content: '';
  box-shadow:
    0 0 0 42px rgb(209 231 102 / 4%),
    0 0 0 86px rgb(209 231 102 / 3%);
}
.visual-copy,
.week-card,
.visual-footer {
  position: relative;
  z-index: 1;
}
.visual-copy {
  max-width: 470px;
}
.today-pill {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  margin-bottom: 24px;
  border: 1px solid rgb(222 233 255 / 21%);
  border-radius: 50px;
  padding: 8px 12px;
  color: #ced7f3;
  font-size: 11px;
}
.today-pill span,
.live-dot {
  width: 7px;
  height: 7px;
  border-radius: 50%;
  background: #d6f16b;
}
.visual-copy h2 {
  margin: 0;
  font-size: clamp(36px, 4.1vw, 52px);
  font-weight: 590;
  letter-spacing: -2.3px;
  line-height: 1.12;
}
.visual-copy h2 em {
  color: #d6f16b;
  font-style: normal;
}
.visual-copy p {
  max-width: 370px;
  margin: 17px 0 0;
  color: #b4bfdc;
  font-size: 14px;
  line-height: 1.65;
}
.week-card {
  width: min(100%, 440px);
  margin: 28px auto 22px;
  border: 1px solid rgb(255 255 255 / 70%);
  border-radius: 16px;
  padding: 22px 23px 16px;
  background: #fff;
  color: #24304a;
  box-shadow: 0 24px 65px rgb(7 15 44 / 24%);
  transform: rotate(-1.3deg);
}
.week-heading {
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
}
.week-heading small,
.week-heading strong {
  display: block;
}
.week-heading small {
  margin-bottom: 5px;
  color: #9aa4b7;
  font-size: 9px;
  font-weight: 650;
  letter-spacing: 0.12em;
}
.week-heading strong {
  color: #27334d;
  font-size: 17px;
  font-weight: 650;
  letter-spacing: -0.4px;
}
.week-menu {
  color: #8792a7;
  font-size: 25px;
  letter-spacing: 2px;
  line-height: 10px;
}
.week-days {
  display: grid;
  grid-template-columns: repeat(5, 1fr);
  margin: 17px 0 14px;
  border-bottom: 1px solid #eef1f6;
  padding-bottom: 13px;
  text-align: center;
}
.week-days span {
  display: grid;
  justify-items: center;
  gap: 7px;
}
.week-days small {
  color: #99a4b6;
  font-size: 8px;
  font-weight: 660;
  letter-spacing: 0.08em;
}
.week-days b {
  display: grid;
  place-items: center;
  width: 28px;
  height: 28px;
  border-radius: 50%;
  color: #4f5d76;
  font-size: 11px;
  font-weight: 550;
}
.week-days .selected-day b {
  background: #4e62d9;
  color: #fff;
}
.schedule {
  display: grid;
  grid-template-columns: 40px 1fr;
  row-gap: 7px;
  align-items: center;
}
.time {
  align-self: start;
  padding-top: 11px;
  color: #a0a9ba;
  font-size: 9px;
}
.event {
  display: flex;
  align-items: center;
  gap: 10px;
  min-height: 47px;
  border-radius: 7px;
  padding: 7px 10px;
}
.event > i {
  width: 3px;
  align-self: stretch;
  border-radius: 3px;
  background: #48a8a3;
}
.event span b,
.event span small {
  display: block;
}
.event span b {
  color: #32405a;
  font-size: 10px;
  font-weight: 650;
}
.event span small {
  margin-top: 4px;
  color: #8995a9;
  font-size: 8px;
}
.event-teal {
  background: #eff8f7;
}
.event-lime {
  background: #f5f8e8;
}
.event-lime > i {
  background: #adc744;
}
.event-blue {
  background: #f0f2fb;
}
.event-blue > i {
  background: #7485df;
}
.week-card-footer {
  display: flex;
  align-items: center;
  gap: 8px;
  margin-top: 16px;
  border-top: 1px solid #eef1f6;
  padding-top: 12px;
}
.week-card-footer small {
  color: #8c97aa;
  font-size: 9px;
}
.mini-avatars {
  display: flex;
  padding-left: 2px;
}
.mini-avatars i {
  display: grid;
  place-items: center;
  width: 17px;
  height: 17px;
  margin-left: -2px;
  border: 1.5px solid #fff;
  border-radius: 50%;
  background: #dae3ff;
  color: #5364c3;
  font-size: 7px;
  font-style: normal;
}
.mini-avatars i:nth-child(2) {
  background: #dff0d9;
  color: #58814d;
}
.mini-avatars i:nth-child(3) {
  background: #f1e8d7;
  color: #8a7049;
}
.live-dot {
  width: 6px;
  height: 6px;
  margin-left: auto;
  background: #75c98a;
}
.visual-footer {
  display: flex;
  justify-content: space-between;
  color: #aab5d3;
  font-size: 10px;
}
.visual-footer span:last-child {
  color: #c2cce6;
  font-size: 9px;
  font-weight: 700;
  letter-spacing: 0.1em;
}
.visual-footer b {
  margin-left: 4px;
  color: #d6f16b;
}

@media (max-width: 1000px) {
  .visual-side {
    padding-right: 7%;
    padding-left: 7%;
  }
  .week-card {
    padding: 19px;
  }
}
@media (max-width: 780px) {
  .visual-side {
    display: none;
  }
}
@media (prefers-reduced-motion: no-preference) {
  .week-card {
    animation: card-arrive 0.65s cubic-bezier(0.2, 0.7, 0.2, 1) both;
  }
  @keyframes card-arrive {
    from {
      opacity: 0;
      transform: translateY(12px) rotate(-1.3deg);
    }
    to {
      opacity: 1;
      transform: translateY(0) rotate(-1.3deg);
    }
  }
}
</style>
