import React, { useState } from 'react'
import {
  Box,
  Typography,
  Button,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Paper,
  Chip,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  TextField,
  Grid,
  Card,
  CardContent,
  IconButton,
  Menu,
  MenuItem,
  Alert,
  Stack,
  Tabs,
  Tab,
  Autocomplete,
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { billingService, InvoiceDto, PaymentDto, CreateInvoiceDto, CreatePaymentDto } from '@/services/billing.service'
import { patientsService } from '@/services/patients.service'
import { appointmentsService } from '@/services/appointments.service'
import { format } from 'date-fns'
import { ru } from 'date-fns/locale'
import AddIcon from '@mui/icons-material/Add'
import ReceiptIcon from '@mui/icons-material/Receipt'
import PaymentIcon from '@mui/icons-material/Payment'
import MoreVertIcon from '@mui/icons-material/MoreVert'
import DownloadIcon from '@mui/icons-material/Download'
import PrintIcon from '@mui/icons-material/Print'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import WarningIcon from '@mui/icons-material/Warning'
import ErrorIcon from '@mui/icons-material/Error'
import RefreshIcon from '@mui/icons-material/Refresh'
import FilterListIcon from '@mui/icons-material/FilterList'

const BillingPage = () => {
  const queryClient = useQueryClient()
  const [tabValue, setTabValue] = useState(0)
  const [invoiceDialogOpen, setInvoiceDialogOpen] = useState(false)
  const [paymentDialogOpen, setPaymentDialogOpen] = useState(false)
  const [selectedInvoice, setSelectedInvoice] = useState<InvoiceDto | null>(null)
  const [filterPatientId, setFilterPatientId] = useState<string>('')
  const [filterStatus, setFilterStatus] = useState<string>('')

  const { data: invoices = [], isLoading } = useQuery({
    queryKey: ['invoices', filterPatientId, filterStatus],
    queryFn: () => billingService.getInvoices({
      patientId: filterPatientId || undefined,
      status: filterStatus || undefined,
    }),
  })

  const { data: patients = [] } = useQuery({
    queryKey: ['patients'],
    queryFn: () => patientsService.getAll(),
  })

  const issueInvoiceMutation = useMutation({
    mutationFn: (id: string) => billingService.issueInvoice(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['invoices'] })
    },
  })

  const createPaymentMutation = useMutation({
    mutationFn: (dto: CreatePaymentDto) => billingService.createPayment(dto),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['invoices'] })
      setPaymentDialogOpen(false)
      setSelectedInvoice(null)
    },
  })

  const getStatusColor = (status: string) => {
    switch (status) {
      case 'Paid': return 'success'
      case 'PartiallyPaid': return 'info'
      case 'Issued': return 'warning'
      case 'Overdue': return 'error'
      case 'Draft': return 'default'
      default: return 'default'
    }
  }

  const getStatusLabel = (status: string) => {
    const labels: Record<string, string> = {
      Draft: 'Черновик',
      Issued: 'Выставлен',
      PartiallyPaid: 'Частично оплачен',
      Paid: 'Оплачен',
      Overdue: 'Просрочен',
      Cancelled: 'Отменён',
      Refunded: 'Возвращён',
    }
    return labels[status] || status
  }

  const totalInvoices = invoices.length
  const totalAmount = invoices.reduce((sum, inv) => sum + inv.totalAmount, 0)
  const paidAmount = invoices.reduce((sum, inv) => sum + inv.paidAmount, 0)
  const overdueCount = invoices.filter(inv => inv.isOverdue).length

  return (
    <Box>
      {/* Header */}
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3, flexWrap: 'wrap', gap: 2 }}>
        <Typography variant="h4">Биллинг и финансы</Typography>
        <Stack direction="row" spacing={1}>
          <Button
            variant="contained"
            startIcon={<AddIcon />}
            onClick={() => setInvoiceDialogOpen(true)}
            size="small"
          >
            Создать счёт
          </Button>
          <IconButton onClick={() => queryClient.invalidateQueries({ queryKey: ['invoices'] })}>
            <RefreshIcon />
          </IconButton>
        </Stack>
      </Box>

      {/* Statistics */}
      <Grid container spacing={3} sx={{ mb: 3 }}>
        <Grid item xs={12} sm={6} md={3}>
          <Card>
            <CardContent>
              <Typography variant="caption" color="text.secondary">
                Всего счетов
              </Typography>
              <Typography variant="h5">{totalInvoices}</Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} sm={6} md={3}>
          <Card>
            <CardContent>
              <Typography variant="caption" color="text.secondary">
                Общая сумма
              </Typography>
              <Typography variant="h5">{totalAmount.toFixed(2)} ₽</Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} sm={6} md={3}>
          <Card>
            <CardContent>
              <Typography variant="caption" color="text.secondary">
                Оплачено
              </Typography>
              <Typography variant="h5" color="success.main">
                {paidAmount.toFixed(2)} ₽
              </Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} sm={6} md={3}>
          <Card>
            <CardContent>
              <Typography variant="caption" color="text.secondary">
                Просрочено
              </Typography>
              <Typography variant="h5" color="error.main">
                {overdueCount}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
      </Grid>

      {/* Filters */}
      <Paper sx={{ p: 2, mb: 3 }}>
        <Grid container spacing={2}>
          <Grid item xs={12} md={6}>
            <Autocomplete
              size="small"
              options={patients}
              getOptionLabel={(option) => `${option.lastName} ${option.firstName}`}
              value={patients.find(p => p.id === filterPatientId) || null}
              onChange={(_, value) => setFilterPatientId(value?.id || '')}
              renderInput={(params) => <TextField {...params} label="Пациент" />}
            />
          </Grid>
          <Grid item xs={12} md={6}>
            <TextField
              fullWidth
              size="small"
              select
              label="Статус"
              value={filterStatus}
              onChange={(e) => setFilterStatus(e.target.value)}
              SelectProps={{ native: true }}
            >
              <option value="">Все статусы</option>
              <option value="Draft">Черновик</option>
              <option value="Issued">Выставлен</option>
              <option value="PartiallyPaid">Частично оплачен</option>
              <option value="Paid">Оплачен</option>
              <option value="Overdue">Просрочен</option>
            </TextField>
          </Grid>
        </Grid>
      </Paper>

      {/* Invoices Table */}
      <TableContainer component={Paper}>
        <Table>
          <TableHead>
            <TableRow>
              <TableCell>Номер счёта</TableCell>
              <TableCell>Пациент</TableCell>
              <TableCell>Дата выставления</TableCell>
              <TableCell>Срок оплаты</TableCell>
              <TableCell>Сумма</TableCell>
              <TableCell>Оплачено</TableCell>
              <TableCell>Остаток</TableCell>
              <TableCell>Статус</TableCell>
              <TableCell align="center">Действия</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {isLoading ? (
              <TableRow>
                <TableCell colSpan={9} align="center">
                  Загрузка...
                </TableCell>
              </TableRow>
            ) : invoices.length === 0 ? (
              <TableRow>
                <TableCell colSpan={9} align="center">
                  <Alert severity="info">Счета не найдены</Alert>
                </TableCell>
              </TableRow>
            ) : (
              invoices.map((invoice) => (
                <TableRow key={invoice.id} hover>
                  <TableCell>
                    <Typography variant="body2" fontWeight="bold">
                      {invoice.invoiceNumber}
                    </Typography>
                  </TableCell>
                  <TableCell>{invoice.patientName}</TableCell>
                  <TableCell>
                    {format(new Date(invoice.issueDate), 'dd.MM.yyyy', { locale: ru })}
                  </TableCell>
                  <TableCell>
                    <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5 }}>
                      {format(new Date(invoice.dueDate), 'dd.MM.yyyy', { locale: ru })}
                      {invoice.isOverdue && <ErrorIcon color="error" fontSize="small" />}
                    </Box>
                  </TableCell>
                  <TableCell>{invoice.totalAmount.toFixed(2)} ₽</TableCell>
                  <TableCell color="success.main">
                    {invoice.paidAmount.toFixed(2)} ₽
                  </TableCell>
                  <TableCell>
                    <Typography
                      variant="body2"
                      color={invoice.remainingAmount > 0 ? 'error.main' : 'success.main'}
                    >
                      {invoice.remainingAmount.toFixed(2)} ₽
                    </Typography>
                  </TableCell>
                  <TableCell>
                    <Chip
                      label={getStatusLabel(invoice.status)}
                      color={getStatusColor(invoice.status) as any}
                      size="small"
                    />
                  </TableCell>
                  <TableCell align="center">
                    <Stack direction="row" spacing={0.5} justifyContent="center">
                      {invoice.status === 'Draft' && (
                        <IconButton
                          size="small"
                          onClick={() => issueInvoiceMutation.mutate(invoice.id)}
                          title="Выставить счёт"
                        >
                          <CheckCircleIcon fontSize="small" />
                        </IconButton>
                      )}
                      {invoice.remainingAmount > 0 && (
                        <IconButton
                          size="small"
                          onClick={() => {
                            setSelectedInvoice(invoice)
                            setPaymentDialogOpen(true)
                          }}
                          title="Добавить платёж"
                        >
                          <PaymentIcon fontSize="small" color="primary" />
                        </IconButton>
                      )}
                      <IconButton size="small" title="Скачать">
                        <DownloadIcon fontSize="small" />
                      </IconButton>
                      <IconButton size="small" title="Печать">
                        <PrintIcon fontSize="small" />
                      </IconButton>
                    </Stack>
                  </TableCell>
                </TableRow>
              ))
            )}
          </TableBody>
        </Table>
      </TableContainer>

      {/* Create Payment Dialog */}
      <PaymentDialog
        open={paymentDialogOpen}
        onClose={() => {
          setPaymentDialogOpen(false)
          setSelectedInvoice(null)
        }}
        invoice={selectedInvoice}
        onSubmit={(dto) => createPaymentMutation.mutate(dto)}
        isLoading={createPaymentMutation.isPending}
      />
    </Box>
  )
}

interface PaymentDialogProps {
  open: boolean
  onClose: () => void
  invoice: InvoiceDto | null
  onSubmit: (dto: CreatePaymentDto) => void
  isLoading: boolean
}

const PaymentDialog: React.FC<PaymentDialogProps> = ({ open, onClose, invoice, onSubmit, isLoading }) => {
  const [formData, setFormData] = useState<CreatePaymentDto>({
    invoiceId: invoice?.id || '',
    paymentType: 'Cash',
    amount: invoice?.remainingAmount || 0,
    autoProcess: true,
  })

  React.useEffect(() => {
    if (invoice) {
      setFormData({
        invoiceId: invoice.id,
        paymentType: 'Cash',
        amount: invoice.remainingAmount,
        autoProcess: true,
      })
    }
  }, [invoice])

  const handleSubmit = () => {
    if (formData.amount > 0 && formData.invoiceId) {
      onSubmit(formData)
    }
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="sm" fullWidth>
      <DialogTitle>Добавить платёж</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ mt: 1 }}>
          <TextField
            fullWidth
            label="Сумма платежа"
            type="number"
            value={formData.amount}
            onChange={(e) => setFormData({ ...formData, amount: parseFloat(e.target.value) || 0 })}
            InputProps={{
              endAdornment: <Typography>₽</Typography>,
            }}
          />
          <TextField
            fullWidth
            select
            label="Тип платежа"
            value={formData.paymentType}
            onChange={(e) => setFormData({ ...formData, paymentType: e.target.value })}
            SelectProps={{ native: true }}
          >
            <option value="Cash">Наличные</option>
            <option value="BankCard">Банковская карта</option>
            <option value="BankTransfer">Банковский перевод</option>
            <option value="OnlinePayment">Онлайн-платёж</option>
            <option value="Insurance">Страховка/ОМС</option>
            <option value="Other">Другое</option>
          </TextField>
          <TextField
            fullWidth
            label="ID транзакции (если есть)"
            value={formData.transactionId || ''}
            onChange={(e) => setFormData({ ...formData, transactionId: e.target.value || undefined })}
          />
          <TextField
            fullWidth
            multiline
            rows={2}
            label="Примечания"
            value={formData.notes || ''}
            onChange={(e) => setFormData({ ...formData, notes: e.target.value || undefined })}
          />
          {invoice && (
            <Alert severity="info">
              Остаток к оплате: {invoice.remainingAmount.toFixed(2)} ₽
            </Alert>
          )}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Отмена</Button>
        <Button
          variant="contained"
          onClick={handleSubmit}
          disabled={isLoading || formData.amount <= 0}
        >
          {isLoading ? 'Обработка...' : 'Добавить платёж'}
        </Button>
      </DialogActions>
    </Dialog>
  )
}

export default BillingPage


