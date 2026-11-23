// room-bulk.columns.ts — KHAI BÁO CỘT của bảng GATE-08 từng phòng (hộp «Đổi loại phòng» hàng loạt, M4a) và của bảng Xem trước / Kết quả «Tạo theo dải» (M3), vẽ bằng control `g-simple-table` của lõi (`@ui/simple-table`).
// Tệp THUẦN TypeScript (chỉ `import type`, không Angular / DOM) — scripts/tests/room.util.test.mjs kiểm khoá cột ⊆ trường DTO (RoomGateItemDTO · RoomRangeItemDTO). Nhãn cột là KHOÁ i18n của module (`room.*`).
// Cột `verdict` (GATE-08) và `result` (dải) chỉ có ô tuỳ biến `gSimpleCell` ở mẫu HTML: nhãn kết quả là CHỮ có icon (không truyền đạt chỉ bằng màu).

import type { SimpleTableColumn } from '@ui/simple-table';
import type { RoomGateItemDTO, RoomRangeItemDTO } from '../room.model';

/** Cột bảng GATE-08 từng phòng: STT · Phòng (mã) · Kết quả (Hợp lệ / Cảnh báo / Chặn) · Chi tiết (thông điệp của bên đăng ký cổng — mã đặt phòng, khoảng ngày…). Khoá trùng tên trường của RoomGateItemDTO. */
export const GATE_COLUMNS: readonly SimpleTableColumn<RoomGateItemDTO>[] = [
  { key: 'stt', type: 'stt' },
  { key: 'code', label: 'room.bulk.colRoom', mono: true, width: '9rem' },
  { key: 'verdict', label: 'room.bulk.colVerdict', width: '9rem' },
  { key: 'message', label: 'room.bulk.colDetail' },
];

/** Cột bảng Xem trước / Kết quả Tạo theo dải: Dòng · Mã · Thứ tự · Kết quả (Hợp lệ / Bỏ qua / Chặn — hoặc Đã tạo / Bỏ qua / Lỗi) · Lý do. Khoá trùng tên trường của RoomRangeItemDTO. */
export const RANGE_COLUMNS: readonly SimpleTableColumn<RoomRangeItemDTO>[] = [
  { key: 'index', label: 'room.range.colIndex', type: 'number', width: '5rem' },
  { key: 'code', label: 'room.range.colCode', mono: true, width: '10rem' },
  { key: 'order', label: 'room.range.colOrder', type: 'number', width: '6rem' },
  { key: 'result', label: 'room.range.colResult', width: '9rem' },
  { key: 'reason', label: 'room.range.colReason' },
];
