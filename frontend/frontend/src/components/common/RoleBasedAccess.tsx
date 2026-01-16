import { ReactNode } from 'react'
import { useAuthStore } from '@/stores/authStore'

interface RoleBasedAccessProps {
  children: ReactNode
  allowedRoles: string[]
  fallback?: ReactNode
}

export const RoleBasedAccess = ({
  children,
  allowedRoles,
  fallback = null,
}: RoleBasedAccessProps) => {
  const { user } = useAuthStore()

  const hasAccess = user?.roles?.some((role) => allowedRoles.includes(role)) ?? false

  if (!hasAccess) {
    return <>{fallback}</>
  }

  return <>{children}</>
}


