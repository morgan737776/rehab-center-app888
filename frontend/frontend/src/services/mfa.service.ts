import { api } from './api'
import { LoginResponseDto } from '../types/auth.types'

export interface MfaSetupResponse {
  secret: string
  qrCodeUri: string
  manualEntryKey: string
}

export interface EnableMfaRequest {
  code: string
}

export interface VerifyMfaRequest {
  email: string
  password: string
  code: string
}

export const mfaService = {
  /**
   * Получить QR-код для настройки MFA
   */
  async setup(): Promise<MfaSetupResponse> {
    const response = await api.get<MfaSetupResponse>('/auth/mfa/setup')
    return response.data
  },

  /**
   * Включить MFA после верификации кода
   */
  async enable(code: string): Promise<void> {
    await api.post('/auth/mfa/enable', { code } as EnableMfaRequest)
  },

  /**
   * Отключить MFA
   */
  async disable(): Promise<void> {
    await api.post('/auth/mfa/disable')
  },

  /**
   * Верифицировать MFA код при входе
   */
  async verify(email: string, password: string, code: string): Promise<LoginResponseDto> {
    const response = await api.post<LoginResponseDto>('/auth/mfa/verify', {
      email,
      password,
      code,
    } as VerifyMfaRequest)
    
    if (response.data.accessToken) {
      localStorage.setItem('accessToken', response.data.accessToken)
      localStorage.setItem('refreshToken', response.data.refreshToken || '')
    }
    
    return response.data
  },
}


