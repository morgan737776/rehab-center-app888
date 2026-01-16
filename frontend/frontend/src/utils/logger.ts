type LogMethod = (...args: unknown[]) => void

const isLoggingEnabled = import.meta.env.VITE_ENABLE_LOGS === 'true'

const noop: LogMethod = () => {}

export const logger: {
  debug: LogMethod
  info: LogMethod
  warn: LogMethod
  error: LogMethod
} = {
  debug: isLoggingEnabled ? console.debug.bind(console) : noop,
  info: isLoggingEnabled ? console.log.bind(console) : noop,
  warn: isLoggingEnabled ? console.warn.bind(console) : noop,
  error: isLoggingEnabled ? console.error.bind(console) : noop,
}

