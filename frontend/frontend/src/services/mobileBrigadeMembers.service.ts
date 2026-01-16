import { api } from './api'

export interface MobileBrigadeMemberDto {
  id: string
  mobileBrigadeId: string
  staffId: string
  staffName: string
  staffPosition: string
  role: string
  isActive: boolean
  startDate: string
  endDate?: string
  notes?: string
}

export interface AddBrigadeMemberDto {
  mobileBrigadeId: string
  staffId: string
  role: string
  startDate?: string
  endDate?: string
  notes?: string
}

export interface UpdateBrigadeMemberDto {
  role?: string
  isActive?: boolean
  startDate?: string
  endDate?: string
  notes?: string
}

export const mobileBrigadeMembersService = {
  /**
   * Получить участников бригады
   */
  async getBrigadeMembers(brigadeId: string): Promise<MobileBrigadeMemberDto[]> {
    try {
      const response = await api.get<MobileBrigadeMemberDto[]>(
        `/mobile-brigade-members/brigade/${brigadeId}`
      )
      return response.data
    } catch (error: any) {
      console.error('Ошибка получения участников бригады:', error)
      throw error
    }
  },

  /**
   * Добавить участника в бригаду
   */
  async addMember(dto: AddBrigadeMemberDto): Promise<{
    id: string
    mobileBrigadeId: string
    staffId: string
    role: string
    isActive: boolean
  }> {
    try {
      const response = await api.post<
        {
          id: string
          mobileBrigadeId: string
          staffId: string
          role: string
          isActive: boolean
        },
        { data: AddBrigadeMemberDto }
      >('/mobile-brigade-members', dto)
      return response.data
    } catch (error: any) {
      console.error('Ошибка добавления участника в бригаду:', error)
      throw error
    }
  },

  /**
   * Удалить участника из бригады
   */
  async removeMember(memberId: string): Promise<void> {
    try {
      await api.delete(`/mobile-brigade-members/${memberId}`)
    } catch (error: any) {
      console.error('Ошибка удаления участника из бригады:', error)
      throw error
    }
  },

  /**
   * Обновить информацию об участнике
   */
  async updateMember(
    memberId: string,
    dto: UpdateBrigadeMemberDto
  ): Promise<MobileBrigadeMemberDto> {
    try {
      const response = await api.put<MobileBrigadeMemberDto>(
        `/mobile-brigade-members/${memberId}`,
        dto
      )
      return response.data
    } catch (error: any) {
      console.error('Ошибка обновления участника бригады:', error)
      throw error
    }
  },
}






