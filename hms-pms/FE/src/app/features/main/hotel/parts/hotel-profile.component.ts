// parts/hotel-profile.component.ts — HỒ SƠ một khách sạn: thẻ đầu (logo · tên · mã · trạng thái · nút) + tám thẻ nhóm, mỗi thẻ có ✎ mở hộp Sửa đúng nhóm đó. KHỐI HIỂN THỊ THUẦN.
// Giá trị khác mặc định của hệ thống in đậm kèm «Mặc định …» ngay dưới — nhìn một lượt biết khách sạn này đã chỉnh gì.
import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { GSkeletonComponent } from '@ui/states';
import { HOTEL_DEFAULTS, HotelDTO } from '../hotel.model';
import { HOTEL_GROUPS, HotelGroupId } from './hotel-groups';
import type { HotelSetupLink } from './hotel-setup-links';

interface HotelCard {
  id: HotelGroupId;
  title: string;
  icon: string;
  rows: CtInfoOption[];
}

@Component({
  selector: 'app-hotel-profile',
  standalone: true,
  imports: [SharedModule, GSkeletonComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './hotel-profile.component.html',
  styleUrl: './hotel-profile.component.scss',
})
export class HotelProfileComponent {
  private readonly translate = inject(TranslateService);
  /** Đổi ngôn ngữ ⇒ dựng lại các thẻ (giá trị có đơn vị / Bật–Tắt dịch lúc dựng). */
  private readonly lang = toSignal(this.translate.onLangChange);

  /** `null` = đang nạp ⇒ vẽ khung chờ đúng chỗ của thẻ đầu và tám thẻ, dữ liệu về không đổi bố cục. */
  readonly hotel = input.required<HotelDTO | null>();
  /** Chưa biết khách sạn có logo hay không (bản chi tiết đang về) ⇒ ô logo để trống, không vẽ biểu tượng thay thế rồi đổi. */
  readonly logoPending = input(false);
  readonly canEdit = input(false);
  readonly canHistory = input(false);
  /** Màn thiết lập mà người dùng được mở; rỗng ⇒ không vẽ thẻ «Thiết lập tiếp theo». */
  readonly links = input<readonly HotelSetupLink[]>([]);
  /** Khách sạn đang xem KHÁC khách sạn của vai trò đang dùng ⇒ nhắc đổi vai trò trước khi mở các màn thiết lập. */
  readonly otherRole = input(false);

  /** Mở hộp Sửa ở nhóm chỉ định. */
  readonly edit = output<HotelGroupId>();
  readonly history = output<void>();
  readonly openLink = output<HotelSetupLink>();

  /** Tám khung chờ: bảy nhóm + «Thiết lập tiếp theo». */
  readonly waiting = [...HOTEL_GROUPS.map((g) => g.id), 'next'];

  readonly cards = computed<HotelCard[]>(() => {
    this.lang();
    const h = this.hotel();
    return h ? this.build(h) : [];
  });

  /** Dựng nội dung các thẻ từ bản chi tiết: thêm đơn vị, thay ô trống bằng giá trị mặc định, đánh dấu tham số khác mặc định. */
  private build(h: HotelDTO): HotelCard[] {
    const t = (key: string, params?: object): string => this.translate.instant(key, params);
    const d = HOTEL_DEFAULTS;
    const unit = (n: number | null | undefined, name: string): string => (n === null || n === undefined ? '' : `${n} ${t('hotel.unit.' + name)}`);
    const percent = (n: number | null | undefined): string => (n === null || n === undefined ? '' : `${String(n).replace('.', ',')}%`);
    const onOff = (on: boolean): string => t(on ? 'hotel.channelOn' : 'hotel.channelOff');
    const plain = (key: string, value: unknown): CtInfoOption => ({ label: `hotel.profile.${key}`, value });
    /** Dòng có mặc định hệ thống: khác mặc định thì chữ đậm + «Mặc định …». Giá trị trống = đang dùng mặc định. */
    const param = (key: string, text: string, isDefault: boolean, fallback: string): CtInfoOption => ({
      label: `hotel.profile.${key}`,
      value: text || fallback,
      ...(isDefault ? {} : { valueClass: 'g-text--strong', hint: t('hotel.ph.default', { n: fallback.charAt(0).toLocaleLowerCase() + fallback.slice(1) }) }),
    });
    const amount = (key: string, value: number | null | undefined, def: number, name: string) => param(key, unit(value, name), (value ?? def) === def, unit(def, name));

    const reopen = h.reopenDayWithinHours;
    const rows: Record<HotelGroupId, CtInfoOption[]> = {
      general: [
        { label: 'hotel.phone', value: h.phone },
        { label: 'hotel.fax', value: h.fax },
        { label: 'hotel.email', value: h.email },
        { label: 'hotel.address', value: h.address },
      ],
      hours: [
        plain('checkIn', h.settingCheckInTime),
        plain('checkOut', h.settingCheckOutTime),
        amount('grace', h.minutesBlock, d.minutesBlock, 'minute'),
      ],
      company: [
        { label: 'hotel.companyName', value: h.companyName },
        plain('reportTitle1', h.companyReportTitle1),
        plain('reportTitle2', h.companyReportTitle2),
      ],
      booking: [
        amount('maxRooms', h.maxRoomsPerReservation, d.maxRoomsPerReservation, 'room'),
        amount('undoCheckIn', h.checkInUndoWithinMinutes, d.checkInUndoWithinMinutes, 'minute'),
        amount('importFile', h.guestImportFileRetentionHours, d.guestImportFileRetentionHours, 'hour'),
        plain('terms', h.bookingTerms ? t('hotel.profile.termsYes') : ''),
      ],
      housekeeping: [
        amount('buffer', h.cleaningBufferMinutes, d.cleaningBufferMinutes, 'minute'),
        param('resetHousekeeping', onOff(h.resetHousekeepingOnDayClose), h.resetHousekeepingOnDayClose === d.resetHousekeepingOnDayClose, onOff(d.resetHousekeepingOnDayClose)),
        param('compensation', onOff(h.compensationRequiresComplaint === true), (h.compensationRequiresComplaint ?? false) === d.compensationRequiresComplaint, onOff(d.compensationRequiresComplaint)),
      ],
      dayClose: [
        // Trống = không giới hạn, 0 = không cho mở lại (mặc định).
        param('reopen', reopen === 0 ? t('hotel.profile.reopenNever') : reopen ? unit(reopen, 'hour') : t('hotel.ph.unlimited'), reopen === d.reopenDayWithinHours, t('hotel.profile.reopenNever')),
        amount('scanDays', h.dataScanMaxDays, d.dataScanMaxDays, 'day'),
        amount('checkTimeout', h.gateCheckTimeoutSeconds, d.gateCheckTimeoutSeconds, 'second'),
        amount('runTimeout', h.gateRunTimeoutSeconds, d.gateRunTimeoutSeconds, 'second'),
        amount('batch', h.batchChunkSize, d.batchChunkSize, 'row'),
      ],
      rates: [
        { label: 'hotel.defaultServiceCharge', value: percent(h.defaultServiceCharge) },
        { label: 'hotel.defaultTaxRate', value: percent(h.defaultTaxRate) },
        { label: 'hotel.channelSyncEnabled', value: onOff(h.channelSyncEnabled === true) },
      ],
    };
    return HOTEL_GROUPS.map((g) => ({
      id: g.id,
      icon: g.id === 'general' ? 'contact_phone' : g.icon,
      title: g.id === 'general' ? 'hotel.sectionContact' : g.title,   // tên, mã, mã số thuế đã ở thẻ đầu ⇒ thẻ này chỉ còn phần liên hệ
      rows: rows[g.id].map((r) => (r.value ? r : { ...r, value: t('hotel.profile.none'), valueClass: 'g-text--muted' })),
    }));
  }
}
