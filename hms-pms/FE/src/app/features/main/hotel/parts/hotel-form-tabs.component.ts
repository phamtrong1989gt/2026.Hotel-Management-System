// parts/hotel-form-tabs.component.ts — THÂN hộp Thêm / Sửa khách sạn: tab dọc bảy nhóm bên trái, ô nhập của nhóm đang chọn bên phải. KHỐI HIỂN THỊ THUẦN: form, bộ ô và dữ liệu chọn do hộp đưa vào.
// Mọi nhóm LUÔN nằm trong DOM (nhóm không chọn chỉ ẩn): ô giữ giá trị, luồng lưu tìm được ô lỗi ở nhóm khác. Dấu cuối tab: thiếu ô bắt buộc / có ô lỗi.
import { ChangeDetectionStrategy, Component, inject, input, output, viewChild } from '@angular/core';
import type { FormControl, FormGroup } from '@angular/forms';
import { TranslateService } from '@ngx-translate/core';
import { Observable, of } from 'rxjs';
import type { ControlOptions } from '@core/models/app.model';
import { SharedModule } from '@ui/shared.module';
import { CtSelectForApiComponent } from '@ui/forms/ct-select-for-api/ct-select-for-api.component';
import { GImagePickerComponent } from '@ui/pickers/g-image-picker/g-image-picker.component';
import { HOTEL_BACKDATE_SILENT_DAYS, HOTEL_DEFAULTS, HOTEL_NEW_DEFAULT_SERVICE_CHARGE, HOTEL_NEW_DEFAULT_TAX_RATE, HotelDepartmentOptionDTO, HotelRateSelectItem } from '../hotel.model';
import { numOrNull } from '../hotel-payload.util';
import { HOTEL_GROUPS, HotelGroup, HotelGroupId, isFieldFlagged, isFieldMissing } from './hotel-groups';
import { HotelSideTab, HotelSideTabsComponent } from './hotel-side-tabs.component';

/** Hai ô mức thuế phí mặc định: danh sách chọn + khoá câu ghi chú theo trạng thái nạp. */
export interface HotelRateFields {
  charges: readonly HotelRateSelectItem[];
  taxes: readonly HotelRateSelectItem[];
  chargeNote: string;
  taxNote: string;
}

@Component({
  selector: 'app-hotel-form-tabs',
  standalone: true,
  imports: [SharedModule, CtSelectForApiComponent, GImagePickerComponent, HotelSideTabsComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './hotel-form-tabs.component.html',
  styleUrl: './hotel-form-tabs.component.scss',
})
export class HotelFormTabsComponent {
  private readonly translate = inject(TranslateService);

  readonly form = input.required<FormGroup>();
  readonly options = input.required<Record<string, ControlOptions>>();
  /** Công tắc kênh bán nằm ở form RIÊNG (không đi theo nút Lưu). */
  readonly channelForm = input.required<FormGroup>();
  readonly channelOptions = input.required<Record<string, ControlOptions>>();
  readonly isCreate = input(false);

  readonly group = input<HotelGroupId>('general');
  readonly groupChange = output<HotelGroupId>();

  // Ô «Đơn vị / Mã»
  readonly departmentUrl = input('');
  readonly departments = input<Observable<HotelDepartmentOptionDTO[]>>(of([]));
  readonly departmentPick = output<unknown>();
  /** Mã đang chọn khác mã đã lưu ⇒ cảnh báo thay cho ghi chú. */
  readonly codeChanged = input(false);

  /** Câu chặn ngừng sử dụng (kênh bán còn bật); rỗng ⇒ ghi chú thường. */
  readonly statusBlocked = input('');
  /** Khách sạn ĐANG LƯU là Ngừng sử dụng ⇒ câu nhắc ở đầu thân hộp + chỉ được tắt kết nối kênh bán. */
  readonly channelInactive = input(false);
  /** Phần mềm chưa nối được với kênh bán ⇒ dưới công tắc nêu lý do chưa bật được, thay câu hướng dẫn bật (A-251). */
  readonly channelUnavailable = input(false);
  readonly startDateMin = input<Date>();
  readonly startDateMax = input<Date>();
  readonly rates = input<HotelRateFields>({ charges: [], taxes: [], chargeNote: 'hotel.note.rateCharge', taxNote: 'hotel.note.rateTax' });

  /** Ô chọn logo — hộp đặt câu báo của chính ô khi ảnh bị loại. */
  readonly logoPicker = viewChild(GImagePickerComponent);

  readonly defaults = HOTEL_DEFAULTS;
  readonly newCharge = HOTEL_NEW_DEFAULT_SERVICE_CHARGE;
  readonly newTax = HOTEL_NEW_DEFAULT_TAX_RATE;
  readonly backdateDays = HOTEL_BACKDATE_SILENT_DAYS;

  private tabsCache: HotelSideTab[] = [];
  private tabsSig = '';

  /** Tab + dấu theo trạng thái form lúc này; chỉ trả mảng MỚI khi nội dung đổi. */
  get tabs(): HotelSideTab[] {
    const next = HOTEL_GROUPS.map((g) => ({ id: g.id, label: this.translate.instant(this.titleOf(g)) as string, icon: g.icon, controls: 'hotel-form-' + g.id, mark: this.markOf(g) }));
    const sig = JSON.stringify(next);
    if (sig !== this.tabsSig) { this.tabsSig = sig; this.tabsCache = next; }
    return this.tabsCache;
  }

  /** Số ô bắt buộc còn trống trên toàn form. */
  get missing(): number {
    return HOTEL_GROUPS.reduce((n, g) => n + g.fields.filter((f) => isFieldMissing(this.form(), f)).length, 0);
  }

  /** Control ảnh logo, đưa thẳng cho ô chọn ảnh của lõi. */
  get logo(): FormControl { return this.form().get('logoImage') as FormControl; }
  /** Số ký tự «Điều khoản đặt phòng» đang có, cho bộ đếm dưới ô. */
  get termsLength(): number { return `${this.form().get('bookingTerms')?.value ?? ''}`.length; }
  /** Giao dịch ghi tiền chờ tối đa = thời hạn cả lần chạy kiểm tra + 5 giây. */
  get waitSeconds(): number { return (numOrNull(this.form().get('gateRunTimeoutSeconds')?.value) ?? HOTEL_DEFAULTS.gateRunTimeoutSeconds) + 5; }

  /** Đổi nhóm đang xem; hộp giữ nhóm hiện tại nên chỉ phát ra. */
  pick(id: string): void { this.groupChange.emit(id as HotelGroupId); }

  /** Tên tab của nhóm; hộp Thêm có ô ngày hệ thống trong nhóm giờ nên dùng tên dài hơn. */
  private titleOf(g: HotelGroup): string {
    return g.id === 'hours' && this.isCreate() ? 'hotel.sectionHours' : g.title;
  }

  /** Dấu cuối tab: có ô sai thì dấu lỗi, không thì còn ô bắt buộc trống thì dấu thiếu, đủ thì không có dấu. */
  private markOf(g: HotelGroup): HotelSideTab['mark'] {
    if (g.fields.some((f) => isFieldFlagged(this.form(), f))) return { icon: 'error', tone: 'error', text: this.translate.instant('hotel.markInvalid') };
    if (g.fields.some((f) => isFieldMissing(this.form(), f))) return { icon: 'warning', tone: 'warn', text: this.translate.instant('hotel.markMissing') };
    return undefined;
  }
}
