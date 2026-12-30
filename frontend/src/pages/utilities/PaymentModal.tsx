import { utilityApi } from '../../api/utilityApi';
import FormDialog from '../../components/common/FormDialog';
import { money } from '../../components/common/StatusTag';
import { paymentSchema } from '../../schemas/utilitySchema';
import type { Bill } from '../../types';

export default function PaymentModal({ bill, onClose, onDone }: { bill: Bill; onClose: () => void; onDone: () => void }) {
  return <FormDialog title={`Thu tiền ${bill.roomName}, còn ${money(bill.totalAmount - bill.paidAmount)}`} schema={paymentSchema} onClose={onClose} onDone={onDone}
    initial={{ amount: bill.totalAmount - bill.paidAmount, method: 'Cash' }} onSubmit={(v) => utilityApi.pay(bill.id, v)}
    fields={[
      { name: 'studentId', label: 'Người nộp (bỏ trống nếu cả phòng)', type: 'select', options: bill.shares.map((s) => ({ value: s.studentId, label: `${s.studentName}, còn ${money(s.amount - s.paidAmount)}` })) },
      { name: 'amount', label: 'Số tiền', type: 'number' },
      { name: 'method', label: 'Hình thức', type: 'select', options: [{ value: 'Cash', label: 'Tiền mặt' }, { value: 'BankTransfer', label: 'Chuyển khoản' }] },
    ]} />;
}
