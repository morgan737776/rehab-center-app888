import React, { useState } from 'react';
import { Button, IconButton, Tooltip, Badge } from '@mui/material';
import { Emergency as EmergencyIcon, Lock as LockIcon } from '@mui/icons-material';
import { BreakGlassDialog } from './BreakGlassDialog';
import type { BreakGlassAccessResult } from '@/types/breakGlass.types';

interface BreakGlassButtonProps {
  resourceId: string;
  resourceType: 'Patient' | 'ClinicalDocument' | 'Encounter' | 'Order' | string;
  resourceName?: string;
  variant?: 'button' | 'icon';
  color?: 'error' | 'warning' | 'inherit';
  size?: 'small' | 'medium' | 'large';
  onAccessGranted?: (result: BreakGlassAccessResult) => void;
}

export const BreakGlassButton: React.FC<BreakGlassButtonProps> = ({
  resourceId,
  resourceType,
  resourceName,
  variant = 'button',
  color = 'error',
  size = 'medium',
  onAccessGranted,
}) => {
  const [dialogOpen, setDialogOpen] = useState(false);

  const handleOpenDialog = () => {
    setDialogOpen(true);
  };

  const handleCloseDialog = () => {
    setDialogOpen(false);
  };

  const handleAccessGranted = (result: BreakGlassAccessResult) => {
    if (onAccessGranted) {
      onAccessGranted(result);
    }
    // Диалог автоматически закроется через 3 секунды
  };

  if (variant === 'icon') {
    return (
      <>
        <Tooltip title="Экстренный доступ (Break-glass)">
          <IconButton
            onClick={handleOpenDialog}
            color={color}
            size={size}
            aria-label="Экстренный доступ"
          >
            <EmergencyIcon />
          </IconButton>
        </Tooltip>
        <BreakGlassDialog
          open={dialogOpen}
          resourceId={resourceId}
          resourceType={resourceType}
          resourceName={resourceName}
          onClose={handleCloseDialog}
          onAccessGranted={handleAccessGranted}
        />
      </>
    );
  }

  return (
    <>
      <Button
        variant="outlined"
        color={color}
        size={size}
        startIcon={<EmergencyIcon />}
        onClick={handleOpenDialog}
        aria-label="Экстренный доступ"
      >
        Экстренный доступ
      </Button>
      <BreakGlassDialog
        open={dialogOpen}
        resourceId={resourceId}
        resourceType={resourceType}
        resourceName={resourceName}
        onClose={handleCloseDialog}
        onAccessGranted={handleAccessGranted}
      />
    </>
  );
};

