// detail/stock-transfer-detail.columns.ts — cột bảng chỉ xem «Hai dòng sổ kho của phiếu» (fe-patterns §B16, g-simple-table). Khoá cột ⊆ trường của `MovementRow`.

import type { SimpleTableColumn } from '@ui/simple-table';

/** Bốn cột: Loại · Kho · Số lượng · Thay đổi tồn. `typeText` là nhãn đã dịch do component gắn. */
export function movementColumns(): SimpleTableColumn[] {
  return [
    { key: 'typeText', label: 'stock-transfer.movementType', type: 'text' },
    { key: 'warehouse', label: 'stock-transfer.movementWarehouse', type: 'text' },
    { key: 'quantity', label: 'stock-transfer.quantity', type: 'number', decimals: { min: 0, max: 3 } },
    { key: 'change', label: 'stock-transfer.movementChange', type: 'text', align: 'end' },
  ];
}
