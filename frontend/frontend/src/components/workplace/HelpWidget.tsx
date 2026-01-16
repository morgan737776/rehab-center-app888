import React from 'react'
import {
  Paper,
  Typography,
  Box,
  Stack,
  Button,
  List,
  ListItem,
  ListItemIcon,
  ListItemText,
  Divider,
  alpha,
  useTheme,
} from '@mui/material'
import HelpIcon from '@mui/icons-material/Help'
import BookIcon from '@mui/icons-material/Book'
import VideoLibraryIcon from '@mui/icons-material/VideoLibrary'
import SupportAgentIcon from '@mui/icons-material/SupportAgent'
import ArticleIcon from '@mui/icons-material/Article'
import SchoolIcon from '@mui/icons-material/School'

export const HelpWidget = () => {
  const theme = useTheme()

  const helpResources = [
    {
      title: 'Документация',
      icon: <BookIcon />,
      description: 'Руководство пользователя и техническая документация',
      action: 'Открыть',
    },
    {
      title: 'Видеоуроки',
      icon: <VideoLibraryIcon />,
      description: 'Обучающие видео по работе с системой',
      action: 'Смотреть',
    },
    {
      title: 'FAQ',
      icon: <ArticleIcon />,
      description: 'Часто задаваемые вопросы и ответы',
      action: 'Открыть',
    },
    {
      title: 'Обучение',
      icon: <SchoolIcon />,
      description: 'Курсы и тренинги для пользователей',
      action: 'Записаться',
    },
  ]

  return (
    <Paper
      elevation={2}
      sx={{
        p: 2.5,
        height: '100%',
        borderRadius: 2,
        background: `linear-gradient(135deg, ${alpha(theme.palette.info.main, 0.05)} 0%, ${alpha(
          theme.palette.background.paper,
          1
        )} 100%)`,
      }}
    >
      <Stack direction="row" alignItems="center" spacing={1} sx={{ mb: 2 }}>
        <HelpIcon color="info" />
        <Typography variant="h6" fontWeight={700}>
          Помощь и поддержка
        </Typography>
      </Stack>

      <List sx={{ p: 0 }}>
        {helpResources.map((resource, index) => (
          <React.Fragment key={resource.title}>
            <ListItem
              sx={{
                px: 0,
                py: 1.5,
                '&:hover': {
                  backgroundColor: alpha(theme.palette.primary.main, 0.05),
                  borderRadius: 1,
                },
              }}
            >
              <ListItemIcon sx={{ minWidth: 40, color: theme.palette.info.main }}>
                {resource.icon}
              </ListItemIcon>
              <ListItemText
                primary={
                  <Typography variant="subtitle2" fontWeight={600}>
                    {resource.title}
                  </Typography>
                }
                secondary={
                  <Typography variant="body2" color="text.secondary">
                    {resource.description}
                  </Typography>
                }
              />
              <Button
                size="small"
                variant="outlined"
                sx={{ ml: 2 }}
                onClick={() => {
                  // TODO: Implement navigation to help resources
                  console.log(`Opening ${resource.title}`)
                }}
              >
                {resource.action}
              </Button>
            </ListItem>
            {index < helpResources.length - 1 && <Divider />}
          </React.Fragment>
        ))}
      </List>

      <Box sx={{ mt: 3, pt: 2, borderTop: 1, borderColor: 'divider' }}>
        <Button
          fullWidth
          variant="contained"
          startIcon={<SupportAgentIcon />}
          onClick={() => {
            // TODO: Implement support contact
            console.log('Contacting support')
          }}
          sx={{
            background: `linear-gradient(135deg, ${theme.palette.info.main}, ${theme.palette.info.dark})`,
            '&:hover': {
              background: `linear-gradient(135deg, ${theme.palette.info.dark}, ${theme.palette.info.main})`,
            },
          }}
        >
          Связаться с поддержкой
        </Button>
      </Box>
    </Paper>
  )
}



