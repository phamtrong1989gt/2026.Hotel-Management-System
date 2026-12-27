// parts/hotel-groups.ts — BẢY NHÓM cấu hình của một khách sạn, dùng chung cho trang hồ sơ (mỗi nhóm một thẻ) và hộp Thêm / Sửa (mỗi nhóm một tab): bấm ✎ ở thẻ nào thì hộp mở đúng tab đó.
// Hai nhóm có ô bắt buộc (Thông tin chung · Giờ chuẩn) đứng đầu. Các tham số vận hành gom theo VIỆC thay cho thứ tự SRS (dev 2026-12-27).
import type { FormGroup } from '@angular/forms';
import { Validators } from '@angular/forms';

export type HotelGroupId = 'general' | 'hours' | 'company' | 'booking' | 'housekeeping' | 'dayClose' | 'rates';

export interface HotelGroup {
  id: HotelGroupId;
  icon: string;
  /** Khoá nhãn. */
  title: string;
  /** Các ô của form chính nằm trong nhóm. */
  fields: readonly string[];
}

export const HOTEL_GROUPS: readonly HotelGroup[] = [
  { id: 'general', icon: 'domain', title: 'hotel.group.general', fields: ['code', 'name', 'taxCode', 'status', 'phone', 'fax', 'email', 'address'] },
  { id: 'hours', icon: 'schedule', title: 'hotel.group.hours', fields: ['settingCheckInTime', 'settingCheckOutTime', 'minutesBlock', 'initialBusinessDate'] },
  { id: 'company', icon: 'badge', title: 'hotel.group.company', fields: ['companyName', 'companyReportTitle1', 'companyReportTitle2', 'logoImage'] },
  { id: 'booking', icon: 'event_available', title: 'hotel.group.booking', fields: ['maxRoomsPerReservation', 'checkInUndoWithinMinutes', 'guestImportFileRetentionHours', 'bookingTerms'] },
  { id: 'housekeeping', icon: 'cleaning_services', title: 'hotel.group.housekeeping', fields: ['cleaningBufferMinutes', 'resetHousekeepingOnDayClose', 'compensationRequiresComplaint'] },
  { id: 'dayClose', icon: 'nightlight', title: 'hotel.group.dayClose', fields: ['reopenDayWithinHours', 'dataScanMaxDays', 'gateCheckTimeoutSeconds', 'gateRunTimeoutSeconds', 'batchChunkSize'] },
  { id: 'rates', icon: 'percent', title: 'hotel.group.rates', fields: ['defaultServiceCharge', 'defaultTaxRate'] },
];

/** Nhóm chứa ô `name`; null khi không thuộc nhóm nào. */
export function groupOfField(name: string | null | undefined): HotelGroupId | null {
  return HOTEL_GROUPS.find((g) => g.fields.includes(name ?? ''))?.id ?? null;
}

/** Ô BẮT BUỘC đang bật mà còn trống. */
export function isFieldMissing(form: FormGroup, name: string): boolean {
  const control = form.get(name);
  if (!control || control.disabled || !control.hasValidator(Validators.required)) return false;
  const value: unknown = control.value;
  return value === null || value === undefined || (typeof value === 'string' && value.trim() === '');
}

/** Ô đang lỗi và đã tới mức hiện lỗi: đã chạm, hoặc mang lỗi máy chủ (khoá `server`). Form còn nguyên thì chưa tô lỗi. */
export function isFieldFlagged(form: FormGroup, name: string): boolean {
  const control = form.get(name);
  return !!control && control.invalid && (control.touched || !!control.errors?.['server']);
}
