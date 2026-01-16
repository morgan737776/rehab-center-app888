import { useState, useEffect } from 'react';
import {
  Box,
  Button,
  Card,
  CardContent,
  FormControl,
  InputLabel,
  MenuItem,
  Select,
  TextField,
  Typography,
  Stack,
  Alert,
  CircularProgress,
  Chip,
  IconButton,
  Paper,
  Divider,
} from '@mui/material';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import {
  smartAssessmentsService,
} from '@/services/smartAssessments.service';
import {
  DocTemplate,
  AssessmentSpecialty,
  VisitStage,
  CreateSmartDocumentDto,
  FileUploadResponse,
} from '@/types/smartAssessments.types';
import DeleteIcon from '@mui/icons-material/Delete';
import CloudUploadIcon from '@mui/icons-material/CloudUpload';
import AttachFileIcon from '@mui/icons-material/AttachFile';

interface SmartAssessmentFormProps {
  encounterId: string;
  onSuccess?: () => void;
  onCancel?: () => void;
}

const SPECIALTY_LABELS: Record<AssessmentSpecialty, string> = {
  [AssessmentSpecialty.RehabDoctor]: 'Врач ФРМ',
  [AssessmentSpecialty.Logopedist]: 'Логопед',
  [AssessmentSpecialty.Psychologist]: 'Психолог',
  [AssessmentSpecialty.Ergotherapist]: 'Эрготерапевт',
  [AssessmentSpecialty.PhysicalTherapist]: 'Физический терапевт',
  [AssessmentSpecialty.Nurse]: 'Медсестра',
};

const VISIT_STAGE_LABELS: Record<VisitStage, string> = {
  [VisitStage.Initial]: 'Первичный',
  [VisitStage.FollowUp]: 'Повторный',
  [VisitStage.Discharge]: 'Заключительный',
};

export function SmartAssessmentForm({
  encounterId,
  onSuccess,
  onCancel,
}: SmartAssessmentFormProps) {
  const [selectedTemplateId, setSelectedTemplateId] = useState<string>('');
  const [formData, setFormData] = useState<Record<string, any>>({});
  const [attachments, setAttachments] = useState<FileUploadResponse[]>([]);
  const [uploading, setUploading] = useState(false);
  const queryClient = useQueryClient();

  // Загружаем список шаблонов
  const { data: templates, isLoading: templatesLoading, error: templatesError } = useQuery({
    queryKey: ['smartAssessmentTemplates'],
    queryFn: () => smartAssessmentsService.getTemplates(),
    retry: 2,
  });

  // Загружаем выбранный шаблон
  const { data: selectedTemplate } = useQuery({
    queryKey: ['smartAssessmentTemplate', selectedTemplateId],
    queryFn: () => smartAssessmentsService.getTemplate(selectedTemplateId),
    enabled: !!selectedTemplateId,
  });

  // Мутация для создания документа
  const createDocumentMutation = useMutation({
    mutationFn: (dto: CreateSmartDocumentDto) =>
      smartAssessmentsService.createFromTemplate(dto),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['clinicalDocuments'] });
      queryClient.invalidateQueries({ queryKey: ['encounters'] });
      onSuccess?.();
    },
  });

  // Парсим JSON Schema и генерируем поля формы
  useEffect(() => {
    if (selectedTemplate?.schema) {
      try {
        const schema = JSON.parse(selectedTemplate.schema);
        // Инициализируем форму пустыми значениями
        const initialData: Record<string, any> = {};
        
        // Рекурсивно обходим свойства схемы
        const initializeFormData = (obj: any, prefix = '') => {
          if (obj.properties) {
            Object.keys(obj.properties).forEach((key) => {
              const prop = obj.properties[key];
              const fullKey = prefix ? `${prefix}.${key}` : key;
              
              if (prop.type === 'object' && prop.properties) {
                initializeFormData(prop, fullKey);
              } else {
                initialData[fullKey] = prop.defaultProperty || '';
              }
            });
          }
        };
        
        initializeFormData(schema);
        setFormData(initialData);
      } catch (error) {
        console.error('Ошибка парсинга схемы:', error);
      }
    }
  }, [selectedTemplate]);

  const handleTemplateChange = (templateId: string) => {
    setSelectedTemplateId(templateId);
    setFormData({});
    setAttachments([]);
  };

  const handleFieldChange = (fieldPath: string, value: any) => {
    setFormData((prev) => ({
      ...prev,
      [fieldPath]: value,
    }));
  };

  const handleFileUpload = async (event: React.ChangeEvent<HTMLInputElement>) => {
    const file = event.target.files?.[0];
    if (!file) return;

    setUploading(true);
    try {
      const response = await smartAssessmentsService.uploadFile(file);
      setAttachments((prev) => [...prev, response]);
    } catch (error) {
      console.error('Ошибка загрузки файла:', error);
      alert('Ошибка при загрузке файла');
    } finally {
      setUploading(false);
      // Сбрасываем input
      event.target.value = '';
    }
  };

  const handleRemoveAttachment = (id: string) => {
    setAttachments((prev) => prev.filter((a) => a.id !== id));
  };

  const handleSubmit = async () => {
    if (!selectedTemplateId) {
      alert('Выберите шаблон');
      return;
    }

    // Преобразуем плоскую структуру formData в вложенную структуру
    const nestedData: Record<string, any> = {};
    Object.keys(formData).forEach((key) => {
      const keys = key.split('.');
      let current = nestedData;
      for (let i = 0; i < keys.length - 1; i++) {
        if (!current[keys[i]]) {
          current[keys[i]] = {};
        }
        current = current[keys[i]];
      }
      current[keys[keys.length - 1]] = formData[key];
    });

    const dto: CreateSmartDocumentDto = {
      templateId: selectedTemplateId,
      encounterId,
      structuredData: JSON.stringify(nestedData),
      attachmentIds: attachments.map((a) => a.id),
    };

    createDocumentMutation.mutate(dto);
  };

  // Рекурсивная функция для рендеринга полей формы
  const renderFormFields = (schema: any, prefix = ''): JSX.Element[] => {
    if (!schema.properties) return [];

    return Object.keys(schema.properties).map((key) => {
      const prop = schema.properties[key];
      const fullKey = prefix ? `${prefix}.${key}` : key;
      const value = formData[fullKey] || '';

      if (prop.type === 'object' && prop.properties) {
        return (
          <Box key={fullKey} sx={{ mb: 3 }}>
            <Typography variant="h6" sx={{ mb: 2, fontWeight: 600 }}>
              {prop.title || key}
            </Typography>
            <Box sx={{ pl: 2 }}>
              {renderFormFields(prop, fullKey)}
            </Box>
          </Box>
        );
      }

      if (prop.enumValues && prop.enumValues.length > 0) {
        return (
          <FormControl key={fullKey} fullWidth sx={{ mb: 2 }}>
            <InputLabel>{prop.title || key}</InputLabel>
            <Select
              value={value}
              label={prop.title || key}
              onChange={(e) => handleFieldChange(fullKey, e.target.value)}
            >
              {prop.enumValues.map((option: string) => (
                <MenuItem key={option} value={option}>
                  {option}
                </MenuItem>
              ))}
            </Select>
          </FormControl>
        );
      }

      if (prop.type === 'boolean') {
        return (
          <FormControl key={fullKey} fullWidth sx={{ mb: 2 }}>
            <InputLabel>{prop.title || key}</InputLabel>
            <Select
              value={value ? 'true' : 'false'}
              label={prop.title || key}
              onChange={(e) => handleFieldChange(fullKey, e.target.value === 'true')}
            >
              <MenuItem value="true">Да</MenuItem>
              <MenuItem value="false">Нет</MenuItem>
            </Select>
          </FormControl>
        );
      }

      if (prop.type === 'integer' || prop.type === 'number') {
        return (
          <TextField
            key={fullKey}
            fullWidth
            type="number"
            label={prop.title || key}
            value={value}
            onChange={(e) => handleFieldChange(fullKey, parseFloat(e.target.value) || 0)}
            sx={{ mb: 2 }}
            inputProps={{
              min: prop.minimum,
              max: prop.maximum,
            }}
          />
        );
      }

      return (
        <TextField
          key={fullKey}
          fullWidth
          multiline={prop.type === 'string' && (key.includes('notes') || key.includes('description') || key.includes('conclusion') || key.includes('recommendations'))}
          rows={prop.type === 'string' && (key.includes('notes') || key.includes('description') || key.includes('conclusion') || key.includes('recommendations')) ? 4 : 1}
          label={prop.title || key}
          value={value}
          onChange={(e) => handleFieldChange(fullKey, e.target.value)}
          sx={{ mb: 2 }}
        />
      );
    });
  };

  if (templatesLoading) {
    return (
      <Box display="flex" justifyContent="center" p={3}>
        <CircularProgress />
      </Box>
    );
  }

  if (templatesError) {
    return (
      <Alert severity="error" sx={{ m: 2 }}>
        Ошибка при загрузке шаблонов: {templatesError instanceof Error ? templatesError.message : 'Неизвестная ошибка'}
      </Alert>
    );
  }

  if (!templates || templates.length === 0) {
    return (
      <Alert severity="info" sx={{ m: 2 }}>
        Шаблоны умных осмотров не найдены. Обратитесь к администратору.
      </Alert>
    );
  }

  return (
    <Card>
      <CardContent>
        <Typography variant="h5" gutterBottom>
          Создать умный осмотр
        </Typography>

        <Stack spacing={3} sx={{ mt: 2 }}>
          {/* Выбор шаблона */}
          <FormControl fullWidth>
            <InputLabel>Шаблон осмотра</InputLabel>
            <Select
              value={selectedTemplateId}
              label="Шаблон осмотра"
              onChange={(e) => handleTemplateChange(e.target.value)}
            >
              {templates?.map((template) => (
                <MenuItem key={template.id} value={template.id}>
                  {template.title} ({SPECIALTY_LABELS[template.specialty]} - {VISIT_STAGE_LABELS[template.visitStage]})
                </MenuItem>
              ))}
            </Select>
          </FormControl>

          {selectedTemplate && (
            <>
              {selectedTemplate.description && (
                <Alert severity="info">{selectedTemplate.description}</Alert>
              )}

              <Divider />

              {/* Форма на основе схемы */}
              <Box>
                <Typography variant="h6" gutterBottom>
                  Заполните данные осмотра
                </Typography>
                {selectedTemplate.schema && (
                  <Box sx={{ mt: 2 }}>
                    {(() => {
                      try {
                        const schema = JSON.parse(selectedTemplate.schema);
                        return renderFormFields(schema);
                      } catch (error) {
                        return (
                          <Alert severity="error">
                            Ошибка парсинга схемы шаблона
                          </Alert>
                        );
                      }
                    })()}
                  </Box>
                )}
              </Box>

              <Divider />

              {/* Загрузка файлов */}
              <Box>
                <Typography variant="h6" gutterBottom>
                  Вложения (файлы)
                </Typography>
                <Stack spacing={2} sx={{ mt: 2 }}>
                  <Button
                    variant="outlined"
                    component="label"
                    startIcon={<CloudUploadIcon />}
                    disabled={uploading}
                  >
                    {uploading ? 'Загрузка...' : 'Загрузить файл'}
                    <input
                      type="file"
                      hidden
                      onChange={handleFileUpload}
                      accept=".pdf,.jpg,.jpeg,.png,.dicom,.dcm"
                    />
                  </Button>

                  {attachments.length > 0 && (
                    <Paper variant="outlined" sx={{ p: 2 }}>
                      <Stack spacing={1}>
                        {attachments.map((attachment) => (
                          <Box
                            key={attachment.id}
                            display="flex"
                            alignItems="center"
                            justifyContent="space-between"
                            sx={{ p: 1, bgcolor: 'background.default', borderRadius: 1 }}
                          >
                            <Box display="flex" alignItems="center" gap={1}>
                              <AttachFileIcon />
                              <Typography variant="body2">
                                {attachment.fileName}
                              </Typography>
                              <Chip
                                label={`${(attachment.fileSize / 1024).toFixed(1)} KB`}
                                size="small"
                              />
                            </Box>
                            <IconButton
                              size="small"
                              onClick={() => handleRemoveAttachment(attachment.id)}
                            >
                              <DeleteIcon />
                            </IconButton>
                          </Box>
                        ))}
                      </Stack>
                    </Paper>
                  )}
                </Stack>
              </Box>

              {/* Кнопки действий */}
              <Stack direction="row" spacing={2} justifyContent="flex-end">
                {onCancel && (
                  <Button variant="outlined" onClick={onCancel}>
                    Отмена
                  </Button>
                )}
                <Button
                  variant="contained"
                  onClick={handleSubmit}
                  disabled={createDocumentMutation.isPending}
                >
                  {createDocumentMutation.isPending ? (
                    <>
                      <CircularProgress size={20} sx={{ mr: 1 }} />
                      Создание...
                    </>
                  ) : (
                    'Создать документ'
                  )}
                </Button>
              </Stack>

              {createDocumentMutation.isError && (
                <Alert severity="error">
                  Ошибка при создании документа: {createDocumentMutation.error?.message || 'Неизвестная ошибка'}
                </Alert>
              )}
            </>
          )}
        </Stack>
      </CardContent>
    </Card>
  );
}

