<template>
  <div class="brand" aria-label="Agenda One">
    <span class="brand-mark" aria-hidden="true">
      <span></span><span></span><span></span><span></span>
    </span>
    <span>agenda<span class="brand-light">one</span></span>
  </div>
</template>

<style scoped>
.brand {
  display: inline-flex;
  align-items: center;
  gap: 11px;
  width: fit-content;
  color: #16223b;
  text-decoration: none;
  font-size: 19px;
  font-weight: 730;
  letter-spacing: -0.7px;
}
.brand-light {
  color: #75819a;
  font-weight: 480;
}
.brand-mark {
  display: grid;
  grid-template-columns: repeat(2, 8px);
  grid-template-rows: repeat(2, 8px);
  gap: 3px;
  transform: rotate(-7deg);
}
.brand-mark span {
  border-radius: 3px;
  background: #4f65df;
}
.brand-mark span:nth-child(2) {
  opacity: 0.68;
}
.brand-mark span:nth-child(3) {
  opacity: 0.42;
}
.brand-mark span:nth-child(4) {
  background: #c7eb56;
}
</style>
