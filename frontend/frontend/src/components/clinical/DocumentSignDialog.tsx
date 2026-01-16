import React, { useState, useEffect } from 'react';
import {
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  Alert,
  CircularProgress,
  Box,
  Typography,
  FormControl,
  InputLabel,
  Select,
  MenuItem,
  List,
  ListItem,
  ListItemText,
  Chip,
  Stack,
  Divider,
} from '@mui/material';
import { format } from 'date-fns';
import { ru } from 'date-fns/locale';
import CheckCircleIcon from '@mui/icons-material/CheckCircle';
import WarningIcon from '@mui/icons-material/Warning';
import ErrorIcon from '@mui/icons-material/Error';
import { useCryptoPro } from '@/hooks/useCryptoPro';
import { clinicalDocumentsService } from '@/services/clinical/clinicalDocuments.service';
import type { ClinicalDocument, SignClinicalDocumentDto } from '@/types/clinical.types';
import { ClinicalAlertsModal } from './ClinicalAlertsModal';

interface DocumentSignDialogProps {
  open: boolean;
  document: ClinicalDocument | null;
  onClose: () => void;
  onSigned: () => void;
}

export const DocumentSignDialog: React.FC<DocumentSignDialogProps> = ({
  open,
  document,
  onClose,
  onSigned,
}) => {
  const {
    isAvailable,
    isLoading,
    certificates,
    error: cryptoProError,
    refreshCertificates,
    signHash,
  } = useCryptoPro();

  const [selectedCertificate, setSelectedCertificate] = useState<string>('');
  const [isSigning, setIsSigning] = useState(false);
  const [signError, setSignError] = useState<string | null>(null);
  const [signSuccess, setSignSuccess] = useState(false);
  const [signedDocument, setSignedDocument] = useState<ClinicalDocument | null>(null);
  const [showAlertsModal, setShowAlertsModal] = useState(false);

  // Загружаем сертификаты при открытии диалога
  useEffect(() => {
    if (open && isAvailable) {
      refreshCertificates();
    }
  }, [open, isAvailable, refreshCertificates]);

  // Проверяем, можно ли подписать документ
  const canSign = document && !document.isSigned && isAvailable && !isLoading && selectedCertificate;

  const handleSign = async () => {
    if (!document || !selectedCertificate) {
      return;
    }

    try {
      setIsSigning(true);
      setSignError(null);
      setSignSuccess(false);

      // 1. Получаем хэш документа с сервера (или вычисляем на клиенте)
      // Для подписания требуется получить хэш документа в формате GOST R 34.11-2012
      // В реальной реализации хэш должен вычисляться на сервере с использованием ГОСТ алгоритма
      
      // Временная заглушка: используем текст документа для хэширования
      const documentText = document.textContent || JSON.stringify(document.structuredData);
      
      // Вычисляем хэш документа (в реальной реализации требуется ГОСТ алгоритм)
      // Для демонстрации используем SHA-256, но для ГОСТ требуется CryptoPro
      const encoder = new TextEncoder();
      const data = encoder.encode(documentText);
      const hashBuffer = await crypto.subtle.digest('SHA-256', data);
      const hashArray = Array.from(new Uint8Array(hashBuffer));
      const hashHex = hashArray.map(b => b.toString(16).padStart(2, '0')).join('');
      
      // 2. Подписываем хэш с использованием CryptoPro Extension
      const signResult = await signHash(
        hashHex,
        'GOST R 34.11-2012', // Алгоритм хэширования ГОСТ
        selectedCertificate
      );

      // 3. Отправляем подпись на сервер
      const signDto: SignClinicalDocumentDto = {
        documentId: document.id,
        signedByStaffId: document.staffId, // В реальной реализации должен браться из текущего пользователя
        digitalSignature: signResult.signature, // Base64-encoded подпись
      };

      const signedDoc = await clinicalDocumentsService.sign(document.id, signDto);
      setSignedDocument(signedDoc);

      // Проверяем наличие предупреждений в ответе
      if (signedDoc.warnings && signedDoc.warnings.length > 0) {
        // Показываем модальное окно с предупреждениями
        setShowAlertsModal(true);
        setSignSuccess(false); // Не показываем успех, пока не обработаем предупреждения
      } else {
        // Нет предупреждений - закрываем диалог как обычно
        setSignSuccess(true);
        setTimeout(() => {
          onSigned();
          onClose();
          setSignSuccess(false);
          setSelectedCertificate('');
          setSignedDocument(null);
        }, 2000);
      }
    } catch (error) {
      const errorMessage = error instanceof Error ? error.message : 'Не удалось подписать документ';
      setSignError(errorMessage);
      console.error('Ошибка при подписании документа:', error);
    } finally {
      setIsSigning(false);
    }
  };

  const handleClose = () => {
    if (!isSigning && !showAlertsModal) {
      setSignError(null);
      setSignSuccess(false);
      setSelectedCertificate('');
      setSignedDocument(null);
      onClose();
    }
  };

  const handleAlertsFix = () => {
    // Закрываем модальное окно предупреждений и диалог подписания
    setShowAlertsModal(false);
    setSignedDocument(null);
    onClose();
    // Возвращаем пользователя в редактор (onClose закрывает диалог подписания)
  };

  const handleAlertsIgnore = (reason?: string) => {
    // Игнорируем предупреждения и завершаем подписание
    setShowAlertsModal(false);
    setSignSuccess(true);
    
    // Логируем причину игнорирования (если есть)
    if (reason) {
      console.log('Игнорирование предупреждений с причиной:', reason);
      // TODO: Отправить причину на сервер для аудит-лога
    }
    
    setTimeout(() => {
      onSigned();
      onClose();
      setSignSuccess(false);
      setSelectedCertificate('');
      setSignedDocument(null);
    }, 2000);
  };

  const handleAlertsCancel = () => {
    // Отменяем подписание
    setShowAlertsModal(false);
    setSignedDocument(null);
    setSelectedCertificate('');
    onClose();
  };

  const selectedCert = certificates.find(cert => cert.thumbprint === selectedCertificate);

  return (
    <Dialog open={open} onClose={handleClose} maxWidth="md" fullWidth>
      <DialogTitle>
        <Stack direction="row" spacing={1} alignItems="center">
          <CheckCircleIcon color={document?.isSigned ? 'success' : 'disabled'} />
          <Typography variant="h6">
            {document?.isSigned ? 'Документ подписан' : 'Подписание документа'}
          </Typography>
        </Stack>
      </DialogTitle>

      <DialogContent>
        <Stack spacing={2}>
          {/* Информация о документе */}
          {document && (
            <Box>
              <Typography variant="subtitle2" color="text.secondary">
                Документ
              </Typography>
              <Typography variant="body1" fontWeight="medium">
                {document.title}
              </Typography>
              <Typography variant="caption" color="text.secondary">
                Дата осмотра: {format(new Date(document.examinationDate), 'dd.MM.yyyy HH:mm', { locale: ru })}
              </Typography>
            </Box>
          )}

          <Divider />

          {/* Проверка доступности CryptoPro Extension */}
          {!isAvailable && (
            <Alert severity="warning" icon={<WarningIcon />}>
              <Typography variant="body2" fontWeight="medium">
                CryptoPro Extension не установлен
              </Typography>
              <Typography variant="caption" component="div">
                Для подписания документов требуется установка CryptoPro Extension для браузера.
                <br />
                <a
                  href="https://www.cryptopro.ru/products/cades/extensions"
                  target="_blank"
                  rel="noopener noreferrer"
                >
                  Скачать CryptoPro Extension
                </a>
              </Typography>
            </Alert>
          )}

          {/* Ошибки CryptoPro */}
          {cryptoProError && (
            <Alert severity="error" icon={<ErrorIcon />}>
              {cryptoProError}
            </Alert>
          )}

          {/* Загрузка сертификатов */}
          {isLoading && (
            <Box display="flex" justifyContent="center" alignItems="center" py={2}>
              <CircularProgress size={24} />
              <Typography variant="body2" sx={{ ml: 2 }}>
                Загрузка сертификатов...
              </Typography>
            </Box>
          )}

          {/* Список сертификатов */}
          {isAvailable && !isLoading && certificates.length > 0 && (
            <FormControl fullWidth>
              <InputLabel>Выберите сертификат для подписания</InputLabel>
              <Select
                value={selectedCertificate}
                onChange={(e) => setSelectedCertificate(e.target.value)}
                label="Выберите сертификат для подписания"
                disabled={isSigning || !!document?.isSigned}
              >
                {certificates.map((cert) => (
                  <MenuItem key={cert.thumbprint} value={cert.thumbprint}>
                    <Box>
                      <Typography variant="body2" fontWeight="medium">
                        {cert.commonName || cert.subject}
                      </Typography>
                      <Typography variant="caption" color="text.secondary">
                        {cert.organization}
                        {cert.oid && ` (OID: ${cert.oid})`}
                      </Typography>
                      <Typography variant="caption" color="text.secondary" display="block">
                        Действителен до: {format(cert.validTo, 'dd.MM.yyyy', { locale: ru })}
                      </Typography>
                    </Box>
                  </MenuItem>
                ))}
              </Select>
            </FormControl>
          )}

          {/* Информация о выбранном сертификате */}
          {selectedCert && (
            <Alert severity="info">
              <Typography variant="body2" fontWeight="medium">
                Выбранный сертификат
              </Typography>
              <List dense>
                <ListItem>
                  <ListItemText
                    primary="Владелец"
                    secondary={selectedCert.commonName || selectedCert.subject}
                  />
                </ListItem>
                {selectedCert.organization && (
                  <ListItem>
                    <ListItemText
                      primary="Организация"
                      secondary={selectedCert.organization}
                    />
                  </ListItem>
                )}
                {selectedCert.oid && (
                  <ListItem>
                    <ListItemText
                      primary="OID (ФРМР)"
                      secondary={selectedCert.oid}
                    />
                  </ListItem>
                )}
                <ListItem>
                  <ListItemText
                    primary="Действителен до"
                    secondary={format(selectedCert.validTo, 'dd.MM.yyyy HH:mm', { locale: ru })}
                  />
                </ListItem>
              </List>
            </Alert>
          )}

          {/* Сообщение об отсутствии сертификатов */}
          {isAvailable && !isLoading && certificates.length === 0 && (
            <Alert severity="warning">
              Не найдено доступных сертификатов. Убедитесь, что у вас установлен личный сертификат.
            </Alert>
          )}

          {/* Ошибка при подписании */}
          {signError && (
            <Alert severity="error" icon={<ErrorIcon />}>
              {signError}
            </Alert>
          )}

          {/* Успешное подписание */}
          {signSuccess && (
            <Alert severity="success" icon={<CheckCircleIcon />}>
              Документ успешно подписан!
            </Alert>
          )}

          {/* Уже подписанный документ */}
          {document?.isSigned && (
            <Alert severity="info">
              <Typography variant="body2" fontWeight="medium">
                Документ уже подписан
              </Typography>
              {document.signedAt && (
                <Typography variant="caption" component="div">
                  Дата подписания: {format(new Date(document.signedAt), 'dd.MM.yyyy HH:mm', { locale: ru })}
                </Typography>
              )}
            </Alert>
          )}
        </Stack>
      </DialogContent>

      <DialogActions>
        <Button onClick={handleClose} disabled={isSigning}>
          Отмена
        </Button>
        <Button
          onClick={handleSign}
          variant="contained"
          disabled={!canSign || isSigning}
          startIcon={isSigning ? <CircularProgress size={16} /> : <CheckCircleIcon />}
        >
          {isSigning ? 'Подписание...' : 'Подписать документ'}
        </Button>
      </DialogActions>

      {/* Модальное окно с предупреждениями клинических правил */}
      {signedDocument && (
        <ClinicalAlertsModal
          open={showAlertsModal}
          warnings={signedDocument.warnings || []}
          onFix={handleAlertsFix}
          onIgnoreAndSign={handleAlertsIgnore}
          onCancel={handleAlertsCancel}
        />
      )}
    </Dialog>
  );
};

