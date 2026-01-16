import { useState, useEffect, useCallback } from 'react';
import {
  getCryptoProService,
  isCryptoProAvailable,
  type CertificateInfo,
  type SignResult,
  type SignOptions,
  type VerifyResult,
  type ExtensionInfo
} from '@/services/cryptoPro.service';

export interface UseCryptoProReturn {
  /**
   * Доступен ли CryptoPro Extension
   */
  isAvailable: boolean;

  /**
   * Загружается ли информация о расширении
   */
  isLoading: boolean;

  /**
   * Информация о расширении
   */
  extensionInfo: ExtensionInfo | null;

  /**
   * Список доступных сертификатов
   */
  certificates: CertificateInfo[];

  /**
   * Ошибка при работе с CryptoPro
   */
  error: string | null;

  /**
   * Обновить список сертификатов
   */
  refreshCertificates: () => Promise<void>;

  /**
   * Подписать данные
   */
  signData: (
    data: string | ArrayBuffer,
    certificateThumbprint: string,
    options?: SignOptions
  ) => Promise<SignResult>;

  /**
   * Подписать хэш
   */
  signHash: (
    hash: string,
    hashAlgorithm: string,
    certificateThumbprint: string
  ) => Promise<SignResult>;

  /**
   * Проверить подпись
   */
  verifySignature: (
    data: string | ArrayBuffer,
    signature: string
  ) => Promise<VerifyResult>;
}

/**
 * Хук для работы с CryptoPro Extension
 */
export const useCryptoPro = (): UseCryptoProReturn => {
  const [isAvailable, setIsAvailable] = useState(false);
  const [isLoading, setIsLoading] = useState(true);
  const [extensionInfo, setExtensionInfo] = useState<ExtensionInfo | null>(null);
  const [certificates, setCertificates] = useState<CertificateInfo[]>([]);
  const [error, setError] = useState<string | null>(null);

  const cryptoProService = getCryptoProService();

  // Проверка доступности CryptoPro при монтировании
  useEffect(() => {
    const checkAvailability = async () => {
      try {
        setIsLoading(true);
        setError(null);

        const available = cryptoProService.isAvailable();
        setIsAvailable(available);

        if (available) {
          // Получаем информацию о расширении
          const info = await cryptoProService.getExtensionInfo();
          setExtensionInfo(info);

          // Загружаем список сертификатов
          await refreshCertificates();
        } else {
          setError('CryptoPro Extension не установлен. Установите CryptoPro Extension для браузера.');
        }
      } catch (err) {
        const errorMessage = err instanceof Error ? err.message : 'Неизвестная ошибка';
        setError(errorMessage);
        console.error('Ошибка при проверке CryptoPro Extension:', err);
      } finally {
        setIsLoading(false);
      }
    };

    checkAvailability();
  }, []);

  // Обновление списка сертификатов
  const refreshCertificates = useCallback(async () => {
    if (!isAvailable) {
      return;
    }

    try {
      setError(null);
      const certs = await cryptoProService.getCertificates();
      setCertificates(certs);
    } catch (err) {
      const errorMessage = err instanceof Error ? err.message : 'Не удалось загрузить сертификаты';
      setError(errorMessage);
      console.error('Ошибка при загрузке сертификатов:', err);
    }
  }, [isAvailable, cryptoProService]);

  // Подписание данных
  const signData = useCallback(
    async (
      data: string | ArrayBuffer,
      certificateThumbprint: string,
      options?: SignOptions
    ): Promise<SignResult> => {
      if (!isAvailable) {
        throw new Error('CryptoPro Extension не доступен');
      }

      try {
        setError(null);
        return await cryptoProService.signData(data, certificateThumbprint, options);
      } catch (err) {
        const errorMessage = err instanceof Error ? err.message : 'Не удалось подписать данные';
        setError(errorMessage);
        throw err;
      }
    },
    [isAvailable, cryptoProService]
  );

  // Подписание хэша
  const signHash = useCallback(
    async (
      hash: string,
      hashAlgorithm: string,
      certificateThumbprint: string
    ): Promise<SignResult> => {
      if (!isAvailable) {
        throw new Error('CryptoPro Extension не доступен');
      }

      try {
        setError(null);
        return await cryptoProService.signHash(hash, hashAlgorithm, certificateThumbprint);
      } catch (err) {
        const errorMessage = err instanceof Error ? err.message : 'Не удалось подписать хэш';
        setError(errorMessage);
        throw err;
      }
    },
    [isAvailable, cryptoProService]
  );

  // Проверка подписи
  const verifySignature = useCallback(
    async (
      data: string | ArrayBuffer,
      signature: string
    ): Promise<VerifyResult> => {
      if (!isAvailable) {
        throw new Error('CryptoPro Extension не доступен');
      }

      try {
        setError(null);
        return await cryptoProService.verifySignature(data, signature);
      } catch (err) {
        const errorMessage = err instanceof Error ? err.message : 'Не удалось проверить подпись';
        setError(errorMessage);
        return {
          isValid: false,
          errorMessage
        };
      }
    },
    [isAvailable, cryptoProService]
  );

  return {
    isAvailable,
    isLoading,
    extensionInfo,
    certificates,
    error,
    refreshCertificates,
    signData,
    signHash,
    verifySignature
  };
};

