import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import './index.css'
import './api/auth' // axios token interceptor'larını kaydeder
import App from './App.tsx'

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App />
  </StrictMode>,
)
