// reservation.band.util.ts — HÀM THUẦN của các hộp VẬN HÀNH PHÒNG (đợt 2 UI, bản mẫu dev chốt 2026-12-09 «chốt theo mặc định, ghép thực tế đi» — `ui-design.md` «v3-Đ2»): ô của DẢI NGỮ CẢNH ở đầu hộp
// (Phòng · Lưu trú · ô riêng của từng hộp: thiếu dữ liệu ⇒ «—»; dòng phụ không có gì thì bỏ hẳn dòng), màu nút chạy của lô (như hộp một phòng: Huỷ đỏ, Không đến accent) và mã lỗi máy chủ của
// dòng xem trước lô (ẩn mã kỹ thuật nhưng không để trống ô của dòng chỉ có mã). Không Angular, không gọi BE (test node: reservation-dot2.test.mjs). Ngày giờ do component truyền formatter LÕI.
import { BATCH_LEVEL, BATCH_OP, BATCH_RESULT, BATCH_STATUS, BATCH_STATUS_KEYS } from './reservation.batch.model';
import { timeOfStamp } from './reservation.dialog.util';
import type { DialogFormat, DialogRoomLike, DialogTranslate } from './reservation.dialog.util';

/** Một ô của dải ngữ cảnh: nhãn + giá trị đã dịch, dòng phụ, tông chữ của giá trị, tỉ lệ bề rộng cột. */
export interface BandCell { label: string; value: string; sub?: string; tone?: 'warn' | 'error' | 'success'; flex?: number }

/** Phòng-đơn tối thiểu của dải (`rentalType` 1 = thuê giờ). */
export interface BandRoom extends DialogRoomLike { rentalType?: number | null }

/** Ba formatter lõi của ô «Lưu trú»: ngày đủ năm · mốc ngày giờ · giờ. */
export interface BandFormat { day: DialogFormat; stamp: DialogFormat; time: DialogFormat }

/** Nối các mảnh CÓ CHỮ bằng « · » cho dòng phụ; không còn mảnh nào ⇒ undefined (không vẽ dòng phụ). */
export function bandSub(parts: readonly (string | null | undefined)[]): string | undefined {
  const text = parts.map((part) => (part ?? '').trim()).filter((part) => part.length > 0).join(' · ');
  return text || undefined;
}

/** Một ô bất kỳ: giá trị trống / null ⇒ «—» (ô vẫn đứng đúng chỗ nên dải không nhảy khi dữ liệu về). */
export function bandCell(label: string, value: string | null | undefined, more: Omit<BandCell, 'label' | 'value'> = {}): BandCell {
  return { label, value: (value ?? '').trim() || '—', ...more };
}

/** Ô «Phòng»: «P.201 · Deluxe» / «Chưa xếp · Deluxe» (không lộ mã nội bộ phòng-đơn — chốt 2); `sub` = mã đơn / khách / hình thức thuê tuỳ hộp. */
export function roomBandCell(room: DialogRoomLike, sub: readonly (string | null | undefined)[], t: DialogTranslate, flex = 1): BandCell {
  const code = room.roomCode ? t('reservation.label.room', { code: room.roomCode }) : t('reservation.dlg.unassigned');
  return bandCell(t('reservation.dlg.fact.room'), room.roomTypeName ? `${code} · ${room.roomTypeName}` : code, { sub: bandSub(sub), flex });
}

/** Ô «Lưu trú»: thuê ngày ⇒ hai ngày ở dòng chính, giờ + số đêm ở dòng phụ; thuê giờ ⇒ mốc vào ở dòng chính, mốc ra ở dòng phụ; không có ngày nào ⇒ «—». */
export function stayBandCell(room: BandRoom, f: BandFormat, t: DialogTranslate, flex = 1.2): BandCell {
  const label = t('reservation.dlg.fact.stay');
  const { checkInTime: from, checkOutTime: to } = room;
  if (!from && !to) return bandCell(label, null, { flex });
  const show = (value: string | null | undefined, format: DialogFormat): string => (value ? format(value) : '—');
  if (room.rentalType === 1) return bandCell(label, show(from, f.stamp), { sub: `→ ${show(to, f.stamp)}`, flex });
  const nights = typeof room.nights === 'number' && room.nights > 0 ? ` · ${t('reservation.dlg.nights', { n: room.nights })}` : '';
  return bandCell(label, `${show(from, f.day)} → ${show(to, f.day)}`, { sub: `${show(from, f.time)} → ${show(to, f.time)}${nights}`, flex });
}

/**
 * Lưu trú MỘT dòng ở bảng của hộp thao tác lô / gợi ý xếp phòng: thuê NGÀY ghi ngày (+ số đêm), giờ chỉ ghi thêm khi KHÁC giờ chuẩn `std` đưa vào (người dùng vừa chọn giờ khác thì phải thấy);
 * thuê GIỜ ghi đủ mốc; thiếu mốc ⇒ «—».
 */
export function stayShortText(room: BandRoom, f: BandFormat, t: DialogTranslate, std: { timeIn: string; timeOut: string } | null = null): string {
  const side = (value: string | null | undefined, standard: string | undefined): string => {
    if (!value) return '—';
    if (room.rentalType === 1) return f.stamp(value);
    const time = standard ? timeOfStamp(value) : null;
    return time && time !== standard ? `${f.day(value)} ${time}` : f.day(value);
  };
  const nights = typeof room.nights === 'number' && room.nights > 0 ? ` · ${t('reservation.dlg.nights', { n: room.nights })}` : '';
  return `${side(room.checkInTime, std?.timeIn)} → ${side(room.checkOutTime, std?.timeOut)}${nights}`;
}

/** Màu nút «Chạy …» của thao tác lô — cùng việc cùng màu với hộp một phòng: Huỷ đỏ, Không đến accent, việc khác màu chính. */
export function batchRunColor(operationType: number): 'danger' | 'accent' | 'primary' {
  if (operationType === BATCH_OP.Cancel) return 'danger';
  return operationType === BATCH_OP.NoShow ? 'accent' : 'primary';
}

/** Pill trạng thái một lô ở tab Lịch sử: Hoàn tất xanh · có lỗi / dừng do đổi ngày vàng · chờ / đang chạy trung tính; máy chủ không trả trạng thái ⇒ null (không vẽ pill). */
export function batchStatusPill(status: number | null | undefined): { key: string; tone: 'success' | 'warn' | 'neutral'; icon: string } | null {
  const key = status === null || status === undefined ? undefined : BATCH_STATUS_KEYS[status];
  if (!key) return null;
  if (status === BATCH_STATUS.Completed) return { key, tone: 'success', icon: 'check_circle' };
  if (status === BATCH_STATUS.CompletedWithErrors || status === BATCH_STATUS.StoppedByDayError) return { key, tone: 'warn', icon: 'warning' };
  return { key, tone: 'neutral', icon: 'hourglass_empty' };
}

/**
 * Mã máy chủ còn phải hiện ở dòng xem trước lô: bình thường KHÔNG hiện mã kỹ thuật (dev chốt 2026-12-09) — chỉ hiện khi dòng không Hợp lệ mà ngoài mã ra không có chữ nào
 * (không `message`, không cảnh báo), để ô «Kết quả» không bị trống. Không cần ⇒ null.
 */
export function previewFallbackCode(row: { level: number; code?: string | null; message?: string | null; warnings?: readonly string[] | null }): string | null {
  if (row.level === BATCH_LEVEL.Valid) return null;
  const hasText = !!row.message?.trim() || (row.warnings ?? []).some((warning) => !!warning?.trim());
  return hasText ? null : row.code?.trim() || null;
}

/**
 * Đ3-B (bảng KẾT QUẢ của lô NHẬP KHÁCH): mã máy chủ còn phải hiện sau câu — chỉ khi dòng chưa được xử lý mà ngoài mã ra không có chữ nào (không `message`, không `holdContent`),
 * để ô «Chi tiết» không bị trống. Không cần ⇒ null.
 */
export function resultFallbackCode(item: { result: number; resultCode?: string | null; message?: string | null; holdContent?: string | null }): string | null {
  if (item.result === BATCH_RESULT.Processed) return null;
  const hasText = !!item.message?.trim() || !!item.holdContent?.trim();
  return hasText ? null : item.resultCode?.trim() || null;
}
