import { lazy } from 'react'
import { Routes, Route, Navigate } from 'react-router-dom'

// Doctor-specific pages
const MyWorkplacePage = lazy(() => import('@/pages/MyWorkplacePage'))
const StaffPersonalPage = lazy(() => import('@/pages/StaffPersonalPage'))
const ClinicalPage = lazy(() => import('@/pages/ClinicalPage'))

// Shared pages
const Dashboard = lazy(() => import('@/pages/Dashboard'))
const PatientsPage = lazy(() => import('@/pages/PatientsPage'))
const PatientDetailPage = lazy(() => import('@/pages/PatientDetailPage'))
const SchedulePage = lazy(() => import('@/pages/SchedulePage'))
const ReportsAndAnalyticsPage = lazy(() => import('@/pages/ReportsAndAnalyticsPage'))
const DocumentsPage = lazy(() => import('@/pages/DocumentsPage'))
const ProcedureLogPage = lazy(() => import('@/pages/ProcedureLogPage'))
const ProfilePage = lazy(() => import('@/pages/ProfilePage'))
const SettingsPage = lazy(() => import('@/pages/SettingsPage'))
const NotificationCenter = lazy(() => import('@/pages/Notifications/NotificationCenter'))
const MessagesPage = lazy(() => import('@/pages/MessagesPage'))
const RehabPlanPage = lazy(() => import('@/pages/RehabPlanPage'))
const RehabCyclePage = lazy(() => import('@/pages/RehabCyclePage'))

export const DoctorRoutes = () => {
  return (
    <Routes>
      <Route path="dashboard" element={<Dashboard />} />
      <Route path="my-workplace" element={<MyWorkplacePage />} />
      <Route path="my-schedule" element={<StaffPersonalPage />} />
      <Route path="patients" element={<PatientsPage />} />
      <Route path="patients/:id" element={<PatientDetailPage />} />
      <Route path="schedule" element={<SchedulePage />} />
      <Route path="reports-analytics" element={<ReportsAndAnalyticsPage />} />
      <Route path="reports" element={<Navigate to="/reports-analytics" replace />} />
      <Route path="analytics" element={<Navigate to="/reports-analytics" replace />} />
      <Route path="documents" element={<DocumentsPage />} />
      <Route path="procedure-log" element={<ProcedureLogPage />} />
      <Route path="clinical" element={<ClinicalPage />} />
      <Route path="ward-round" element={<Navigate to="/clinical?tab=3" replace />} />
      <Route path="patients/:patientId/clinical" element={<ClinicalPage />} />
      <Route path="rehab-plan/:planId" element={<RehabPlanPage />} />
      <Route path="rehab-plan" element={<RehabPlanPage />} />
      <Route path="rehab-cycle/:cycleId" element={<RehabCyclePage />} />
      <Route path="profile" element={<ProfilePage />} />
      <Route path="settings" element={<SettingsPage />} />
      <Route path="notifications" element={<NotificationCenter />} />
      <Route path="messages" element={<MessagesPage />} />
    </Routes>
  )
}

