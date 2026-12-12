// folio.table.util.ts — cột dùng chung của các bảng giao dịch trong hộp Folio (bảng gọn CÓ VIỀN của lõi `g-simple-table`, dev 2026-12-11).
import type { SimpleTableColumn } from '@ui/simple-table';
import type { FolioTransactionDTO } from './folio.model';
import { folioDate } from './folio.util';

/** Cột của bảng «giao dịch sẽ chuyển / sẽ huỷ»: Id · Dịch vụ · Phòng · Thành tiền · Ngày. `noRoom` trả nhãn «chưa xếp phòng» đã dịch. */
export function folioTxColumns(noRoom: () => string): SimpleTableColumn<FolioTransactionDTO>[] {
  return [
    { key: 'id', label: 'folio.col.id', width: '6.5rem' },
    { key: 'serviceName', label: 'folio.col.service' },
    { key: 'room', label: 'folio.col.room', value: (row) => row.roomCode ?? (row.useReservationRoomId ? noRoom() : null) },
    { key: 'total', label: 'folio.col.total', type: 'number' },
    { key: 'dateSystem', label: 'folio.col.dateSystem', format: (v) => folioDate(v as string) },
  ];
}
