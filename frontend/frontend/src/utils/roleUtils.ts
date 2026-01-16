/**
 * Утилиты для работы с ролями пользователей
 */

/**
 * Проверяет, является ли пользователь администратором
 */
export const isAdmin = (roles?: string[]): boolean => {
  if (!roles || roles.length === 0) return false
  return roles.some(role => 
    role.toLowerCase() === 'admin' || 
    role.toLowerCase() === 'administrator' ||
    role === 'Admin' ||
    role === 'Administrator'
  )
}

/**
 * Проверяет, является ли пользователь врачом
 */
export const isDoctor = (roles?: string[]): boolean => {
  if (!roles || roles.length === 0) return false
  return roles.some(role => 
    role.toLowerCase() === 'doctor' || 
    role.toLowerCase() === 'врач' ||
    role === 'Doctor' ||
    role === 'Врач' ||
    role === 'RehabDoctor'
  )
}

/**
 * Проверяет, имеет ли пользователь доступ к функционалу врача
 * (врач или администратор)
 */
export const hasDoctorAccess = (roles?: string[]): boolean => {
  return isAdmin(roles) || isDoctor(roles)
}

