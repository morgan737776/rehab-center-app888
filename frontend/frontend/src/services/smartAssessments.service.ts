import { api } from './api';
import {
  DocTemplate,
  CreateSmartDocumentDto,
  DocumentAttachment,
  FileUploadResponse,
  AssessmentSpecialty,
  VisitStage,
} from '../types/smartAssessments.types';
import { ClinicalDocument } from '../types/clinical.types';

export const smartAssessmentsService = {
  /**
   * Получить список шаблонов умных осмотров
   */
  async getTemplates(
    specialty?: AssessmentSpecialty,
    visitStage?: VisitStage
  ): Promise<DocTemplate[]> {
    const params = new URLSearchParams();
    if (specialty !== undefined) {
      params.append('specialty', specialty.toString());
    }
    if (visitStage !== undefined) {
      params.append('visitStage', visitStage.toString());
    }

    const response = await api.get<DocTemplate[]>(
      `/clinical/templates/list?${params.toString()}`
    );
    return response.data;
  },

  /**
   * Получить шаблон по ID
   */
  async getTemplate(id: string): Promise<DocTemplate> {
    const response = await api.get<DocTemplate>(`/clinical/templates/${id}`);
    return response.data;
  },

  /**
   * Создать документ из шаблона умного осмотра
   */
  async createFromTemplate(
    dto: CreateSmartDocumentDto
  ): Promise<ClinicalDocument> {
    const response = await api.post<ClinicalDocument>(
      '/clinical/documents/smart-create',
      dto
    );
    return response.data;
  },

  /**
   * Создать полный визит: Encounter + Document из шаблона (BFF Endpoint)
   * Атомарная операция - устраняет race conditions и ускоряет процесс
   */
  async createFullVisit(
    dto: {
      templateId: string;
      patientId: string;
      encounterId?: string;
      structuredData: string;
      attachmentIds?: string[];
    }
  ): Promise<ClinicalDocument> {
    const response = await api.post<ClinicalDocument>(
      '/clinical/documents/smart-create-full-visit',
      {
        templateId: dto.templateId,
        patientId: dto.patientId,
        encounterId: dto.encounterId || undefined,
        structuredData: dto.structuredData,
        attachmentIds: dto.attachmentIds || [],
      }
    );
    return response.data;
  },

  /**
   * Загрузить файл для прикрепления к документу
   */
  async uploadFile(
    file: File,
    category?: string,
    description?: string
  ): Promise<FileUploadResponse> {
    const formData = new FormData();
    formData.append('file', file);
    if (category) {
      formData.append('category', category);
    }
    if (description) {
      formData.append('description', description);
    }

    const response = await api.post<FileUploadResponse>(
      '/files/upload',
      formData,
      {
        headers: {
          'Content-Type': 'multipart/form-data',
        },
      }
    );
    return response.data;
  },

  /**
   * Получить информацию о файле
   */
  async getFileInfo(id: string): Promise<DocumentAttachment> {
    const response = await api.get<DocumentAttachment>(`/files/${id}/info`);
    return response.data;
  },

  /**
   * Удалить файл
   */
  async deleteFile(id: string): Promise<void> {
    await api.delete(`/files/${id}`);
  },

  /**
   * Получить URL для скачивания файла
   */
  getFileUrl(id: string): string {
    return `/api/files/${id}`;
  },

  /**
   * Создать новый шаблон
   */
  async createTemplate(dto: {
    code: string;
    title: string;
    description?: string;
    specialty: AssessmentSpecialty;
    visitStage: VisitStage;
    schema: string;
    printTemplate?: string;
    displayOrder?: number;
  }): Promise<DocTemplate> {
    const response = await api.post<DocTemplate>('/clinical/templates', dto);
    return response.data;
  },

  /**
   * Обновить шаблон
   */
  async updateTemplate(
    id: string,
    dto: {
      title?: string;
      description?: string;
      specialty?: AssessmentSpecialty;
      visitStage?: VisitStage;
      schema?: string;
      printTemplate?: string;
      displayOrder?: number;
    }
  ): Promise<DocTemplate> {
    const response = await api.put<DocTemplate>(`/clinical/templates/${id}`, dto);
    return response.data;
  },

  /**
   * Удалить шаблон
   */
  async deleteTemplate(id: string): Promise<void> {
    await api.delete(`/clinical/templates/${id}`);
  },
};

