// item-edit/ticket-price-for-hour-item-edit.component.ts — M3 «Hộp mốc giờ» (screens.yaml TicketPriceForHourItemForm, form-dialog dialog-lg) + M5 «Xác nhận giá bất thường».
// Hộp nhận `data.headerId` từ lưới mốc (tiêu đề cha không phải ô chọn — R-04-02-20). Giá = ct-money hậu tố «đ», số lẻ / số âm bị TỪ CHỐI kèm câu (R-04-02-17), giá 0 có ghi chú mềm.
// M5 (R-04-02-18, cảnh báo MỀM, máy chủ không chặn): trước khi ghi lấy các mốc của tiêu đề, giá bất thường ⇒ hộp «Vẫn lưu» / «Sửa lại». Không lấy được mốc khác ⇒ chỉ cảnh báo phần «lớn hơn ngưỡng».
// KHÔNG nút Xoá ở chân hộp (xoá mốc = nút dòng M6) và KHÔNG nút «Lịch sử» (nhật ký mốc ghi dưới tiêu đề — xem ở hộp tiêu đề).
// ⚠️ ngOnInit KHÔNG `override`.

import { Component, OnInit, Inject, Injector, ChangeDetectionStrategy } from '@angular/core';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { Validators } from '@angular/forms';
import { catchError, firstValueFrom, map, of } from 'rxjs';
import { patternWithMessage, rangeWithMessage } from '@core/utils/field-validators.util';
import { fMoney } from '@core/utils/money.util';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ConfirmationDialogComponent, ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import {
  HOUR_ITEM_COMPARE_SIZE, HOUR_MAX, HOUR_MIN, TicketPriceForHourItemCommand, TicketPriceForHourItemDTO,
} from '../ticket-price-for-hour.model';
import { TicketPriceForHourService } from '../ticket-price-for-hour.service';
import {
  HOUR_PRICE_FIELDS, HourPriceField, HourPriceWarning, buildItemPayload, findAbnormalPrices, isZeroPrice, priceValidator,
} from '../ticket-price-for-hour.util';

/** Số dòng lệch tối đa liệt kê trong hộp M5; phần còn lại gộp một dòng «còn N chỗ». */
const MAX_WARNING_LINES = 15;

@Component({
  selector: 'app-ticket-price-for-hour-item-edit',
  templateUrl: './ticket-price-for-hour-item-edit.component.html',
  imports: [SharedModule],
  providers: [TicketPriceForHourService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class TicketPriceForHourItemEditComponent
  extends BaseDialogModuleComponent<TicketPriceForHourItemDTO, TicketPriceForHourItemCommand, TicketPriceForHourService>
  implements OnInit {

  override modulePrefix = 'ticket-price-for-hour';

  /** Bảy ô giá theo thứ tự màn (HTML lặp). */
  readonly priceFields = HOUR_PRICE_FIELDS;

  /** Gắn service + dialogRef và khai form: giờ 0..24 và bảy giá (đều bắt buộc, R-04-02-14/16/17). */
  constructor(
    dialogRef: MatDialogRef<TicketPriceForHourItemEditComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: TicketPriceForHourItemCommand; dto: TicketPriceForHourItemDTO | null; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; headerId: number },
    injector: Injector,
  ) {
    super(injector, TicketPriceForHourService, dialogRef);
    const price = () => [null, [Validators.required, priceValidator]];
    this.form = this.fb.group({
      id: [0],
      hour: [null, [Validators.required, rangeWithMessage(HOUR_MIN, HOUR_MAX, 'ticket-price-for-hour.hourInvalid'), patternWithMessage(/^-?\d+$/, 'ticket-price-for-hour.hourInvalid')]],
      priceSunday: price(), priceMonday: price(), priceTuesday: price(), priceWednesday: price(), priceThursday: price(), priceFriday: price(), priceSaturday: price(),
    });
  }

  /** Nhờ base nạp form: có dto ⇒ gọi GetById của mốc rồi đổ form; không có ⇒ form trống (Thêm). */
  ngOnInit() {
    this.initFormWithDto(
      (form, data) => { },
      (form, rs, data) => { },
      TicketPriceForHourItemCommand,
    );
  }

  /** Nạp lại mốc mới nhất theo Id (thay GetById của tiêu đề). */
  override detailApi() {
    return this.service.item_getById(this.data.dto!.id);
  }

  /** Hộp đang THÊM mốc. */
  get isCreate(): boolean { return !this.data?.dto; }

  /** Tiêu đề hộp: «Thêm mốc giờ» / «Sửa mốc giờ». */
  get dialogTitle(): string {
    return this.translate.instant(this.isCreate ? 'ticket-price-for-hour.item.titleCreate' : 'ticket-price-for-hour.item.titleEdit');
  }

  /** Ghi chú mềm «Giá bằng 0» dưới ô (R-04-02-17); chuỗi rỗng khi không cần. */
  zeroNote(field: string): string {
    return isZeroPrice(this.form.get(field)?.value) ? 'ticket-price-for-hour.priceZero' : '';
  }

  /** Lưu: form hợp lệ ⇒ `saveItem` (footer đặt lỗi theo trường «Mốc giờ đã tồn tại» dưới ô Giờ); trả null khi người dùng chọn «Sửa lại». */
  override saveApi = (isEdit: boolean): any => {
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.saveItem(isEdit);
  };

  /**
   * Ghi mốc: dựng thân lệnh (tiêu đề cha do màn truyền) → so giá bất thường với mốc khác (R-04-02-18) → có điểm lệch thì hỏi M5, «Sửa lại» ⇒ không ghi → Create / Edit.
   * Tham số `isEdit`. Tác dụng phụ: GET danh sách mốc, có thể mở hộp M5, POST / PUT.
   */
  private async saveItem(isEdit: boolean): Promise<any> {
    const value = this.form.getRawValue();
    const id = isEdit ? this.data.dto!.id : null;
    const siblings = await firstValueFrom(this.service.item_searchPaged(this.data.headerId, { pageIndex: 1, pageSize: HOUR_ITEM_COMPARE_SIZE }).pipe(
      map((res) => (this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<TicketPriceForHourItemDTO[]>(res) ?? [] : [])),
      catchError(() => of([] as TicketPriceForHourItemDTO[])),
    ));
    const warnings = findAbnormalPrices({ ...value, id }, siblings);
    if (warnings.length && !(await this.confirmAbnormal(warnings))) return null;
    const payload = buildItemPayload(value, { headerId: this.data.headerId, id });
    return firstValueFrom(isEdit ? this.service.item_edit(payload) : this.service.item_create(payload));
  }

  /** Hộp M5 «Giá của mốc có vẻ bất thường»: liệt kê từng điểm lệch; «Vẫn lưu» ⇒ true, «Sửa lại» ⇒ false. */
  private async confirmAbnormal(warnings: HourPriceWarning[]): Promise<boolean> {
    const lines = warnings.slice(0, MAX_WARNING_LINES).map((w) => this.warningLine(w));
    if (warnings.length > MAX_WARNING_LINES) lines.push(this.translate.instant('ticket-price-for-hour.confirm.abnormal.more', { n: warnings.length - MAX_WARNING_LINES }));
    const data: ConfirmationDialogData = {
      title: this.translate.instant('ticket-price-for-hour.confirm.abnormal.title'),
      message: lines.join('\n'),
      okLabel: this.translate.instant('ticket-price-for-hour.confirm.abnormal.ok'),
      cancelLabel: this.translate.instant('ticket-price-for-hour.confirm.abnormal.cancel'),
      variant: 'warn',
    };
    const ref = this.dialog.open(ConfirmationDialogComponent, { data, disableClose: true, autoFocus: false, panelClass: ['dialog-md', 'dialog-confirmation'] });
    return !!(await firstValueFrom(ref.afterClosed()));
  }

  /** Một dòng của M5: thứ nào, mốc nào, hai giá nào. */
  private warningLine(warning: HourPriceWarning): string {
    const day = this.dayLabel(warning.field);
    if (warning.kind === 'over') {
      return this.translate.instant('ticket-price-for-hour.confirm.abnormal.over', { day, hour: warning.hour, price: fMoney(warning.price) });
    }
    return this.translate.instant('ticket-price-for-hour.confirm.abnormal.lower', {
      day,
      higher: warning.higherHour, higherPrice: fMoney(warning.higherPrice),
      lower: warning.lowerHour, lowerPrice: fMoney(warning.lowerPrice),
    });
  }

  /** Nhãn thứ của một ô giá (khoá nhãn cột / ô). */
  private dayLabel(field: HourPriceField): string {
    return this.translate.instant(`ticket-price-for-hour.${field}`);
  }
}
