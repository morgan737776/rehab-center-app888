export enum ContractType {
  OutpatientChildren = 1, // Нестационар дети
  OutpatientAdults = 2, // Нестационар взрослые
  Mobile = 3, // Мобильная форма реабилитации
  Inpatient = 4, // Стационар
}

export enum ReferralSource {
  MGCR = 1, // МГЦР
  KCMR = 2, // КЦМР
  LZ = 3, // ЛЗ
  ByQuota = 4, // По квоте
}

export enum CourseType {
  Primary = 1, // Первичный
  Repeat = 2, // Повторный
}

export enum DisabilityGroup {
  None = 0, // Нет
  Group1 = 1, // 1 группа
  Group2 = 2, // 2 группа
  Group3 = 3, // 3 группа
  Child = 4, // РИ (Ребенок-инвалид)
}

export enum MobilityMethod {
  Independent = 1, // Самостоятельно
  Wheelchair = 2, // Кресло-коляска
  Walker = 3, // Ходунки
  Cane = 4, // Трость
}

export const ContractTypeLabels: Record<ContractType, string> = {
  [ContractType.OutpatientChildren]: 'Нестационар дети',
  [ContractType.OutpatientAdults]: 'Нестационар взрослые',
  [ContractType.Mobile]: 'Мобильная форма реабилитации',
  [ContractType.Inpatient]: 'Стационар',
}

export const ReferralSourceLabels: Record<ReferralSource, string> = {
  [ReferralSource.MGCR]: 'МГЦР',
  [ReferralSource.KCMR]: 'КЦМР',
  [ReferralSource.LZ]: 'ЛЗ',
  [ReferralSource.ByQuota]: 'По квоте',
}

export const CourseTypeLabels: Record<CourseType, string> = {
  [CourseType.Primary]: 'Первичный',
  [CourseType.Repeat]: 'Повторный',
}

export const DisabilityGroupLabels: Record<DisabilityGroup, string> = {
  [DisabilityGroup.None]: 'нет',
  [DisabilityGroup.Group1]: '1 группа',
  [DisabilityGroup.Group2]: '2 группа',
  [DisabilityGroup.Group3]: '3 группа',
  [DisabilityGroup.Child]: 'РИ',
}

export const MobilityMethodLabels: Record<MobilityMethod, string> = {
  [MobilityMethod.Independent]: 'Самостоятельно',
  [MobilityMethod.Wheelchair]: 'Кресло-коляска',
  [MobilityMethod.Walker]: 'Ходунки',
  [MobilityMethod.Cane]: 'Трость',
}

