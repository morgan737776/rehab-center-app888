export interface LoginRequestDto {
  email: string
  password: string
}

export interface LoginResponseDto {
  accessToken: string
  refreshToken: string
  expiresAt?: string
  user: UserDto
}

export interface UserDto {
  id: string
  email: string
  firstName: string
  lastName: string
  middleName?: string
  fullName?: string
  roles: string[]
  staffId?: string | null
}


