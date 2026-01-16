// Типы для системы умных осмотров (Smart Assessments)

export enum AssessmentSpecialty {
  RehabDoctor = 1,           // Врач ФРМ
  Logopedist = 2,            // Логопед
  Psychologist = 3,          // Психолог
  Ergotherapist = 4,         // Эрготерапевт
  PhysicalTherapist = 5,     // Физический терапевт
  Nurse = 6,                 // Медсестра
  Orthopedist = 7,           // Травматолог-ортопед
  Neurologist = 8,           // Невролог
  Therapist = 9,             // Терапевт
  Pediatrician = 10,         // Педиатр
  Cardiologist = 11,         // Кардиолог
  Pulmonologist = 12,        // Пульмонолог
  Endocrinologist = 13,      // Эндокринолог
  Rheumatologist = 14,       // Ревматолог
  Ophthalmologist = 15,      // Офтальмолог
  Otolaryngologist = 16,     // Оториноларинголог
  Urologist = 17,            // Уролог
  Gynecologist = 18,         // Гинеколог
  Psychiatrist = 19,         // Психиатр
  Nutritionist = 20,         // Диетолог
  SocialWorker = 21,         // Социальный работник
  Other = 99,                // Другое
}

export enum VisitStage {
  Initial = 1,
  FollowUp = 2,
  Discharge = 3
}

export interface DocTemplate {
  id: string;
  code: string;
  title: string;
  description?: string;
  specialty: AssessmentSpecialty;
  visitStage: VisitStage;
  schema: string; // JSON Schema
  printTemplate?: string;
  displayOrder: number;
}

export interface CreateSmartDocumentDto {
  templateId: string;
  encounterId: string;
  structuredData: string; // JSON string
  attachmentIds?: string[];
}

export interface CreateFullVisitDto {
  templateId: string;
  patientId: string;
  encounterId?: string;
  structuredData: string;
  attachmentIds?: string[];
}

export interface DocumentAttachment {
  id: string;
  fileName: string;
  originalFileName: string;
  fileType: string;
  fileSize: number;
  fileUrl: string;
  storagePath: string;
  category?: string;
  description?: string;
  uploadedAt: string;
  uploadedBy: {
    id: string;
    name: string;
  };
  clinicalDocumentId?: string;
}

export interface FileUploadResponse {
  id: string;
  fileName: string;
  fileSize: number;
  mimeType: string;
  fileUrl: string;
  storagePath: string;
  category?: string;
  description?: string;
}

