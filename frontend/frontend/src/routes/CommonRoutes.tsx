import { lazy } from 'react'
import { Routes, Route } from 'react-router-dom'

// Common pages available to all authenticated users
const ProfilePage = lazy(() => import('@/pages/ProfilePage'))
const SettingsPage = lazy(() => import('@/pages/SettingsPage'))
const NotificationCenter = lazy(() => import('@/pages/Notifications/NotificationCenter'))
const MessagesPage = lazy(() => import('@/pages/MessagesPage'))

export const CommonRoutes = () => {
  return (
    <Routes>
      <Route path="profile" element={<ProfilePage />} />
      <Route path="settings" element={<SettingsPage />} />
      <Route path="notifications" element={<NotificationCenter />} />
      <Route path="messages" element={<MessagesPage />} />
    </Routes>
  )
}

