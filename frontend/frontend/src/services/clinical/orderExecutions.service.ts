import { api } from '../api'
import type {
  OrderExecution,
  CreateOrderExecutionDto,
  ExecuteOrderDto,
  OrderExecutionFilterDto,
  BatchExecuteOrderDto,
  BatchExecuteResultDto,
} from '../../types/clinical.types'

const BASE_URL = '/clinical/orderexecutions'

export const orderExecutionsService = {
  /**
   * Получить выполнение назначения по ID
   */
  async getById(id: string): Promise<OrderExecution> {
    const response = await api.get<OrderExecution>(`${BASE_URL}/${id}`)
    return response.data
  },

  /**
   * Получить все выполнения для назначения
   */
  async getByOrderId(orderId: string): Promise<OrderExecution[]> {
    const response = await api.get<OrderExecution[]>(`${BASE_URL}/order/${orderId}`)
    return response.data
  },

  /**
   * Получить лист назначений для медсестры (с фильтрами)
   */
  async getExecutionList(filter: OrderExecutionFilterDto): Promise<OrderExecution[]> {
    const response = await api.get<OrderExecution[]>(`${BASE_URL}/list`, { params: filter })
    return response.data
  },

  /**
   * Создать выполнение назначения
   */
  async create(dto: CreateOrderExecutionDto): Promise<OrderExecution> {
    const response = await api.post<OrderExecution>(BASE_URL, dto)
    return response.data
  },

  /**
   * Отметить выполнение назначения как выполненное
   */
  async execute(id: string, dto?: ExecuteOrderDto): Promise<OrderExecution> {
    const executeDto = dto || { executionId: id, executedByStaffId: '' }
    if (!executeDto.executionId) executeDto.executionId = id
    const response = await api.post<OrderExecution>(`${BASE_URL}/${id}/execute`, executeDto)
    return response.data
  },

  /**
   * Пропустить выполнение назначения
   */
  async skip(id: string, reason?: string): Promise<OrderExecution> {
    const response = await api.post<OrderExecution>(`${BASE_URL}/${id}/skip`, reason)
    return response.data
  },

  /**
   * Отказано пациентом
   */
  async refuse(id: string, reason?: string): Promise<OrderExecution> {
    const response = await api.post<OrderExecution>(`${BASE_URL}/${id}/refuse`, reason)
    return response.data
  },

  /**
   * Массовое выполнение назначений
   */
  async batchExecute(dto: BatchExecuteOrderDto): Promise<BatchExecuteResultDto> {
    const response = await api.post<BatchExecuteResultDto>(`${BASE_URL}/batch-execute`, dto)
    return response.data
  },
}

