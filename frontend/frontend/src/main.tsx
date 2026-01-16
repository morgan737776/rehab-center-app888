import React from 'react'
import ReactDOM from 'react-dom/client'
import App from './App'
import './theme/index'
import { initErrorHandler } from './utils/errorHandler'

// Инициализация обработчика ошибок для подавления некритичных ошибок
// (например, ошибки загрузки внешних аналитических скриптов)
initErrorHandler()

ReactDOM.createRoot(document.getElementById('root')!).render(
  <React.StrictMode>
    <App />
  </React.StrictMode>,
)


