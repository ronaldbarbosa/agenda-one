import { createApp } from 'vue'
import App from './app/App.vue'
import { installPlugins } from './app/plugins'
import './assets/styles/global.css'
import './shared/ui/styles/forms.css'

const app = createApp(App)
installPlugins(app)
app.mount('#app')
