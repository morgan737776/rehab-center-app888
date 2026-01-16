import { useQuery, useQueryClient } from '@tanstack/react-query'
import { queryConfig } from '../config/queryClientConfig'
import { staffService } from '../services/staff.service'
import { servicesService } from '../services/services.service'
import { patientsService } from '../services/patients.service'
import { resourcesService } from '../services/resources.service'
import { icd10Service } from '../services/icd10.service'
import { dictionariesService } from '../services/dictionaries.service'

/**
 * Хуки для работы со справочными данными с оптимизированным кэшированием
 * Используют длительное кэширование (1 час) так как справочники редко меняются
 */

export function useStaffList(activeOnly = false, excludeAdmins = false, excludeFromSchedule = false) {
  return useQuery({
    queryKey: ['staff', activeOnly, excludeAdmins, excludeFromSchedule],
    queryFn: () => staffService.getAll(undefined, activeOnly, excludeAdmins, excludeFromSchedule),
    ...queryConfig.lists,
  })
}

export function useServicesList() {
  return useQuery({
    queryKey: ['services'],
    queryFn: () => servicesService.getAll(),
    ...queryConfig.lists,
  })
}

export function usePatientsList() {
  return useQuery({
    queryKey: ['patients'],
    queryFn: () => patientsService.getAll(),
    ...queryConfig.lists,
  })
}

export function useResourcesList() {
  return useQuery({
    queryKey: ['resources'],
    queryFn: () => resourcesService.getAll(),
    ...queryConfig.lists,
  })
}

/**
 * Справочники - длительное кэширование (1 час)
 */
export function useICD10Codes(search?: string, limit = 20) {
  return useQuery({
    queryKey: ['icd10', search, limit],
    queryFn: () => icd10Service.search(search, limit),
    ...queryConfig.dictionaries,
  })
}

export function useICFCodes(search?: string, page = 1, pageSize = 50) {
  return useQuery({
    queryKey: ['icf', search, page, pageSize],
    queryFn: () => dictionariesService.getICFCodes(search, page, pageSize),
    ...queryConfig.dictionaries,
  })
}

/**
 * Prefetch справочников для быстрой загрузки
 */
export function usePrefetchReferenceData() {
  const queryClient = useQueryClient()

  return {
    prefetchStaff: () => {
      queryClient.prefetchQuery({
        queryKey: ['staff', true],
        queryFn: () => staffService.getAll(undefined, true),
        ...queryConfig.lists,
      })
    },
    prefetchServices: () => {
      queryClient.prefetchQuery({
        queryKey: ['services'],
        queryFn: () => servicesService.getAll(),
        ...queryConfig.lists,
      })
    },
    prefetchResources: () => {
      queryClient.prefetchQuery({
        queryKey: ['resources'],
        queryFn: () => resourcesService.getAll(),
        ...queryConfig.lists,
      })
    },
    prefetchICD10: () => {
      queryClient.prefetchQuery({
        queryKey: ['icd10', undefined, 20],
        queryFn: () => icd10Service.search(undefined, 20),
        ...queryConfig.dictionaries,
      })
    },
  }
}

