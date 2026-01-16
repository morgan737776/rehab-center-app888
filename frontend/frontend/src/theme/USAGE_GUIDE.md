# 🎨 Руководство по использованию современных стилей

## Импорт стилей

```typescript
import { 
  gradients, 
  glassmorphism, 
  animations,
  cardHoverEffects,
  gradientText,
  customScrollbar
} from '@/theme/modernStyles'
```

## Примеры использования

### 1. Карточка с градиентным фоном и анимацией

```tsx
import { Card, CardContent, Typography } from '@mui/material'
import { gradients, animations, cardHoverEffects } from '@/theme/modernStyles'

<Card
  sx={{
    background: gradients.primary,
    color: '#ffffff',
    ...animations.fadeIn,
    ...cardHoverEffects.lift(),
  }}
>
  <CardContent>
    <Typography variant="h5">Заголовок</Typography>
  </CardContent>
</Card>
```

### 2. Кнопка с градиентом

```tsx
import { Button } from '@mui/material'
import { gradients, buttonHoverEffects } from '@/theme/modernStyles'

<Button
  variant="contained"
  sx={{
    background: gradients.primary,
    ...buttonHoverEffects.lift,
  }}
>
  Кнопка
</Button>
```

### 3. Glassmorphism карточка

```tsx
import { Box } from '@mui/material'
import { glassmorphism } from '@/theme/modernStyles'

<Box
  sx={{
    ...glassmorphism(false), // false для светлой темы
    padding: 3,
    borderRadius: 3,
  }}
>
  Контент
</Box>
```

### 4. Градиентный заголовок

```tsx
import { Typography } from '@mui/material'
import { gradients, gradientText } from '@/theme/modernStyles'

<Typography
  variant="h1"
  sx={gradientText(gradients.primary)}
>
  Градиентный заголовок
</Typography>
```

### 5. Карточка с паттерном на фоне

```tsx
import { Card } from '@mui/material'
import { patternBackgrounds, cardHoverEffects } from '@/theme/modernStyles'

<Card
  sx={{
    ...patternBackgrounds.dots(false),
    ...cardHoverEffects.lift(),
    position: 'relative',
  }}
>
  Контент
</Card>
```

### 6. Кастомный скроллбар

```tsx
import { Box } from '@mui/material'
import { customScrollbar } from '@/theme/modernStyles'

<Box
  sx={{
    height: '400px',
    overflow: 'auto',
    ...customScrollbar(false),
  }}
>
  Длинный контент
</Box>
```

### 7. Badge с градиентом

```tsx
import { Box } from '@mui/material'
import { badgeStyles } from '@/theme/modernStyles'

<Box sx={badgeStyles.success}>
  Активно
</Box>
```

## Использование в компонентах

### Пример: Улучшенная карточка статистики

```tsx
import { Card, CardContent, Typography, Box, alpha } from '@mui/material'
import { gradients, animations, cardHoverEffects } from '@/theme/modernStyles'

export const StatCard = ({ title, value, icon }: StatCardProps) => {
  return (
    <Card
      sx={{
        position: 'relative',
        overflow: 'hidden',
        background: `linear-gradient(135deg, ${alpha('#2563eb', 0.05)} 0%, ${alpha('#7c3aed', 0.02)} 100%)`,
        border: '1px solid',
        borderColor: 'divider',
        ...animations.fadeIn,
        ...cardHoverEffects.lift(),
        '&::before': {
          content: '""',
          position: 'absolute',
          top: 0,
          left: 0,
          right: 0,
          height: 3,
          background: gradients.primary,
        },
      }}
    >
      <CardContent>
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 2 }}>
          <Box sx={{ fontSize: '2rem' }}>{icon}</Box>
          <Box>
            <Typography variant="body2" color="text.secondary">
              {title}
            </Typography>
            <Typography variant="h4" fontWeight={700}>
              {value}
            </Typography>
          </Box>
        </Box>
      </CardContent>
    </Card>
  )
}
```

### Пример: Модальное окно с glassmorphism

```tsx
import { Dialog, DialogTitle, DialogContent } from '@mui/material'
import { glassmorphism } from '@/theme/modernStyles'

export const ModernDialog = ({ open, onClose, children }: DialogProps) => {
  return (
    <Dialog
      open={open}
      onClose={onClose}
      PaperProps={{
        sx: {
          ...glassmorphism(false),
          borderRadius: 3,
        },
      }}
    >
      <DialogTitle>Заголовок</DialogTitle>
      <DialogContent>{children}</DialogContent>
    </Dialog>
  )
}
```

## Best Practices

1. **Используйте градиенты экономно** - не переборщите
2. **Анимации должны быть быстрыми** - 0.2-0.3 секунды
3. **Glassmorphism лучше работает на светлых фонах**
4. **Всегда добавляйте focus-visible для доступности**
5. **Используйте spacing систему для консистентности**

## Accessibility (Доступность)

Всегда проверяйте контрастность текста на градиентных фонах:
- Минимум 4.5:1 для обычного текста
- Минимум 3:1 для крупного текста (18px+)

Используйте `focusStyles` для всех интерактивных элементов:

```tsx
import { focusStyles } from '@/theme/modernStyles'

<Button
  sx={{
    ...focusStyles('#2563eb'),
  }}
>
  Кнопка
</Button>
```


