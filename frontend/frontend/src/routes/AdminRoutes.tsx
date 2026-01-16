import { lazy } from 'react'
import { Routes, Route, Navigate } from 'react-router-dom'
import { ProtectedRoute } from '@/components/auth/ProtectedRoute'

// Admin-only pages
const AdminPage = lazy(() => import('@/pages/AdminPage'))
const AuditLogPage = lazy(() => import('@/pages/AuditLogPage'))
const TraceViewerPage = lazy(() => import('@/pages/TraceViewerPage'))
const ICD10ManagementPage = lazy(() => import('@/pages/ICD10ManagementPage'))
const QualityControlPage = lazy(() => import('@/pages/QualityControlPage'))
const BillingPage = lazy(() => import('@/pages/BillingPage'))
const DocumentGenerationPage = lazy(() => import('@/pages/DocumentGenerationPage'))
const SocialMonitoringPage = lazy(() => import('@/pages/SocialMonitoringPage'))
const ContractsPage = lazy(() => import('@/pages/ContractsPage'))

// Shared pages (also used by Admin)
const Dashboard = lazy(() => import('@/pages/Dashboard'))
const MyWorkplacePage = lazy(() => import('@/pages/MyWorkplacePage'))
const PatientsPage = lazy(() => import('@/pages/PatientsPage'))
const PatientDetailPage = lazy(() => import('@/pages/PatientDetailPage'))
const StaffPage = lazy(() => import('@/pages/StaffPage'))
const StaffDetailPage = lazy(() => import('@/pages/StaffDetailPage'))
const SchedulePage = lazy(() => import('@/pages/SchedulePage'))
const RoomsPage = lazy(() => import('@/pages/RoomsPage'))
const EquipmentPage = lazy(() => import('@/pages/EquipmentPage'))
const BedsPage = lazy(() => import('@/pages/BedsPage'))
const ReportsAndAnalyticsPage = lazy(() => import('@/pages/ReportsAndAnalyticsPage'))
const PaidServicesReportsPage = lazy(() => import('@/pages/PaidServicesReportsPage'))
const ServicesPage = lazy(() => import('@/pages/ServicesPage'))
const ResourcesPage = lazy(() => import('@/pages/ResourcesPage'))
const DocumentsPage = lazy(() => import('@/pages/DocumentsPage'))
const ProcedureLogPage = lazy(() => import('@/pages/ProcedureLogPage'))
const MobileBrigadesPage = lazy(() => import('@/pages/MobileBrigadesPage'))
const MobileVisitsPage = lazy(() => import('@/pages/MobileVisitsPage'))
const MobileRehabStatisticsPage = lazy(() => import('@/pages/MobileRehabStatisticsPage'))
const VisitReportPage = lazy(() => import('@/pages/VisitReportPage'))
const RouteOptimizationPage = lazy(() => import('@/pages/RouteOptimizationPage'))
const ClinicalPage = lazy(() => import('@/pages/ClinicalPage'))
const ProfilePage = lazy(() => import('@/pages/ProfilePage'))
const SettingsPage = lazy(() => import('@/pages/SettingsPage'))
const NotificationCenter = lazy(() => import('@/pages/Notifications/NotificationCenter'))
const MessagesPage = lazy(() => import('@/pages/MessagesPage'))
const RehabPlanPage = lazy(() => import('@/pages/RehabPlanPage'))

export const AdminRoutes = () => {
  return (
    <Routes>
      <Route path="dashboard" element={<Dashboard />} />
      <Route path="my-workplace" element={<MyWorkplacePage />} />
      <Route path="patients" element={<PatientsPage />} />
      <Route path="patients/:id" element={<PatientDetailPage />} />
      <Route path="staff" element={<StaffPage />} />
      <Route path="staff/:id" element={<StaffDetailPage />} />
      <Route path="schedule" element={<SchedulePage />} />
      <Route path="rooms" element={<RoomsPage />} />
      <Route path="equipment" element={<EquipmentPage />} />
      <Route path="beds" element={<BedsPage />} />
      {/* Analytics Routes - Management roles only */}
      <Route
        path="analytics"
        element={
          <ProtectedRoute requiredRoles={['Admin', 'HeadOfDepartment', 'ChiefPhysician', 'Manager']}>
            <Navigate to="/analytics/operational" replace />
          </ProtectedRoute>
        }
      />
      <Route
        path="analytics/operational"
        element={
          <ProtectedRoute requiredRoles={['Admin', 'HeadOfDepartment', 'ChiefPhysician', 'Manager']}>
            <ReportsAndAnalyticsPage defaultTab="operational" />
          </ProtectedRoute>
        }
      />
      <Route
        path="analytics/clinical"
        element={
          <ProtectedRoute requiredRoles={['Admin', 'HeadOfDepartment', 'ChiefPhysician', 'Manager']}>
            <ReportsAndAnalyticsPage defaultTab="clinical" />
          </ProtectedRoute>
        }
      />
      <Route
        path="analytics/staff"
        element={
          <ProtectedRoute requiredRoles={['Admin', 'HeadOfDepartment', 'ChiefPhysician', 'Manager']}>
            <ReportsAndAnalyticsPage defaultTab="staff" />
          </ProtectedRoute>
        }
      />
      <Route
        path="analytics/financial"
        element={
          <ProtectedRoute requiredRoles={['Admin', 'HeadOfDepartment', 'ChiefPhysician', 'Manager']}>
            <ReportsAndAnalyticsPage defaultTab="financial" />
          </ProtectedRoute>
        }
      />
      <Route
        path="analytics/quality"
        element={
          <ProtectedRoute requiredRoles={['Admin', 'HeadOfDepartment', 'ChiefPhysician', 'Manager']}>
            <QualityControlPage />
          </ProtectedRoute>
        }
      />
      <Route
        path="contracts"
        element={
          <ProtectedRoute requiredRoles={['Admin', 'HeadOfDepartment', 'ChiefPhysician', 'Manager']}>
            <ContractsPage />
          </ProtectedRoute>
        }
      />
      {/* Legacy routes - redirect to new structure */}
      <Route path="reports-analytics" element={<Navigate to="/analytics/operational" replace />} />
      <Route path="paid-services-reports" element={<Navigate to="/analytics/financial" replace />} />
      <Route path="reports" element={<Navigate to="/analytics/operational" replace />} />
      <Route path="services" element={<ServicesPage />} />
      <Route path="resources" element={<ResourcesPage />} />
      <Route path="mobile-brigades" element={<MobileBrigadesPage />} />
      <Route path="mobile-visits" element={<MobileVisitsPage />} />
      <Route path="mobile-visits/:visitId/report" element={<VisitReportPage />} />
      <Route path="route-optimization" element={<RouteOptimizationPage />} />
      <Route path="mobile-rehab-statistics" element={<MobileRehabStatisticsPage />} />
      <Route path="documents" element={<DocumentsPage />} />
      <Route path="procedure-log" element={<ProcedureLogPage />} />
      <Route path="clinical" element={<ClinicalPage />} />
      <Route path="ward-round" element={<Navigate to="/clinical?tab=3" replace />} />
      <Route path="patients/:patientId/clinical" element={<ClinicalPage />} />
      <Route path="rehab-plan/:planId" element={<RehabPlanPage />} />
      <Route path="rehab-plan" element={<RehabPlanPage />} />
      <Route path="profile" element={<ProfilePage />} />
      <Route path="settings" element={<SettingsPage />} />
      <Route path="notifications" element={<NotificationCenter />} />
      <Route path="messages" element={<MessagesPage />} />
      
      {/* Admin-only routes */}
      <Route
        path="admin"
        element={
          <ProtectedRoute requiredRole="Admin">
            <AdminPage />
          </ProtectedRoute>
        }
      />
      <Route path="audit" element={<AuditLogPage />} />
      <Route path="icd10" element={<ICD10ManagementPage />} />
      <Route path="quality-control" element={<QualityControlPage />} />
      <Route path="billing" element={<BillingPage />} />
      <Route path="document-generation" element={<DocumentGenerationPage />} />
      <Route path="social-monitoring" element={<SocialMonitoringPage />} />
      <Route path="contracts" element={<ContractsPage />} />
      <Route
        path="tracing"
        element={
          <ProtectedRoute requiredRole="Admin">
            <TraceViewerPage />
          </ProtectedRoute>
        }
      />
    </Routes>
  )
}

