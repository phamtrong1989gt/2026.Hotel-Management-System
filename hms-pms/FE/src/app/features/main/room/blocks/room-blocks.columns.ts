// room-blocks.columns.ts — KHAI BÁO CỘT của hai lưới nhỏ trong hộp Sửa phòng, vẽ bằng control `g-simple-table` của lõi (`@ui/simple-table`): Phòng thông nhau (RoomConnection.GetByRoom) và Ghi chú nâng cao (RoomAdvancedNote.GetByRoom).
// Hai khối là lưới nhỏ KHÔNG phân trang / lọc / sắp (decisions #20; R-02-07 «không ô tìm, không lọc»). Tệp THUẦN TypeScript (chỉ `import type`, không Angular / DOM) — scripts/tests/room.util.test.mjs kiểm khoá cột ⊆ trường DTO.
// Nhãn cột là KHOÁ i18n của module (`room.*`) — control tự dịch. Cột `status` và `actions` chỉ có ô tuỳ biến `gSimpleCell` ở mẫu HTML (chữ «Ngừng sử dụng» + nút Gỡ theo quyền của controller con).

import type { SimpleTableColumn } from '@ui/simple-table';
import type { RoomAdvancedNoteDTO, RoomConnectionDTO } from './room-blocks.model';

/** Cột lưới «Phòng thông nhau»: STT · Mã · Khu vực · Tầng · Loại phòng · Trạng thái của phòng kia · (nút Gỡ). Khoá trùng tên trường của RoomConnectionDTO; `status` đọc `otherStatus`, `actions` không có trong DTO. */
export const CONNECTION_COLUMNS: readonly SimpleTableColumn<RoomConnectionDTO>[] = [
  { key: 'stt', type: 'stt' },
  { key: 'code', label: 'room.connection.code', mono: true },
  { key: 'zoneName', label: 'room.zoneName' },
  { key: 'floorName', label: 'room.floorName' },
  { key: 'roomTypeName', label: 'room.roomTypeName' },
  { key: 'status', label: 'room.status', value: (row) => row.otherStatus, width: '9rem' },
  { key: 'actions', label: 'room.connection.remove', hideLabel: true, align: 'center', width: '4rem' },
];

/** Cột lưới «Ghi chú nâng cao»: STT · Mã · Tên · Loại («Chưa phân loại» khi trống) · Trạng thái hiện tại của nhãn · (nút Gỡ). Khoá trùng tên trường của RoomAdvancedNoteDTO (`type` vẽ bằng ô tuỳ biến tra danh mục loại); `actions` không có trong DTO. */
export const NOTE_COLUMNS: readonly SimpleTableColumn<RoomAdvancedNoteDTO>[] = [
  { key: 'stt', type: 'stt' },
  { key: 'code', label: 'room.note.code', mono: true },
  { key: 'name', label: 'room.note.name' },
  { key: 'type', label: 'room.note.type', width: '11rem' },
  { key: 'status', label: 'room.status', width: '9rem' },
  { key: 'actions', label: 'room.note.remove', hideLabel: true, align: 'center', width: '4rem' },
];
