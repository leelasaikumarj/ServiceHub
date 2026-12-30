import { Alert, Box, Chip, Stack, Typography } from '@mui/material';

export interface InspectionPaymentInfo {
  amount: number;
  reason: 'DecideLater' | 'Rejected';
  status: 'Due' | 'AwaitingConfirmation' | 'Paid';
  customerMarkedPaidAt: string | null;
  confirmedAt: string | null;
}

export interface QuotationSettlementInfo {
  decidedAt: string | null;
  agreedAmount: number | null;
  inspectionCreditAmount: number | null;
  payableAmount: number | null;
  inspectionPayment: InspectionPaymentInfo | null;
}

const paymentStatusText: Record<InspectionPaymentInfo['status'], string> = {
  Due: 'Not yet paid',
  AwaitingConfirmation: 'Reported paid, awaiting professional confirmation',
  Paid: 'Paid, receipt confirmed by the professional',
};

export function SettlementSummary({ settlement }: { settlement: QuotationSettlementInfo }) {
  const payment = settlement.inspectionPayment;
  return <>
    {settlement.agreedAmount != null && <Alert severity="success">
      <Typography>
        Accepted on {settlement.decidedAt ? new Date(settlement.decidedAt).toLocaleString() : 'Date unavailable'}
      </Typography>
      <Typography>Agreed amount: ₹{settlement.agreedAmount.toFixed(2)}</Typography>
      <Typography>Inspection fee credit: ₹{(settlement.inspectionCreditAmount ?? 0).toFixed(2)}</Typography>
      <Typography sx={{ fontWeight: 700 }}>Amount payable for the work: ₹{settlement.payableAmount?.toFixed(2)}</Typography>
    </Alert>}
    {payment && <Alert severity={payment.status === 'Paid' ? 'success' : 'warning'}>
      <Typography sx={{ fontWeight: 700 }}>Inspection fee payment: ₹{payment.amount.toFixed(2)}</Typography>
      <Typography>Status: {paymentStatusText[payment.status]}</Typography>
      {payment.customerMarkedPaidAt &&
        <Typography variant="body2">Customer reported payment: {new Date(payment.customerMarkedPaidAt).toLocaleString()}</Typography>}
      {payment.confirmedAt &&
        <Typography variant="body2">Professional confirmed receipt: {new Date(payment.confirmedAt).toLocaleString()}</Typography>}
      <Typography variant="body2">
        {payment.reason === 'DecideLater'
          ? 'Recorded when the customer chose Decide Later.'
          : 'Recorded when the customer rejected the quotation.'}
        {' '}Paid directly between customer and professional, outside this application.
      </Typography>
    </Alert>}
  </>;
}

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
