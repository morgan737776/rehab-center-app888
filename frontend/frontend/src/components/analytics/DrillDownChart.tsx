import React, { useState } from 'react'
import {
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  Typography,
  Box,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Paper,
  Chip,
  Grid,
} from '@mui/material'
import { format } from 'date-fns'
import { ru } from 'date-fns/locale'
import CloseIcon from '@mui/icons-material/Close'
import TrendingUpIcon from '@mui/icons-material/TrendingUp'
import TrendingDownIcon from '@mui/icons-material/TrendingDown'

interface DrillDownData {
  id: string
  name: string
  date?: Date
  value: number
  details?: Record<string, any>
}

interface DrillDownChartProps {
  data: DrillDownData[]
  title: string
  onItemClick?: (item: DrillDownData) => void
  columns?: Array<{
    key: string
    label: string
    format?: (value: any) => string
  }>
}

export const DrillDownChart: React.FC<DrillDownChartProps> = ({
  data,
  title,
  onItemClick,
  columns,
}) => {
  const [selectedItem, setSelectedItem] = useState<DrillDownData | null>(null)
  const [open, setOpen] = useState(false)

  const handleClick = (item: DrillDownData) => {
    setSelectedItem(item)
    setOpen(true)
    if (onItemClick) {
      onItemClick(item)
    }
  }

  const handleClose = () => {
    setOpen(false)
    setSelectedItem(null)
  }

  return (
    <>
      <TableContainer component={Paper} variant="outlined">
        <Box sx={{ p: 2, borderBottom: 1, borderColor: 'divider' }}>
          <Typography variant="h6">{title}</Typography>
        </Box>
        <Table size="small">
          <TableHead>
            <TableRow>
              <TableCell>Название</TableCell>
              {columns?.map((col) => (
                <TableCell key={col.key} align="right">
                  {col.label}
                </TableCell>
              ))}
              {!columns && <TableCell align="right">Значение</TableCell>}
              <TableCell align="center">Действия</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {data.slice(0, 10).map((item) => (
              <TableRow
                key={item.id}
                hover
                sx={{ cursor: 'pointer' }}
                onClick={() => handleClick(item)}
              >
                <TableCell>{item.name}</TableCell>
                {columns ? (
                  columns.map((col) => (
                    <TableCell key={col.key} align="right">
                      {col.format
                        ? col.format(item.details?.[col.key] ?? item.value)
                        : item.details?.[col.key] ?? item.value}
                    </TableCell>
                  ))
                ) : (
                  <TableCell align="right">{item.value}</TableCell>
                )}
                <TableCell align="center">
                  <Button size="small" variant="outlined">
                    Подробнее
                  </Button>
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </TableContainer>

      <Dialog open={open} onClose={handleClose} maxWidth="md" fullWidth>
        <DialogTitle>
          <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <Typography variant="h6">Детальная информация</Typography>
            <Button onClick={handleClose} size="small">
              <CloseIcon />
            </Button>
          </Box>
        </DialogTitle>
        <DialogContent>
          {selectedItem && (
            <Grid container spacing={2}>
              <Grid item xs={12}>
                <Typography variant="h6" gutterBottom>
                  {selectedItem.name}
                </Typography>
              </Grid>
              {selectedItem.date && (
                <Grid item xs={12}>
                  <Typography variant="body2" color="text.secondary">
                    Дата: {format(new Date(selectedItem.date), 'dd.MM.yyyy', { locale: ru })}
                  </Typography>
                </Grid>
              )}
              <Grid item xs={12}>
                <Typography variant="body1" gutterBottom>
                  Значение: <strong>{selectedItem.value}</strong>
                </Typography>
              </Grid>
              {selectedItem.details && (
                <Grid item xs={12}>
                  <Typography variant="subtitle2" gutterBottom>
                    Дополнительные данные:
                  </Typography>
                  <TableContainer>
                    <Table size="small">
                      <TableBody>
                        {Object.entries(selectedItem.details).map(([key, value]) => (
                          <TableRow key={key}>
                            <TableCell>{key}</TableCell>
                            <TableCell align="right">{String(value)}</TableCell>
                          </TableRow>
                        ))}
                      </TableBody>
                    </Table>
                  </TableContainer>
                </Grid>
              )}
            </Grid>
          )}
        </DialogContent>
        <DialogActions>
          <Button onClick={handleClose}>Закрыть</Button>
        </DialogActions>
      </Dialog>
    </>
  )
}


