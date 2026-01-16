import { useQuery } from '@tanstack/react-query'
import { featureFlagsService } from '@/services/featureFlags.service'

/**
 * Хук для проверки, включен ли Feature Flag
 * @param flagName - Имя флага
 * @returns { enabled: boolean, isLoading: boolean }
 */
export const useFeatureFlag = (flagName: string) => {
  const { data, isLoading, error } = useQuery({
    queryKey: ['featureFlag', flagName],
    queryFn: () => featureFlagsService.check(flagName),
    staleTime: 5 * 60 * 1000, // 5 минут
    cacheTime: 10 * 60 * 1000, // 10 минут
    retry: 1,
  })

  return {
    enabled: data ?? false,
    isLoading,
    error,
  }
}

/**
 * Хук для получения всех Feature Flags
 * @returns { flags: FeatureFlag[], isLoading: boolean }
 */
export const useFeatureFlags = () => {
  const { data, isLoading, error } = useQuery({
    queryKey: ['featureFlags'],
    queryFn: () => featureFlagsService.getAll(),
    staleTime: 5 * 60 * 1000, // 5 минут
    cacheTime: 10 * 60 * 1000, // 10 минут
    retry: 1,
  })

  return {
    flags: data ?? [],
    isLoading,
    error,
  }
}


