import { contractApi } from '../../api/contractApi';
import { roomApi } from '../../api/roomApi';
import FormDialog from '../../components/common/FormDialog';
import { useLoad } from '../../components/common/hooks';
import { money } from '../../components/common/StatusTag';
import { transferSchema } from '../../schemas/contractSchema';
import type { Contract } from '../../types';

export default function TransferRoomModal({ contract, onClose, onDone }: { contract: Contract; onClose: () => void; onDone: () => void }) {
  const { data } = useLoad(() => roomApi.rooms({ pageSize: 100 }), []);
  const options = (data?.items ?? []).filter((r) => r.id !== contract.roomId)
    .map((r) => ({ value: r.id, label: `${r.buildingName}, ${r.roomNumber} (${r.currentOccupancy}/${r.maxCapacity}, ${money(r.monthlyRentFee)})` }));
  return <FormDialog title={`Chuyển phòng cho ${contract.studentName}`} schema={transferSchema} onClose={onClose} onDone={onDone}
    onSubmit={(v) => contractApi.transfer(contract.id, v)} fields={[{ name: 'targetRoomId', label: 'Phòng chuyển đến', type: 'select', options }]} />;
}
