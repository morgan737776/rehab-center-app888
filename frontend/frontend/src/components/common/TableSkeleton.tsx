import { Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Skeleton, alpha, useTheme } from '@mui/material'

interface TableSkeletonProps {
  rows?: number
  columns?: number
  showHeader?: boolean
}

export const TableSkeleton = ({ rows = 5, columns = 5, showHeader = true }: TableSkeletonProps) => {
  const theme = useTheme()

  return (
    <TableContainer>
      <Table>
        {showHeader && (
          <TableHead>
            <TableRow>
              {Array.from({ length: columns }).map((_, index) => (
                <TableCell key={index}>
                  <Skeleton
                    variant="text"
                    width="60%"
                    height={24}
                    sx={{
                      bgcolor: alpha(theme.palette.primary.main, 0.1),
                    }}
                  />
                </TableCell>
              ))}
            </TableRow>
          </TableHead>
        )}
        <TableBody>
          {Array.from({ length: rows }).map((_, rowIndex) => (
            <TableRow key={rowIndex}>
              {Array.from({ length: columns }).map((_, colIndex) => (
                <TableCell key={colIndex}>
                  <Skeleton
                    variant="text"
                    width={colIndex === 0 ? '80%' : '60%'}
                    height={20}
                    sx={{
                      bgcolor: rowIndex % 2 === 0
                        ? alpha(theme.palette.primary.main, 0.05)
                        : alpha(theme.palette.primary.main, 0.02),
                    }}
                  />
                </TableCell>
              ))}
            </TableRow>
          ))}
        </TableBody>
      </Table>
    </TableContainer>
  )
}

