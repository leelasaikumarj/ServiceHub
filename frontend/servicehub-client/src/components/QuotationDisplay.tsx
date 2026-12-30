import { Box, Chip, Stack, Typography } from '@mui/material';

export function PartyIdentity({ role, name, id }: { role: 'Customer' | 'Professional'; name: string; id: string }) {
  return <Box>
    <Typography variant="overline" color="text.secondary">{role}</Typography>
    <Typography variant="h6" sx={{ fontWeight: 700, lineHeight: 1.3 }}>{name}</Typography>
    <Typography variant="caption" color="text.secondary" sx={{ wordBreak: 'break-all' }}>{role} ID: {id}</Typography>
  </Box>;
}

export function QuotationStatusChip({ status }: { status: string }) {
  const color = status === 'Submitted' ? 'info'
    : status === 'Accepted' ? 'success'
      : status === 'Rejected' || status === 'Cancelled' ? 'error'
        : 'default';
  return <Chip label={status} color={color} size="small" sx={{ alignSelf: 'flex-start' }} />;
}

export function QuotationAmount({ amount }: { amount: number }) {
  return <Box>
    <Typography variant="body2" color="text.secondary">Original quotation amount</Typography>
    <Typography variant="h5" sx={{ fontWeight: 700 }}>₹{amount.toFixed(2)}</Typography>
  </Box>;
}

interface InspectionTermsProps {
  required: boolean;
  isPaid: boolean | null;
  fee: number | null;
}

export function InspectionTerms({ required, isPaid, fee }: InspectionTermsProps) {
  const feeText = isPaid === false ? 'Free'
    : isPaid === true && fee != null ? `₹${fee.toFixed(2)} (payable directly to the professional)`
      : 'Not specified';
  return <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap', alignItems: 'center' }}>
    <Chip variant="outlined" size="small" label={required ? 'Inspection Required' : 'Direct Service Request'} />
    {required && <Typography>Inspection fee: {feeText}</Typography>}
  </Stack>;
}
