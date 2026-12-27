// my-shift.util.ts — phần thuần của ô «ca của tôi» trên thanh trên cùng (K4-3, A-237 mục 5). Nguồn: GET Shift/GetCurrent (quyền Index).

/** Ca của tôi để hiện: đang mở hay chưa; giờ mở `HH:mm`; `date` = `dd/MM` chỉ khi mở từ ngày khác; quá giờ. */
export interface MyShift {
  open: boolean;
  time: string;
  date: string | null;
  overdue: boolean;
}

const two = (n: number): string => String(n).padStart(2, '0');

/**
 * `data` của GetCurrent → ô hiển thị; phản hồi lạ ⇒ null (không vẽ). «Khác ngày» so với giờ MÁY CHỦ lúc đọc (= `openedAt` + `openMinutes`), không dùng đồng hồ máy trạm.
 * Chuỗi giờ của máy chủ là giờ địa phương không múi giờ — tách bằng tay, cộng phút trên cùng hệ.
 */
export function myShiftOf(data: Record<string, unknown> | null | undefined): MyShift | null {
  if (typeof data?.['hasShift'] !== 'boolean') return null;
  if (!data['hasShift']) return { open: false, time: '', date: null, overdue: false };
  const openedAt = data['openedAt'];
  const m = typeof openedAt === 'string' ? /^(\d{4})-(\d{2})-(\d{2})T(\d{2}):(\d{2})/.exec(openedAt) : null;
  if (!m) return null;
  const [, year, month, day, hour, minute] = m;
  const minutes = data['openMinutes'];
  const now = new Date(Date.UTC(+year, +month - 1, +day, +hour, +minute + (typeof minutes === 'number' && Number.isFinite(minutes) ? minutes : 0)));
  const sameDay = `${now.getUTCFullYear()}-${two(now.getUTCMonth() + 1)}-${two(now.getUTCDate())}` === `${year}-${month}-${day}`;
  return { open: true, time: `${hour}:${minute}`, date: sameDay ? null : `${day}/${month}`, overdue: data['isOverdue'] === true };
}
