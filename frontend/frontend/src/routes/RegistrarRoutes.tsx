import { lazy } from 'react'
import { Routes, Route } from 'react-router-dom'

// Registrar-specific pages (usually for scheduling and patient registration)
const SchedulePage = lazy(() => import('@/pages/SchedulePage'))

// Shared pages
const Dashboard = lazy(() => import('@/pages/Dashboard'))
const PatientsPage = lazy(() => import('@/pages/PatientsPage'))
const PatientDetailPage = lazy(() => import('@/pages/PatientDetailPage'))
const ProfilePage = lazy(() => import('@/pages/ProfilePage'))
const SettingsPage = lazy(() => import('@/pages/SettingsPage'))
const NotificationCenter = lazy(() => import('@/pages/Notifications/NotificationCenter'))
const MessagesPage = lazy(() => import('@/pages/MessagesPage'))

export const RegistrarRoutes = () => {
  return (
    <Routes>
      <Route path="dashboard" element={<Dashboard />} />
      <Route path="patients" element={<PatientsPage />} />
      <Route path="patients/:id" element={<PatientDetailPage />} />
      <Route path="schedule" element={<SchedulePage />} />
      <Route path="profile" element={<ProfilePage />} />
      <Route path="settings" element={<SettingsPage />} />
      <Route path="notifications" element={<NotificationCenter />} />
      <Route path="messages" element={<MessagesPage />} />
    </Routes>
  )
}

