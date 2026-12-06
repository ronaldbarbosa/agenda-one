self.addEventListener('push', (event) => {
  let dados = { title: 'Agenda One', body: 'Você tem um lembrete.', url: '/dashboard' }
  try {
    if (event.data) dados = { ...dados, ...event.data.json() }
  } catch {
    if (event.data) dados.body = event.data.text()
  }
  if (dados.startsAt) {
    const hora = new Intl.DateTimeFormat(undefined, { hour: '2-digit', minute: '2-digit' }).format(new Date(dados.startsAt))
    dados.body = dados.body.replace('está prestes a começar.', `começa às ${hora}.`)
  }
  event.waitUntil(self.registration.showNotification(dados.title, {
    body: dados.body,
    icon: '/favicon.ico',
    badge: '/favicon.ico',
    data: { url: dados.url },
  }))
})

self.addEventListener('notificationclick', (event) => {
  event.notification.close()
  const destino = new URL(event.notification.data?.url || '/dashboard', self.location.origin).href
  event.waitUntil(clients.matchAll({ type: 'window', includeUncontrolled: true }).then((janelas) => {
    const existente = janelas.find((janela) => janela.url.startsWith(self.location.origin) && 'focus' in janela)
    if (existente) {
      existente.navigate(destino)
      return existente.focus()
    }
    return clients.openWindow(destino)
  }))
})
