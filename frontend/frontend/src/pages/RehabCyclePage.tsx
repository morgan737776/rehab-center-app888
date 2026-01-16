import React from 'react';
import { useParams, useSearchParams, useNavigate } from 'react-router-dom';
import {
  Box,
  Container,
  Typography,
  Paper,
  Grid,
  Button,
  Alert,
  Breadcrumbs,
  Link as MuiLink,
  Tabs,
  Tab,
  Divider,
} from '@mui/material';
import ArrowBackIcon from '@mui/icons-material/ArrowBack';
import { useQuery } from '@tanstack/react-query';
import { rehabCyclesService } from '@/services/rehabCycles.service';
import { ShrmCalculator } from '@/components/rehab/ShrmCalculator';
import { MdtConsole } from '@/components/rehab/MdtConsole';
import { LoadingSpinner } from '@/components/common/LoadingSpinner';
import { RehabCycleDto, RehabCycleStatus } from '@/types/rehab';

interface TabPanelProps {
  children?: React.ReactNode;
  index: number;
  value: number;
}

function TabPanel(props: TabPanelProps) {
  const { children, value, index, ...other } = props;

  return (
    <div
      role="tabpanel"
      hidden={value !== index}
      id={`rehab-cycle-tabpanel-${index}`}
      aria-labelledby={`rehab-cycle-tab-${index}`}
      {...other}
    >
      {value === index && <Box sx={{ py: 3 }}>{children}</Box>}
    </div>
  );
}

export default function RehabCyclePage() {
  const { cycleId } = useParams<{ cycleId: string }>();
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();
  const [activeTab, setActiveTab] = React.useState(0);

  const patientId = searchParams.get('patientId') || undefined;
  const courseId = searchParams.get('courseId') || undefined;

  // Загрузка эпизода реабилитации
  const { data: cycle, isLoading, error } = useQuery<RehabCycleDto>({
    queryKey: ['rehabCycle', cycleId],
    queryFn: () => rehabCyclesService.getById(cycleId!),
    enabled: !!cycleId,
  });

  const handleTabChange = (_event: React.SyntheticEvent, newValue: number) => {
    setActiveTab(newValue);
  };

  const handleBack = () => {
    if (patientId) {
      const params = new URLSearchParams();
      if (courseId) params.set('courseId', courseId);
      navigate(`/patients/${patientId}?${params.toString()}`);
    } else {
      navigate(-1);
    }
  };

  if (isLoading) {
    return (
      <Container maxWidth="xl" sx={{ py: 4 }}>
        <LoadingSpinner />
      </Container>
    );
  }

  if (error || !cycle) {
    return (
      <Container maxWidth="xl" sx={{ py: 4 }}>
        <Alert severity="error">
          {error ? 'Ошибка загрузки эпизода реабилитации' : 'Эпизод реабилитации не найден'}
        </Alert>
        <Button startIcon={<ArrowBackIcon />} onClick={handleBack} sx={{ mt: 2 }}>
          Назад
        </Button>
      </Container>
    );
  }

  return (
    <Container maxWidth="xl" sx={{ py: 4 }}>
      {/* Breadcrumbs */}
      <Breadcrumbs sx={{ mb: 3 }}>
        <MuiLink
          component="button"
          variant="body1"
          onClick={handleBack}
          sx={{ cursor: 'pointer', textDecoration: 'none' }}
        >
          {patientId ? 'Карточка пациента' : 'Назад'}
        </MuiLink>
        <Typography color="text.primary">Эпизод реабилитации</Typography>
      </Breadcrumbs>

      {/* Header */}
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
        <Box>
          <Typography variant="h4" component="h1" gutterBottom>
            Эпизод реабилитации
          </Typography>
          <Typography variant="body2" color="text.secondary">
            Пациент: {cycle.patientName || 'Не указан'}
          </Typography>
          {cycle.startDate && (
            <Typography variant="body2" color="text.secondary">
              Дата начала: {new Date(cycle.startDate).toLocaleDateString('ru-RU')}
            </Typography>
          )}
        </Box>
        <Button startIcon={<ArrowBackIcon />} onClick={handleBack}>
          Назад
        </Button>
      </Box>

      <Divider sx={{ mb: 3 }} />

      {/* Tabs */}
      <Paper sx={{ mb: 3 }}>
        <Tabs value={activeTab} onChange={handleTabChange} aria-label="Эпизод реабилитации">
          <Tab label="Оценка ШРМ" id="rehab-cycle-tab-0" aria-controls="rehab-cycle-tabpanel-0" />
          <Tab label="Встречи МДБ" id="rehab-cycle-tab-1" aria-controls="rehab-cycle-tabpanel-1" />
        </Tabs>
      </Paper>

      {/* Tab Panels */}
      <Paper sx={{ p: 3 }}>
        <TabPanel value={activeTab} index={0}>
          <Grid container spacing={3}>
            <Grid item xs={12}>
              <ShrmCalculator
                cycleId={cycle.id}
                cycle={cycle}
                readOnly={cycle.status === RehabCycleStatus.Completed || cycle.status === RehabCycleStatus.Cancelled}
              />
            </Grid>
          </Grid>
        </TabPanel>

        <TabPanel value={activeTab} index={1}>
          <Grid container spacing={3}>
            <Grid item xs={12}>
              <MdtConsole
                cycleId={cycle.id}
                encounterId={cycle.encounterId}
                readOnly={cycle.status === RehabCycleStatus.Completed || cycle.status === RehabCycleStatus.Cancelled}
              />
            </Grid>
          </Grid>
        </TabPanel>
      </Paper>
    </Container>
  );
}

