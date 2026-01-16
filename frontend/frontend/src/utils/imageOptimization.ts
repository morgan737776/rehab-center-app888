/**
 * Утилиты для оптимизации изображений на клиенте
 * Сжатие, изменение размера и конвертация в оптимальный формат
 */

export interface ImageCompressionOptions {
  maxWidth?: number
  maxHeight?: number
  quality?: number
  outputFormat?: 'image/jpeg' | 'image/png' | 'image/webp'
}

const DEFAULT_OPTIONS: Required<ImageCompressionOptions> = {
  maxWidth: 1920,
  maxHeight: 1920,
  quality: 0.85,
  outputFormat: 'image/jpeg',
}

/**
 * Сжимает изображение с изменением размера и качества
 */
export const compressImage = async (
  file: File,
  options: ImageCompressionOptions = {}
): Promise<File> => {
  const opts = { ...DEFAULT_OPTIONS, ...options }

  return new Promise((resolve, reject) => {
    const reader = new FileReader()
    
    reader.onload = (e) => {
      const img = new Image()
      
      img.onload = () => {
        const canvas = document.createElement('canvas')
        let width = img.width
        let height = img.height

        // Вычисляем новые размеры с сохранением пропорций
        if (width > opts.maxWidth || height > opts.maxHeight) {
          const ratio = Math.min(opts.maxWidth / width, opts.maxHeight / height)
          width = Math.round(width * ratio)
          height = Math.round(height * ratio)
        }

        canvas.width = width
        canvas.height = height

        const ctx = canvas.getContext('2d')
        if (!ctx) {
          reject(new Error('Не удалось создать canvas context'))
          return
        }

        // Рисуем изображение на canvas
        ctx.drawImage(img, 0, 0, width, height)

        // Конвертируем в blob с нужным качеством
        canvas.toBlob(
          (blob) => {
            if (!blob) {
              reject(new Error('Не удалось создать blob'))
              return
            }

            // Определяем расширение файла
            const extension = opts.outputFormat === 'image/png' ? '.png' 
                            : opts.outputFormat === 'image/webp' ? '.webp' 
                            : '.jpg'

            const compressedFile = new File(
              [blob],
              file.name.replace(/\.[^/.]+$/, '') + extension,
              { 
                type: opts.outputFormat, 
                lastModified: Date.now() 
              }
            )
            resolve(compressedFile)
          },
          opts.outputFormat,
          opts.quality
        )
      }
      
      img.onerror = () => reject(new Error('Ошибка загрузки изображения'))
      img.src = e.target?.result as string
    }
    
    reader.onerror = () => reject(new Error('Ошибка чтения файла'))
    reader.readAsDataURL(file)
  })
}

/**
 * Проверяет, нужно ли сжимать изображение
 */
export const shouldCompressImage = (file: File, maxSizeMB: number = 2): boolean => {
  const maxSizeBytes = maxSizeMB * 1024 * 1024
  return file.size > maxSizeBytes || !file.type.startsWith('image/')
}

/**
 * Получает оптимальные настройки сжатия в зависимости от размера файла
 */
export const getOptimalCompressionOptions = (file: File): ImageCompressionOptions => {
  const sizeMB = file.size / (1024 * 1024)
  
  if (sizeMB > 5) {
    // Очень большие файлы - агрессивное сжатие
    return {
      maxWidth: 1280,
      maxHeight: 1280,
      quality: 0.75,
      outputFormat: 'image/jpeg',
    }
  } else if (sizeMB > 2) {
    // Большие файлы - умеренное сжатие
    return {
      maxWidth: 1600,
      maxHeight: 1600,
      quality: 0.8,
      outputFormat: 'image/jpeg',
    }
  } else {
    // Средние файлы - легкое сжатие
    return {
      maxWidth: 1920,
      maxHeight: 1920,
      quality: 0.85,
      outputFormat: 'image/jpeg',
    }
  }
}


