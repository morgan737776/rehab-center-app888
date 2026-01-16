/**
 * Medical Event Bus - Централизованная система событий для синхронизации между модулями
 * 
 * Использует паттерн Observer для мгновенной синхронизации данных между:
 * - My Workplace (Мой кабинет)
 * - Clinical (Клиника)
 * - EMK (Электронная медицинская карта)
 * 
 * Это решает проблему "тормозов" и "нестыковок" при создании документов.
 */

type EventCallback<T = any> = (data: T) => void | Promise<void>;

interface EventMap {
  DOCUMENT_CREATED: { documentId: string; patientId: string; encounterId?: string };
  DOCUMENT_UPDATED: { documentId: string; patientId: string };
  DOCUMENT_SIGNED: { documentId: string; patientId: string };
  DOCUMENT_DELETED: { documentId: string; patientId: string };
  ENCOUNTER_STARTED: { encounterId: string; patientId: string };
  ENCOUNTER_UPDATED: { encounterId: string; patientId: string };
  ENCOUNTER_SIGNED: { encounterId: string; patientId: string };
  PATIENT_UPDATED: { patientId: string };
  TEMPLATE_USED: { templateId: string; documentId: string; patientId: string };
}

class MedicalEventBus {
  private listeners: Map<keyof EventMap, Set<EventCallback>> = new Map();

  /**
   * Подписаться на событие
   */
  on<K extends keyof EventMap>(
    event: K,
    callback: EventCallback<EventMap[K]>
  ): () => void {
    if (!this.listeners.has(event)) {
      this.listeners.set(event, new Set());
    }

    const callbacks = this.listeners.get(event)!;
    callbacks.add(callback);

    // Возвращаем функцию отписки
    return () => {
      callbacks.delete(callback);
      if (callbacks.size === 0) {
        this.listeners.delete(event);
      }
    };
  }

  /**
   * Отписаться от события
   */
  off<K extends keyof EventMap>(
    event: K,
    callback: EventCallback<EventMap[K]>
  ): void {
    const callbacks = this.listeners.get(event);
    if (callbacks) {
      callbacks.delete(callback);
      if (callbacks.size === 0) {
        this.listeners.delete(event);
      }
    }
  }

  /**
   * Отправить событие (синхронно)
   */
  emit<K extends keyof EventMap>(event: K, data: EventMap[K]): void {
    const callbacks = this.listeners.get(event);
    if (callbacks) {
      callbacks.forEach((callback) => {
        try {
          callback(data);
        } catch (error) {
          console.error(`[MedicalEventBus] Ошибка в обработчике события ${event}:`, error);
        }
      });
    }
  }

  /**
   * Отправить событие (асинхронно)
   */
  async emitAsync<K extends keyof EventMap>(event: K, data: EventMap[K]): Promise<void> {
    const callbacks = this.listeners.get(event);
    if (callbacks) {
      const promises = Array.from(callbacks).map(async (callback) => {
        try {
          await callback(data);
        } catch (error) {
          console.error(`[MedicalEventBus] Ошибка в обработчике события ${event}:`, error);
        }
      });
      await Promise.all(promises);
    }
  }

  /**
   * Подписаться на событие один раз
   */
  once<K extends keyof EventMap>(
    event: K,
    callback: EventCallback<EventMap[K]>
  ): () => void {
    const wrappedCallback: EventCallback<EventMap[K]> = (data) => {
      callback(data);
      this.off(event, wrappedCallback);
    };
    return this.on(event, wrappedCallback);
  }

  /**
   * Очистить все подписки для события
   */
  clear(event?: keyof EventMap): void {
    if (event) {
      this.listeners.delete(event);
    } else {
      this.listeners.clear();
    }
  }

  /**
   * Получить количество подписчиков на событие
   */
  listenerCount(event: keyof EventMap): number {
    return this.listeners.get(event)?.size || 0;
  }
}

// Экспортируем singleton экземпляр
export const medicalEventBus = new MedicalEventBus();

// Экспортируем типы для использования в компонентах
export type { EventMap, EventCallback };

