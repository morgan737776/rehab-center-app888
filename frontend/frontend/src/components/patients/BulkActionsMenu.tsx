import { Menu, MenuItem, ListItemIcon, ListItemText } from '@mui/material'
import DeleteIcon from '@mui/icons-material/Delete'
import DownloadIcon from '@mui/icons-material/Download'
import AssignmentIcon from '@mui/icons-material/Assignment'
import EmailIcon from '@mui/icons-material/Email'

interface BulkActionsMenuProps {
  anchorEl: HTMLElement | null
  open: boolean
  onClose: () => void
  selectedCount: number
}

export const BulkActionsMenu = ({ anchorEl, open, onClose, selectedCount }: BulkActionsMenuProps) => {
  const handleExport = () => {
    // TODO: Реализовать экспорт выбранных пациентов
    alert(`Экспорт ${selectedCount} пациентов`)
    onClose()
  }

  const handleDelete = () => {
    if (window.confirm(`Вы уверены, что хотите удалить ${selectedCount} пациентов?`)) {
      // TODO: Реализовать удаление
      alert(`Удаление ${selectedCount} пациентов`)
      onClose()
    }
  }

  const handleCreateCourse = () => {
    // TODO: Реализовать создание курса для выбранных пациентов
    alert(`Создание курса для ${selectedCount} пациентов`)
    onClose()
  }

  const handleSendEmail = () => {
    // TODO: Реализовать отправку email
    alert(`Отправка email ${selectedCount} пациентам`)
    onClose()
  }

  return (
    <Menu anchorEl={anchorEl} open={open} onClose={onClose}>
      <MenuItem onClick={handleExport}>
        <ListItemIcon>
          <DownloadIcon fontSize="small" />
        </ListItemIcon>
        <ListItemText>Экспортировать выбранные</ListItemText>
      </MenuItem>
      <MenuItem onClick={handleCreateCourse}>
        <ListItemIcon>
          <AssignmentIcon fontSize="small" />
        </ListItemIcon>
        <ListItemText>Создать курс реабилитации</ListItemText>
      </MenuItem>
      <MenuItem onClick={handleSendEmail}>
        <ListItemIcon>
          <EmailIcon fontSize="small" />
        </ListItemIcon>
        <ListItemText>Отправить email</ListItemText>
      </MenuItem>
      <MenuItem onClick={handleDelete} sx={{ color: 'error.main' }}>
        <ListItemIcon>
          <DeleteIcon fontSize="small" color="error" />
        </ListItemIcon>
        <ListItemText>Удалить выбранных</ListItemText>
      </MenuItem>
    </Menu>
  )
}


