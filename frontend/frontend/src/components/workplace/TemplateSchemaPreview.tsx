import React, { useState, useEffect } from 'react'
import {
  Box,
  FormControl,
  InputLabel,
  Select,
  MenuItem,
  TextField,
  Typography,
  Stack,
} from '@mui/material'

interface TemplateSchemaPreviewProps {
  schema: string
}

export const TemplateSchemaPreview: React.FC<TemplateSchemaPreviewProps> = ({ schema }) => {
  const [formData, setFormData] = useState<Record<string, any>>({})
  const [parsedSchema, setParsedSchema] = useState<any>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    try {
      const parsed = JSON.parse(schema)
      setParsedSchema(parsed)
      setError(null)

      // Инициализируем форму пустыми значениями
      const initialData: Record<string, any> = {}
      const initializeFormData = (obj: any, prefix = '') => {
        if (obj.properties) {
          Object.keys(obj.properties).forEach((key) => {
            const prop = obj.properties[key]
            const fullKey = prefix ? `${prefix}.${key}` : key

            if (prop.type === 'object' && prop.properties) {
              initializeFormData(prop, fullKey)
            } else {
              initialData[fullKey] = prop.defaultProperty ?? (prop.type === 'number' || prop.type === 'integer' ? 0 : '')
            }
          })
        }
      }

      initializeFormData(parsed)
      setFormData(initialData)
    } catch (e: any) {
      setError(e.message)
      setParsedSchema(null)
    }
  }, [schema])

  const handleFieldChange = (fieldPath: string, value: any) => {
    setFormData((prev) => ({
      ...prev,
      [fieldPath]: value,
    }))
  }

  const renderFormFields = (schemaObj: any, prefix = ''): JSX.Element[] => {
    if (!schemaObj.properties) return []

    return Object.keys(schemaObj.properties).map((key) => {
      const prop = schemaObj.properties[key]
      const fullKey = prefix ? `${prefix}.${key}` : key
      const value = formData[fullKey] ?? ''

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
        )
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
        )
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
        )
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
        )
      }

      // Textarea для полей с определенными ключами
      const isTextarea = key.includes('notes') ||
        key.includes('description') ||
        key.includes('complaints') ||
        key.includes('anamnesis') ||
        key.includes('conclusion') ||
        key.includes('recommendations')

      return (
        <TextField
          key={fullKey}
          fullWidth
          multiline={isTextarea}
          rows={isTextarea ? 4 : 1}
          label={prop.title || key}
          value={value}
          onChange={(e) => handleFieldChange(fullKey, e.target.value)}
          sx={{ mb: 2 }}
        />
      )
    })
  }

  if (error) {
    return (
      <Box sx={{ p: 2 }}>
        <Typography variant="body2" color="error">
          Ошибка парсинга JSON Schema: {error}
        </Typography>
      </Box>
    )
  }

  if (!parsedSchema) {
    return (
      <Box sx={{ p: 2 }}>
        <Typography variant="body2" color="text.secondary">
          Введите валидный JSON Schema для предпросмотра
        </Typography>
      </Box>
    )
  }

  return (
    <Box sx={{ p: 2 }}>
      <Stack spacing={2}>
        {renderFormFields(parsedSchema)}
      </Stack>
    </Box>
  )
}

