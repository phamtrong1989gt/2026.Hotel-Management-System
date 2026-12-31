// parts/channel-sync-tone.ts — hai luật màu của lịch kênh, THUẦN (không Angular) để khối và phần tính của màn dùng chung, test được bằng node.

/** `over` = kênh đang mở NHIỀU hơn số sẽ đẩy, khách có thể đặt vào phòng không còn · `under` = kênh mở ít hơn, chỉ mất cơ hội bán. */
export type ChannelSyncTone = 'over' | 'under';

/** Chiều lệch khi kênh giữ `held` phòng mà PMS sẽ đẩy `push`. */
export const toneOf = (held: number, push: number): ChannelSyncTone | null => (held > push ? 'over' : held < push ? 'under' : null);

/** Ô khác số Hotel Link đang giữ (chưa đọc / chưa biết, hoặc ngoài «Số ngày đẩy trước» thì không tính). */
export const isDrift = (cell: { channel: number | null; push: number; locked?: boolean }): boolean => !cell.locked && cell.channel !== null && cell.channel !== cell.push;
