import { useState } from 'react';
import {
  Alert, Button, Dialog, DialogActions, DialogContent, DialogContentText, DialogTitle, Stack,
} from '@mui/material';
import { apiError } from '../auth/authUtils';
import { SettlementSummary } from '../../components/QuotationDisplay';
import { changeQuotation } from './customerQuotationApi';
import type { CustomerQuotation, CustomerQuotationAction } from './customerQuotationApi';

interface Confirmation {
  action: CustomerQuotationAction;
  title: string;
  message: string;
  confirm: string;
}

const money = (value: number) => `₹${value.toFixed(2)}`;

function confirmations(quotation: CustomerQuotation): Record<CustomerQuotationAction, Confirmation> {
  const credit = quotation.actions.creditIfAcceptedNow;
  const unpaidFee = !quotation.settlement.inspectionPayment && quotation.requiresInspection
    && (quotation.inspectionFeeSnapshot ?? 0) > 0
    ? ` The inspection fee of ${money(quotation.inspectionFeeSnapshot!)} is still payable directly to the professional.`
    : '';
  return {
    accept: {
      action: 'accept',
      title: 'Accept this quotation?',
      message: `You agree to ${money(quotation.originalAmount)} from ${quotation.professionalName}.`
        + (credit > 0
          ? ` An inspection fee credit of ${money(credit)} applies, so ${money(quotation.originalAmount - credit)} is payable.`
          : '')
        + ' This cannot be undone, and only one quotation per request can be accepted.',
      confirm: 'Accept quotation',
    },
    reject: {
      action: 'reject',
      title: 'Reject this quotation?',
      message: `This cannot be undone. Your request stays open for other professionals.${unpaidFee}`,
      confirm: 'Reject quotation',
    },
    'decide-later': {
      action: 'decide-later',
      title: 'Decide later?',
      message: `The inspection fee of ${money(quotation.inspectionFeeSnapshot ?? 0)} becomes payable directly to the professional. `
        + 'You can accept only after the professional confirms receiving it. Half of it is then credited '
        + 'if you accept within 7 days of the confirmation and before the quotation expires.',
      confirm: 'Decide later',
    },
    'inspection-payment/mark-paid': {
      action: 'inspection-payment/mark-paid',
      title: 'Report the inspection fee as paid?',
      message: `Confirm only if you have already paid ${money(quotation.settlement.inspectionPayment?.amount ?? 0)} `
        + 'directly to the professional. No money is transferred by this application.',
      confirm: 'I have paid',
    },
  };
}

interface Props {
  quotation: CustomerQuotation;
  onChanged: (quotation: CustomerQuotation) => void;
}

export function CustomerQuotationDecisions({ quotation, onChanged }: Props) {
  const [pending, setPending] = useState<Confirmation | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const { actions } = quotation;
  const options = confirmations(quotation);

  async function confirm() {
    if (!pending || busy) return;
    setBusy(true);
    setError('');
    try {
      onChanged(await changeQuotation(quotation.id, pending.action));
    } catch (reason) {
      setError(apiError(reason));
    } finally {
      setBusy(false);
      setPending(null);
    }
  }

  return <Stack spacing={1}>
    <SettlementSummary settlement={quotation.settlement} />
    {actions.acceptBlockedReason && <Alert severity="info">{actions.acceptBlockedReason}</Alert>}
    {actions.creditIfAcceptedNow > 0 &&
      <Alert severity="info">Accept now to receive an inspection fee credit of {money(actions.creditIfAcceptedNow)}.</Alert>}
    {error && <Alert severity="error">{error}</Alert>}
    <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1}>
      {actions.canAccept &&
        <Button variant="contained" color="success" onClick={() => setPending(options.accept)}>Accept</Button>}
      {actions.canReject &&
        <Button variant="outlined" color="error" onClick={() => setPending(options.reject)}>Reject</Button>}
      {actions.canDecideLater &&
        <Button variant="outlined" onClick={() => setPending(options['decide-later'])}>Decide later</Button>}
      {actions.canMarkInspectionPaid &&
        <Button variant="contained" onClick={() => setPending(options['inspection-payment/mark-paid'])}>
          I have paid the inspection fee
        </Button>}
    </Stack>
    <Dialog open={pending !== null} onClose={busy ? undefined : () => setPending(null)}>
      <DialogTitle>{pending?.title}</DialogTitle>
      <DialogContent><DialogContentText>{pending?.message}</DialogContentText></DialogContent>
      <DialogActions>
        <Button onClick={() => setPending(null)} disabled={busy}>Cancel</Button>
        <Button variant="contained" onClick={confirm} disabled={busy}>{pending?.confirm}</Button>
      </DialogActions>
    </Dialog>
  </Stack>;
}
