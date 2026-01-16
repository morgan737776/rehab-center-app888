// Smart Rehab Core v4.0 - Типы для планирования реабилитации

export enum RehabPlanStatus {
  Active = 0,
  Completed = 1,
  Cancelled = 2,
}

export enum GoalType {
  ShortTerm = 0,
  LongTerm = 1,
}

export enum LinkStrength {
  High = 0,
  Medium = 1,
  Low = 2,
}

export enum SocialRequestType {
  Wheelchair = 0,
  Crutches = 1,
  HomeCare = 2,
  Prosthesis = 3,
  HearingAid = 4,
  VisionAid = 5,
  HousingAdaptation = 6,
  Transportation = 7,
  Other = 99,
}

export enum RequestPriority {
  Low = 0,
  Medium = 1,
  High = 2,
  Urgent = 3,
}

export enum RequestStatus {
  Draft = 0,
  Submitted = 1,
  Approved = 2,
  Rejected = 3,
  Completed = 4,
}

// RehabPlan DTOs
export interface RehabPlanDto {
  id: string;
  rehabilitationCourseId: string;
  encounterId?: string;
  createdByStaffId: string;
  createdByStaffName?: string;
  startDate: string;
  plannedEndDate?: string;
  endDate?: string;
  status: RehabPlanStatus;
  prognosis?: string;
  effectivenessPercentage?: number;
  createdAt: string;
  updatedAt?: string;
  goals: RehabGoalDto[];
}

export interface CreateRehabPlanDto {
  rehabilitationCourseId: string;
  encounterId?: string;
  startDate: string;
  plannedEndDate?: string;
  prognosis?: string;
}

export interface UpdateRehabPlanDto {
  startDate?: string;
  plannedEndDate?: string;
  endDate?: string;
  status?: RehabPlanStatus;
  prognosis?: string;
}

// RehabGoal DTOs
export interface RehabGoalDto {
  id: string;
  rehabPlanId: string;
  icfCodeId: string;
  icfCode: string;
  icfDescription: string;
  icfCategory: string;
  type: GoalType;
  initialValue: number;
  targetValue: number;
  currentValue?: number;
  deadline?: string;
  description?: string;
  isAchieved: boolean;
  achievedDate?: string;
  progressMetricId?: string;
  socialRequestId?: string;
  createdAt: string;
  updatedAt?: string;
}

export interface CreateRehabGoalDto {
  icfCodeId: string;
  type: GoalType;
  initialValue: number;
  targetValue: number;
  deadline?: string;
  description?: string;
  progressMetricId?: string;
}

export interface UpdateRehabGoalDto {
  currentValue?: number;
  deadline?: string;
  description?: string;
  isAchieved?: boolean;
  progressMetricId?: string;
}

// SocialRequest DTOs
export interface SocialRequestDto {
  id: string;
  patientId: string;
  patientName: string;
  rehabGoalId?: string;
  encounterId?: string;
  createdByStaffId: string;
  createdByStaffName: string;
  requestType: SocialRequestType;
  priority: RequestPriority;
  status: RequestStatus;
  description?: string;
  justification?: string;
  notes?: string;
  submittedAt?: string;
  approvedAt?: string;
  approvedByStaffId?: string;
  approvedByStaffName?: string;
  createdAt: string;
  updatedAt?: string;
}

export interface CreateSocialRequestDto {
  patientId: string;
  rehabGoalId?: string;
  encounterId?: string;
  requestType: SocialRequestType;
  priority: RequestPriority;
  description?: string;
  justification?: string;
  notes?: string;
}

export interface UpdateSocialRequestDto {
  requestType?: SocialRequestType;
  priority?: RequestPriority;
  status?: RequestStatus;
  description?: string;
  justification?: string;
  notes?: string;
}

// ICF Suggestion DTOs
export interface IcfSuggestionDto {
  icfCodeId: string;
  code: string;
  description: string;
  category: string;
  strength: LinkStrength;
  clinicalContext?: string;
  usageCount: number;
}

export interface DiagnosisIcfLinkDto {
  id: string;
  icd10CodeId: string;
  icd10Code: string;
  icd10Description: string;
  icfCodeId: string;
  icfCode: string;
  icfDescription: string;
  icfCategory: string;
  strength: LinkStrength;
  clinicalContext?: string;
  usageCount: number;
  lastUsedAt?: string;
}

// RehabCycle DTOs
export enum RehabCycleStatus {
  Active = 1,
  Completed = 2,
  Paused = 3,
  Cancelled = 4,
}

export interface RehabCycleDto {
  id: string;
  rehabilitationCourseId: string;
  patientId: string;
  patientName?: string;
  encounterId?: string;
  shrmScore?: number;
  shrmAssessmentDate?: string;
  shrmAssessedByStaffId?: string;
  shrmAssessedByStaffName?: string;
  icfProfile?: string; // JSON string
  icfProfileDate?: string;
  icfProfileCreatedByStaffId?: string;
  icfProfileCreatedByStaffName?: string;
  startDate: string;
  endDate?: string;
  status: RehabCycleStatus;
  notes?: string;
  rehabPlanId?: string;
  mdtMeetings: MdtMeetingDto[];
  createdAt: string;
  updatedAt?: string;
}

export interface CreateRehabCycleDto {
  rehabilitationCourseId: string;
  patientId: string;
  encounterId?: string;
  shrmScore?: number;
  icfProfile?: string;
  startDate: string;
  endDate?: string;
  notes?: string;
}

export interface UpdateRehabCycleDto {
  shrmScore?: number;
  shrmAssessmentDate?: string;
  icfProfile?: string;
  icfProfileDate?: string;
  endDate?: string;
  status?: RehabCycleStatus;
  notes?: string;
}

// MdtMeeting DTOs
export enum MdtMeetingStatus {
  Draft = 1,
  InProgress = 2,
  Completed = 3,
  Signed = 4,
  Cancelled = 5,
}

export interface MdtMeetingDto {
  id: string;
  rehabCycleId: string;
  encounterId: string;
  protocolNumber: string;
  meetingDate: string;
  participantsJson?: string; // JSON string
  participants: MdtParticipantDto[];
  conclusion?: string;
  recommendations?: string;
  status: MdtMeetingStatus;
  createdByStaffId: string;
  createdByStaffName?: string;
  signedAt?: string;
  signedByStaffId?: string;
  signedByStaffName?: string;
  protocolDocumentId?: string;
  discussedGoalIds: string[];
  createdAt: string;
  updatedAt?: string;
}

export interface MdtParticipantDto {
  staffId: string;
  staffName?: string;
  role?: string; // "Врач", "Медсестра", "Соцработник" и т.д.
  isPresent: boolean;
}

