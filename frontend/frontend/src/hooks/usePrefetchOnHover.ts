import { useQueryClient } from '@tanstack/react-query'
import { patientsService } from '@/services/patients.service'
import { staffService } from '@/services/staff.service'
import { appointmentsService } from '@/services/appointments.service'

/**
 * Хук для prefetch данных при наведении на карточки
 * Предзагружает детальные данные при наведении мыши
 */
export function usePrefetchOnHover() {
  const queryClient = useQueryClient()

  /**
   * Prefetch детальных данных пациента при наведении
   */
  const prefetchPatient = (patientId: string) => {
    queryClient.prefetchQuery({
      queryKey: ['patient', patientId],
      queryFn: () => patientsService.getById(patientId),
      staleTime: 30000, // 30 секунд
    })
  }

  /**
   * Prefetch детальных данных сотрудника при наведении
   */
  const prefetchStaff = (staffId: string) => {
    queryClient.prefetchQuery({
      queryKey: ['staff', staffId],
      queryFn: () => staffService.getById(staffId),
      staleTime: 30000, // 30 секунд
    })
  }

  /**
   * Prefetch детальных данных назначения при наведении
   */
  const prefetchAppointment = (appointmentId: string) => {
    queryClient.prefetchQuery({
      queryKey: ['appointment', appointmentId],
      queryFn: () => appointmentsService.getById(appointmentId),
      staleTime: 30000, // 30 секунд
    })
  }

  return {
    prefetchPatient,
    prefetchStaff,
    prefetchAppointment,
  }
}

