// time-marks.util.ts — MỐC GIỜ do MÁY CHỦ trả (A-233; R-06-05-19, R-06-07-7, R-06-09-18, R-06-01-10). Giao diện KHÔNG đọc đồng hồ máy trạm: mọi mốc lấy từ `TimeMarks` của máy chủ,
// cộng thời gian đã trôi kể từ lúc nhận (đo bằng bộ đếm ĐƠN ĐIỆU `performance.now()`), không vượt `limit` (23:59 ngày hệ thống). Ba nhánh «đồng hồ chưa tới / bằng / đã qua ngày hệ thống»
// chỉ nằm ở máy chủ (`ReservationActualTimeRules.Marks`). Chưa có mốc (khách sạn chưa có ngày hệ thống) ⇒ trả null: giao diện không chặn, máy chủ quyết. Không Angular (test node: reservation-time-marks.test.mjs).

/** DTO `TimeMarks` của máy chủ — mọi mốc «yyyy-MM-ddTHH:mm[:ss]» theo giờ khách sạn. */
export interface TimeMarksDTO {
  systemDate: string;
  serverNow: string;
  actualDefault: string;
  /** Mốc mặc định của giờ NHẬN: thuê ngày khi `clockPast` ⇒ 23:59 ngày hệ thống; còn lại = `actualDefault`. */
  checkInDefault: string;
  actualMin: string;
  actualMax: string;
  businessNow: string;
  limit: string;
  clockBehind: boolean;
  /** Đồng hồ máy chủ đã QUA ngày hệ thống (chưa Đóng ngày). */
  clockPast: boolean;
}

/** Mốc đã nhận: kèm số đọc bộ đếm đơn điệu (mili giây) lúc nhận. */
export interface TimeMarks extends TimeMarksDTO { receivedAt: number }

const STAMP = /^(\d{4})-(\d{2})-(\d{2})T(\d{2}):(\d{2})/;

/** Ghi lúc nhận DTO. Thiếu / sai dạng ⇒ null. */
export function receiveMarks(dto: TimeMarksDTO | null | undefined, tick: number = performance.now()): TimeMarks | null {
  if (!dto || ![dto.actualDefault, dto.checkInDefault, dto.actualMin, dto.actualMax, dto.businessNow, dto.serverNow, dto.limit].every((v) => typeof v === 'string' && STAMP.test(v))) return null;
  return { ...dto, receivedAt: tick };
}

/** Cộng phút trên THÀNH PHẦN ngày giờ thuần (tính bằng UTC nên múi giờ / đồng hồ máy trạm không tham gia). */
function addMinutes(stamp: string, minutes: number): string {
  const m = STAMP.exec(stamp)!;
  return new Date(Date.UTC(+m[1], +m[2] - 1, +m[3], +m[4], +m[5] + minutes)).toISOString().slice(0, 16);
}

/** Số phút TRỌN đã trôi kể từ lúc nhận — làm tròn XUỐNG: giao diện chặt hơn máy chủ tối đa một phút, không bao giờ vượt máy chủ (giá trị mặc định gửi lên không bị từ chối). */
function elapsedMinutes(marks: TimeMarks, tick: number): number { return Math.max(0, Math.floor((tick - marks.receivedAt) / 60_000)); }

/** Mốc lúc trả + thời gian đã trôi, không vượt `limit`. */
function live(marks: TimeMarks | null | undefined, stamp: (m: TimeMarks) => string, tick: number): string | null {
  if (!marks) return null;
  const value = addMinutes(stamp(marks), elapsedMinutes(marks, tick));
  const limit = marks.limit.slice(0, 16);
  return value > limit ? limit : value;
}

/** Chặn trên của giờ THỰC TẾ tại lúc này. */
export function liveActualMax(marks: TimeMarks | null | undefined, tick: number = performance.now()): string | null { return live(marks, (m) => m.actualMax, tick); }

/** Giờ nghiệp vụ tại lúc này (hạn tạm giữ so với mốc này). */
export function liveBusinessNow(marks: TimeMarks | null | undefined, tick: number = performance.now()): string | null { return live(marks, (m) => m.businessNow, tick); }

/** Mốc mặc định tại lúc này — cho hộp mở từ màn đã nạp mốc từ trước (hộp khách). */
export function liveActualDefault(marks: TimeMarks | null | undefined, tick: number = performance.now()): string | null { return live(marks, (m) => m.actualDefault, tick); }

/** Giờ máy chủ tại lúc này (đồng hồ thật — KHÔNG chặn ở `limit`): đếm hạn hoàn tác, giờ dự kiến mặc định. */
export function liveServerNow(marks: TimeMarks | null | undefined, tick: number = performance.now()): string | null {
  return marks ? addMinutes(marks.serverNow, elapsedMinutes(marks, tick)) : null;
}

/** «yyyy-MM-ddTHH:mm» ⇒ `Date` mang đúng các thành phần đó (cho hàm nhận `Date`: formatter, bộ đếm hạn) — không đọc đồng hồ máy trạm. */
export function dateOfStamp(stamp: string | null): Date | null {
  const m = stamp ? STAMP.exec(stamp) : null;
  return m ? new Date(+m[1], +m[2] - 1, +m[3], +m[4], +m[5]) : null;
}

/** Mốc mặc định của giờ NHẬN thực tế theo loại thuê (thuê giờ không dùng 23:59 — R-06-05-19 (b)). */
export function checkInDefaultOf(marks: TimeMarks | null | undefined, hourly: boolean): string | null {
  return marks ? (hourly ? marks.actualDefault : marks.checkInDefault) : null;
}

/** Hiện câu nhắc «Đã qua nửa đêm nhưng chưa Đóng ngày…» (R-06-05-19 (b)): chỉ Check-in thuê ngày. */
export function checkInPastNote(marks: TimeMarks | null | undefined, hourly: boolean): boolean { return !!marks?.clockPast && !hourly; }
