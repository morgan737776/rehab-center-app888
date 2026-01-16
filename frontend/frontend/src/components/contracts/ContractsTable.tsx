import { useState, useMemo, useEffect, useRef, useCallback } from 'react'
import {
  Box,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Paper,
  IconButton,
  Tooltip,
  TextField,
  InputAdornment,
  Button,
  Chip,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Typography,
  Stack,
  Pagination,
  Alert,
  TableSortLabel,
  Grid,
  Divider,
} from '@mui/material'
import { useQuery, useQueryClient, useMutation } from '@tanstack/react-query'
import EditIcon from '@mui/icons-material/Edit'
import DeleteIcon from '@mui/icons-material/Delete'
import SearchIcon from '@mui/icons-material/Search'
import AddIcon from '@mui/icons-material/Add'
import FileDownloadIcon from '@mui/icons-material/FileDownload'
import VisibilityIcon from '@mui/icons-material/Visibility'
import Menu from '@mui/material/Menu'
import MenuItem from '@mui/material/MenuItem'
import ListItemIcon from '@mui/material/ListItemIcon'
import ListItemText from '@mui/material/ListItemText'
import { contractsService, Contract, CreateContractDto } from '@/services/contracts.service'
import { ContractType, ContractTypeLabels, ReferralSource, ReferralSourceLabels, CourseType, CourseTypeLabels, DisabilityGroup, DisabilityGroupLabels, MobilityMethodLabels } from '@/types/contracts'
import { ContractFormDialog } from './ContractFormDialog'
import { ContractViewDialog } from './ContractViewDialog'
import { LoadingSpinner } from '../common/LoadingSpinner'
import { toast } from '../common/Toast'
import { format } from 'date-fns'
import { ru } from 'date-fns/locale'
import { jsPDF } from 'jspdf'
import { autoTable } from 'jspdf-autotable'
import PictureAsPdfIcon from '@mui/icons-material/PictureAsPdf'

interface ContractsTableProps {
  contractType: ContractType
}

type SortField = 'contractDate' | 'contractNumber' | 'fullName' | 'totalCourses' | 'dateOfBirth'
type SortDirection = 'asc' | 'desc'

export const ContractsTable: React.FC<ContractsTableProps> = ({ contractType }) => {
  const queryClient = useQueryClient()
  const [page, setPage] = useState(1)
  const [pageSize] = useState(100)
  const [search, setSearch] = useState('')
  const [debouncedSearch, setDebouncedSearch] = useState('')
  const searchInputRef = useRef<HTMLInputElement>(null)
  const [formOpen, setFormOpen] = useState(false)
  const [editingContract, setEditingContract] = useState<Contract | null>(null)
  const [deleteConfirmOpen, setDeleteConfirmOpen] = useState(false)
  const [contractToDelete, setContractToDelete] = useState<Contract | null>(null)
  const [viewDialogOpen, setViewDialogOpen] = useState(false)
  const [viewingContract, setViewingContract] = useState<Contract | null>(null)
  const [exportMenuAnchor, setExportMenuAnchor] = useState<null | HTMLElement>(null)
  const [sortField, setSortField] = useState<SortField>('contractDate')
  const [sortDirection, setSortDirection] = useState<SortDirection>('desc')

  // Debounce поиска - задержка 500ms для возможности ввода слова целиком
  useEffect(() => {
    const timer = setTimeout(() => {
      setDebouncedSearch(search)
      setPage(1) // Сбрасываем страницу при новом поиске
    }, 500)

    return () => clearTimeout(timer)
  }, [search])

  // Обработчик для немедленного поиска при нажатии Enter
  const handleSearchSubmit = useCallback(() => {
    setDebouncedSearch(search)
    setPage(1)
  }, [search])

  const { data, isLoading, error, refetch } = useQuery({
    queryKey: ['contracts', contractType, page, pageSize, debouncedSearch],
    queryFn: () => contractsService.getContracts({
      type: contractType,
      search: debouncedSearch || undefined,
      page,
      pageSize,
    }),
    staleTime: 0, // Убираем кэширование для немедленного обновления после изменений
  })

  const createMutation = useMutation({
    mutationFn: (dto: CreateContractDto) => contractsService.createContract(dto),
    onSuccess: async () => {
      // Инвалидируем все запросы, связанные с договорами
      await queryClient.invalidateQueries({ queryKey: ['contracts'] })
      // Принудительно обновляем данные
      await refetch()
      setFormOpen(false)
      toast.success('Договор успешно создан')
    },
    onError: (error: any) => {
      toast.error(error?.response?.data?.message || 'Ошибка при создании договора')
    },
  })

  const updateMutation = useMutation({
    mutationFn: ({ id, dto }: { id: string; dto: CreateContractDto }) =>
      contractsService.updateContract(id, dto),
    onSuccess: async (updatedContract) => {
      // Инвалидируем все запросы, связанные с договорами
      queryClient.invalidateQueries({ queryKey: ['contracts'] })
      // Обновляем кэш напрямую для немедленного отображения
      queryClient.setQueriesData(
        { queryKey: ['contracts'] },
        (oldData: any) => {
          if (!oldData) return oldData
          if (oldData.data) {
            return {
              ...oldData,
              data: oldData.data.map((contract: Contract) =>
                contract.id === updatedContract.id ? updatedContract : contract
              )
            }
          }
          return oldData
        }
      )
      // Принудительно обновляем данные
      await refetch()
      setFormOpen(false)
      setEditingContract(null)
      toast.success('Договор успешно обновлен')
    },
    onError: (error: any) => {
      console.error('Ошибка обновления договора:', error)
      const errorMessage = error?.response?.data?.message || error?.message || 'Ошибка при обновлении договора'
      toast.error(errorMessage)
    },
  })

  const deleteMutation = useMutation({
    mutationFn: (id: string) => contractsService.deleteContract(id),
    onSuccess: async () => {
      // Инвалидируем все запросы, связанные с договорами
      await queryClient.invalidateQueries({ queryKey: ['contracts'] })
      // Принудительно обновляем данные
      await refetch()
      setDeleteConfirmOpen(false)
      setContractToDelete(null)
      toast.success('Договор успешно удален')
    },
    onError: (error: any) => {
      toast.error(error?.response?.data?.message || 'Ошибка при удалении договора')
    },
  })

  const handleAdd = () => {
    setEditingContract(null)
    setFormOpen(true)
  }

  const handleEdit = (contract: Contract) => {
    setEditingContract(contract)
    setFormOpen(true)
  }

  const handleDelete = (contract: Contract) => {
    setContractToDelete(contract)
    setDeleteConfirmOpen(true)
  }

  const handleDeleteConfirm = () => {
    if (contractToDelete) {
      deleteMutation.mutate(contractToDelete.id)
    }
  }

  const handleSubmit = (dto: CreateContractDto) => {
    if (editingContract) {
      updateMutation.mutate({ id: editingContract.id, dto })
    } else {
      createMutation.mutate(dto)
    }
  }

  const handleExport = (exportFormat: 'csv' | 'excel' | 'pdf') => {
    if (!sortedContracts || sortedContracts.length === 0) {
      toast.error('Нет данных для экспорта')
      return
    }

    const headers = [
      '№',
      'Кем направлен',
      'ФИО',
      '№ договора',
      'Дата договора',
      'Курс',
      'Пол',
      'Дата рождения',
      'Возраст',
      'Гр. инвалидности',
      'Основной диагноз',
      'СНИЛС',
      'Телефон основной',
      'Адрес',
      'ИТОГО курсов',
    ]

    const rows = sortedContracts.map((contract) => [
      contract.number?.toString() || '',
      contract.referralSource != null && contract.referralSource > 0
        ? ReferralSourceLabels[contract.referralSource as ReferralSource] || 'не указано'
        : 'не указано',
      contract.fullName,
      contract.contractNumber,
      format(new Date(contract.contractDate), 'dd.MM.yyyy', { locale: ru }),
      contract.courseType != null && contract.courseType > 0
        ? CourseTypeLabels[contract.courseType as CourseType] || 'не указано'
        : 'не указано',
      contract.gender === 0 ? 'М' : 'Ж',
      format(new Date(contract.dateOfBirth), 'dd.MM.yyyy', { locale: ru }),
      contract.age?.toString() || '',
      contract.disabilityGroup !== undefined && contract.disabilityGroup !== null
        ? DisabilityGroupLabels[contract.disabilityGroup as DisabilityGroup] || 'не указано'
        : 'не указано',
      contract.mainDiagnosis || '',
      contract.snils || '',
      contract.primaryPhone || '',
      contract.address || '',
      contract.totalCourses.toString(),
    ])

    const typeLabel = ContractTypeLabels[contractType] || 'contracts'
    const dateStr = format(new Date(), 'yyyy-MM-dd', { locale: ru })

    if (exportFormat === 'pdf') {
      // Создаем временный HTML элемент для правильного рендеринга кириллицы
      const escapeHtml = (text: string) => {
        const div = document.createElement('div')
        div.textContent = text
        return div.innerHTML
      }

      const tableHtml = `
        <!DOCTYPE html>
        <html>
        <head>
          <meta charset="UTF-8">
          <style>
            body { font-family: 'Arial', 'DejaVu Sans', sans-serif; font-size: 8px; margin: 0; padding: 10px; }
            h2 { margin: 0 0 10px 0; font-size: 16px; }
            p { margin: 5px 0; font-size: 10px; }
            table { border-collapse: collapse; width: 100%; font-size: 7px; }
            th { background-color: #4285CA; color: white; font-weight: bold; padding: 4px; text-align: left; border: 1px solid #ddd; }
            td { padding: 3px; border: 1px solid #ddd; }
            tr:nth-child(even) { background-color: #f5f5f5; }
          </style>
        </head>
        <body>
          <h2>Договоры: ${escapeHtml(typeLabel)}</h2>
          <p>Дата экспорта: ${format(new Date(), 'dd.MM.yyyy', { locale: ru })}</p>
          <p>Всего записей: ${sortedContracts.length}</p>
          <table>
            <thead>
              <tr>
                ${headers.map(h => `<th>${escapeHtml(h)}</th>`).join('')}
              </tr>
            </thead>
            <tbody>
              ${rows.map(row => `
                <tr>
                  ${row.map(cell => `<td>${escapeHtml(String(cell))}</td>`).join('')}
                </tr>
              `).join('')}
            </tbody>
          </table>
        </body>
        </html>
      `

      // Создаем временный элемент для рендеринга
      const tempDiv = document.createElement('div')
      tempDiv.style.position = 'absolute'
      tempDiv.style.left = '-9999px'
      tempDiv.style.width = '1200px'
      tempDiv.style.backgroundColor = 'white'
      tempDiv.innerHTML = tableHtml
      document.body.appendChild(tempDiv)

      const doc = new jsPDF('landscape', 'mm', 'a4')
      
      // Используем html метод для правильного отображения кириллицы
      // html2canvas уже установлен как зависимость jsPDF
      doc.html(tempDiv, {
        callback: function (doc) {
          doc.save(`contracts_${typeLabel.replace(/\s+/g, '_')}_${dateStr}.pdf`)
          document.body.removeChild(tempDiv)
          setExportMenuAnchor(null)
          toast.success('Экспорт в PDF выполнен успешно')
        },
        x: 10,
        y: 10,
        width: 277, // ширина A4 landscape в мм (297mm - 20mm margins)
        windowWidth: 1200,
        html2canvas: {
          scale: 0.3,
          useCORS: true,
          letterRendering: true,
          logging: false,
        },
      })
      return
    }

    // CSV/Excel экспорт с правильной кодировкой UTF-8
    const csvContent = [
      headers.join(';'), // Используем точку с запятой для лучшей совместимости с Excel
      ...rows.map((row) => row.map((cell) => {
        const cellStr = String(cell).replace(/"/g, '""')
        return `"${cellStr}"`
      }).join(';')),
    ].join('\n')

    // Правильная кодировка UTF-8 с BOM для Excel
    const BOM = '\uFEFF'
    const blob = new Blob([BOM + csvContent], {
      type: exportFormat === 'csv' 
        ? 'text/csv;charset=utf-8;' 
        : 'application/vnd.ms-excel;charset=utf-8',
      endings: 'native'
    })

    const link = document.createElement('a')
    link.href = URL.createObjectURL(blob)
    const fileName = `contracts_${typeLabel.replace(/\s+/g, '_')}_${dateStr}.${exportFormat === 'csv' ? 'csv' : 'xlsx'}`
    link.download = fileName
    document.body.appendChild(link)
    link.click()
    document.body.removeChild(link)
    URL.revokeObjectURL(link.href)

    setExportMenuAnchor(null)
    toast.success('Экспорт выполнен успешно')
  }

  const contracts = data?.data || []
  const totalPages = data?.totalPages || 1

  // Сортировка данных - должен быть до условных возвратов!
  const sortedContracts = useMemo(() => {
    const sorted = [...contracts]
    sorted.sort((a, b) => {
      let aValue: any
      let bValue: any

      switch (sortField) {
        case 'contractDate':
          aValue = new Date(a.contractDate).getTime()
          bValue = new Date(b.contractDate).getTime()
          break
        case 'contractNumber':
          aValue = a.contractNumber || ''
          bValue = b.contractNumber || ''
          break
        case 'fullName':
          aValue = a.fullName.toLowerCase()
          bValue = b.fullName.toLowerCase()
          break
        case 'totalCourses':
          aValue = a.totalCourses
          bValue = b.totalCourses
          break
        case 'dateOfBirth':
          aValue = new Date(a.dateOfBirth).getTime()
          bValue = new Date(b.dateOfBirth).getTime()
          break
        default:
          return 0
      }

      if (aValue < bValue) return sortDirection === 'asc' ? -1 : 1
      if (aValue > bValue) return sortDirection === 'asc' ? 1 : -1
      return 0
    })
    return sorted
  }, [contracts, sortField, sortDirection])

  const handleSort = (field: SortField) => {
    if (sortField === field) {
      setSortDirection(sortDirection === 'asc' ? 'desc' : 'asc')
    } else {
      setSortField(field)
      setSortDirection('asc')
    }
  }

  if (isLoading) {
    return <LoadingSpinner />
  }

  if (error) {
    return (
      <Alert severity="error">
        Ошибка при загрузке договоров: {(error as Error).message}
      </Alert>
    )
  }

  return (
    <Box>
      <Stack direction="row" spacing={2} sx={{ mb: 3 }} justifyContent="space-between" alignItems="center">
        <TextField
          inputRef={searchInputRef}
          placeholder="Поиск по ФИО, № договора, СНИЛС, телефону..."
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          size="small"
          sx={{ minWidth: 300 }}
          InputProps={{
            startAdornment: (
              <InputAdornment position="start">
                <SearchIcon />
              </InputAdornment>
            ),
          }}
          onKeyDown={(e) => {
            // При нажатии Enter сразу выполняем поиск
            if (e.key === 'Enter') {
              e.preventDefault()
              handleSearchSubmit()
            }
          }}
        />
        <Stack direction="row" spacing={2}>
          <Button
            variant="outlined"
            startIcon={<FileDownloadIcon />}
            onClick={(e) => setExportMenuAnchor(e.currentTarget)}
          >
            Экспорт
          </Button>
          <Button
            variant="contained"
            startIcon={<AddIcon />}
            onClick={handleAdd}
          >
            Добавить договор
          </Button>
        </Stack>
      </Stack>

      <Menu
        anchorEl={exportMenuAnchor}
        open={Boolean(exportMenuAnchor)}
        onClose={() => setExportMenuAnchor(null)}
      >
        <MenuItem onClick={() => handleExport('csv')}>
          <ListItemIcon>
            <FileDownloadIcon fontSize="small" />
          </ListItemIcon>
          <ListItemText>Экспорт в CSV</ListItemText>
        </MenuItem>
        <MenuItem onClick={() => handleExport('excel')}>
          <ListItemIcon>
            <FileDownloadIcon fontSize="small" />
          </ListItemIcon>
          <ListItemText>Экспорт в Excel</ListItemText>
        </MenuItem>
        <MenuItem onClick={() => handleExport('pdf')}>
          <ListItemIcon>
            <PictureAsPdfIcon fontSize="small" />
          </ListItemIcon>
          <ListItemText>Экспорт в PDF</ListItemText>
        </MenuItem>
      </Menu>

      <TableContainer component={Paper} sx={{ maxHeight: '70vh' }}>
        <Table size="small" stickyHeader sx={{ minWidth: 1200 }}>
          <TableHead>
            <TableRow>
              <TableCell>№</TableCell>
              <TableCell>Кем направлен</TableCell>
              <TableCell>
                <TableSortLabel
                  active={sortField === 'fullName'}
                  direction={sortField === 'fullName' ? sortDirection : 'asc'}
                  onClick={() => handleSort('fullName')}
                >
                  ФИО
                </TableSortLabel>
              </TableCell>
              <TableCell>
                <TableSortLabel
                  active={sortField === 'contractNumber'}
                  direction={sortField === 'contractNumber' ? sortDirection : 'asc'}
                  onClick={() => handleSort('contractNumber')}
                >
                  № договора
                </TableSortLabel>
              </TableCell>
              <TableCell>
                <TableSortLabel
                  active={sortField === 'contractDate'}
                  direction={sortField === 'contractDate' ? sortDirection : 'asc'}
                  onClick={() => handleSort('contractDate')}
                >
                  Дата договора
                </TableSortLabel>
              </TableCell>
              <TableCell>Курс</TableCell>
              <TableCell>Пол</TableCell>
              <TableCell>
                <TableSortLabel
                  active={sortField === 'dateOfBirth'}
                  direction={sortField === 'dateOfBirth' ? sortDirection : 'asc'}
                  onClick={() => handleSort('dateOfBirth')}
                >
                  Дата рождения
                </TableSortLabel>
              </TableCell>
              <TableCell>Возраст</TableCell>
              <TableCell>Гр. инвалидности</TableCell>
              <TableCell>
                <TableSortLabel
                  active={sortField === 'totalCourses'}
                  direction={sortField === 'totalCourses' ? sortDirection : 'asc'}
                  onClick={() => handleSort('totalCourses')}
                >
                  ИТОГО курсов
                </TableSortLabel>
              </TableCell>
              <TableCell align="right">Действия</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {sortedContracts.length === 0 ? (
              <TableRow>
                <TableCell colSpan={12} align="center" sx={{ py: 4 }}>
                  <Typography color="text.secondary">
                    Договоры не найдены
                  </Typography>
                </TableCell>
              </TableRow>
            ) : (
              sortedContracts.map((contract) => (
                <TableRow key={contract.id} hover>
                  <TableCell>{contract.number || '-'}</TableCell>
                  <TableCell>
                    <Chip
                      label={
                        contract.referralSource != null && contract.referralSource > 0
                          ? ReferralSourceLabels[contract.referralSource as ReferralSource] || 'не указано'
                          : 'не указано'
                      }
                      size="small"
                    />
                  </TableCell>
                  <TableCell>{contract.fullName}</TableCell>
                  <TableCell>{contract.contractNumber}</TableCell>
                  <TableCell>
                    {format(new Date(contract.contractDate), 'dd.MM.yyyy', { locale: ru })}
                  </TableCell>
                  <TableCell>
                    <Chip
                      label={
                        contract.courseType != null && contract.courseType > 0
                          ? CourseTypeLabels[contract.courseType as CourseType] || 'не указано'
                          : 'не указано'
                      }
                      size="small"
                      color={contract.courseType === 1 ? 'primary' : 'default'}
                    />
                  </TableCell>
                  <TableCell>{contract.gender === 0 ? 'М' : 'Ж'}</TableCell>
                  <TableCell>
                    {format(new Date(contract.dateOfBirth), 'dd.MM.yyyy', { locale: ru })}
                  </TableCell>
                  <TableCell>{contract.age || '-'}</TableCell>
                  <TableCell>
                    {contract.disabilityGroup !== undefined && contract.disabilityGroup !== null
                      ? DisabilityGroupLabels[contract.disabilityGroup as DisabilityGroup] || 'не указано'
                      : 'не указано'}
                  </TableCell>
                  <TableCell>
                    <Typography variant="body2" fontWeight="bold">
                      {contract.totalCourses}
                    </Typography>
                  </TableCell>
                  <TableCell align="right">
                    <Stack direction="row" spacing={1} justifyContent="flex-end">
                      <Tooltip title="Просмотр">
                        <IconButton 
                          size="small" 
                          color="info"
                          onClick={() => {
                            setViewingContract(contract)
                            setViewDialogOpen(true)
                          }}
                        >
                          <VisibilityIcon fontSize="small" />
                        </IconButton>
                      </Tooltip>
                      <Tooltip title="Редактировать">
                        <IconButton size="small" onClick={() => handleEdit(contract)}>
                          <EditIcon fontSize="small" />
                        </IconButton>
                      </Tooltip>
                      <Tooltip title="Удалить">
                        <IconButton
                          size="small"
                          color="error"
                          onClick={() => handleDelete(contract)}
                        >
                          <DeleteIcon fontSize="small" />
                        </IconButton>
                      </Tooltip>
                    </Stack>
                  </TableCell>
                </TableRow>
              ))
            )}
          </TableBody>
        </Table>
      </TableContainer>

      {totalPages > 1 && (
        <Box sx={{ display: 'flex', justifyContent: 'center', mt: 3 }}>
          <Pagination
            count={totalPages}
            page={page}
            onChange={(_, value) => setPage(value)}
            color="primary"
          />
        </Box>
      )}

      <ContractFormDialog
        open={formOpen}
        onClose={() => {
          setFormOpen(false)
          setEditingContract(null)
        }}
        onSubmit={handleSubmit}
        editingContract={editingContract}
        contractType={contractType}
        isSubmitting={createMutation.isPending || updateMutation.isPending}
      />

      <Dialog open={deleteConfirmOpen} onClose={() => setDeleteConfirmOpen(false)}>
        <DialogTitle>Подтверждение удаления</DialogTitle>
        <DialogContent>
          <Typography>
            Вы уверены, что хотите удалить договор <strong>{contractToDelete?.contractNumber}</strong>?
          </Typography>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setDeleteConfirmOpen(false)}>Отмена</Button>
          <Button
            onClick={handleDeleteConfirm}
            color="error"
            variant="contained"
            disabled={deleteMutation.isPending}
          >
            Удалить
          </Button>
        </DialogActions>
      </Dialog>

      {/* Диалог просмотра договора */}
      <ContractViewDialog
        open={viewDialogOpen}
        onClose={() => {
          setViewDialogOpen(false)
          setViewingContract(null)
        }}
        contract={viewingContract}
      />
    </Box>
  )
}

