// item-edit/ticket-price-early-late-item-edit.component.ts — M3 «Hộp mốc giờ lệch» (screens.yaml TicketPriceEALCheckInItemForm, form-dialog dialog-lg) + M5 «Xác nhận giá bất thường».
// Hộp nhận `data.headerId` + `data.itemType` từ lưới của tab (loại mốc nằm ở tiêu đề hộp, KHÔNG có ô chọn — R-04-03-14). Giá = ct-money hậu tố «đ», số lẻ bị TỪ CHỐI kèm câu (R-04-03-18), giá 0 có ghi chú mềm.
// M5 (R-04-03-19, cảnh báo MỀM, máy chủ không chặn): trước khi ghi lấy các mốc cùng loại, giá bất thường ⇒ hộp «Vẫn lưu» / «Sửa lại». Không lấy được mốc khác ⇒ chỉ cảnh báo phần «lớn hơn ngưỡng».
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
  EAL_HOUR_MAX, EAL_HOUR_MIN, EAL_ITEM_COMPARE_SIZE, EAL_TYPE_CHECK_IN, TicketPriceEALCheckInItemCommand, TicketPriceEALCheckInItemDTO,
} from '../ticket-price-early-late.model';
import { TicketPriceEarlyLateService } from '../ticket-price-early-late.service';
import {
  EAL_PRICE_FIELDS, EalPriceField, EalPriceWarning, buildItemPayload, findAbnormalPrices, isZeroPrice, priceValidator,
} from '../ticket-price-early-late.util';

/** Số dòng lệch tối đa liệt kê trong hộp M5; phần còn lại gộp một dòng «còn N chỗ». */
const MAX_WARNING_LINES = 15;

@Component({
  selector: 'app-ticket-price-early-late-item-edit',
  templateUrl: './ticket-price-early-late-item-edit.component.html',
  imports: [SharedModule],
  providers: [TicketPriceEarlyLateService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class TicketPriceEarlyLateItemEditComponent
  extends BaseDialogModuleComponent<TicketPriceEALCheckInItemDTO, TicketPriceEALCheckInItemCommand, TicketPriceEarlyLateService>
  implements OnInit {

  override modulePrefix = 'ticket-price-early-late';

  /** Gắn service + dialogRef và khai form: giờ 0..24 và bảy giá (đều bắt buộc, R-04-03-15/17/18). */
  constructor(
    dialogRef: MatDialogRef<TicketPriceEarlyLateItemEditComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: TicketPriceEALCheckInItemCommand; dto: TicketPriceEALCheckInItemDTO | null; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; headerId: number; itemType: number },
    injector: Injector,
  ) {
    super(injector, TicketPriceEarlyLateService, dialogRef);
    const price = () => [null, [Validators.required, priceValidator]];
    this.form = this.fb.group({
      id: [0],
      hour: [null, [Validators.required, rangeWithMessage(EAL_HOUR_MIN, EAL_HOUR_MAX, 'ticket-price-early-late.hourInvalid'), patternWithMessage(/^-?\d+$/, 'ticket-price-early-late.hourInvalid')]],
      priceSunday: price(), priceMonday: price(), priceTuesday: price(), priceWednesday: price(), priceThursday: price(), priceFriday: price(), priceSaturday: price(),
    });
  }

  /** Nhờ base nạp form: có dto ⇒ gọi GetById của mốc rồi đổ form; không có ⇒ form trống (Thêm). */
  ngOnInit() {
    this.initFormWithDto(
      (form, data) => { },
      (form, rs, data) => { },
      TicketPriceEALCheckInItemCommand,
    );
  }

  /** Nạp lại mốc mới nhất theo Id (thay GetById của tiêu đề). */
  override detailApi() {
    return this.service.item_getById(this.data.dto!.id);
  }

  /** Hộp đang THÊM mốc. */
  get isCreate(): boolean { return !this.data?.dto; }

  /** Tiêu đề hộp: «Thêm mốc CheckIn sớm» / «Sửa mốc CheckOut muộn» (loại nằm ở tiêu đề). */
  get dialogTitle(): string {
    const kind = this.translate.instant(this.data.itemType === EAL_TYPE_CHECK_IN ? 'ticket-price-early-late.tabCheckInSom' : 'ticket-price-early-late.tabCheckOutMuon');
    return this.translate.instant(this.isCreate ? 'ticket-price-early-late.item.titleCreate' : 'ticket-price-early-late.item.titleEdit', { kind });
  }

  /** Ghi chú mềm «Giá bằng 0» dưới ô (R-04-03-18); chuỗi rỗng khi không cần. */
  zeroNote(field: string): string {
    return isZeroPrice(this.form.get(field)?.value) ? 'ticket-price-early-late.priceZero' : '';
  }

  /** Lưu: form hợp lệ ⇒ `saveItem` (footer đặt lỗi theo trường «Mốc giờ đã tồn tại» dưới ô Giờ); trả null khi người dùng chọn «Sửa lại». */
  override saveApi = (isEdit: boolean): any => {
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.saveItem(isEdit);
  };

  /**
   * Ghi mốc: dựng thân lệnh (tiêu đề cha + loại do màn truyền) → so giá bất thường với mốc cùng loại (R-04-03-19) → có điểm lệch thì hỏi M5, «Sửa lại» ⇒ không ghi → Create / Edit.
   * Tham số `isEdit`. Tác dụng phụ: GET danh sách mốc, có thể mở hộp M5, POST / PUT.
   */
  private async saveItem(isEdit: boolean): Promise<any> {
    const value = this.form.getRawValue();
    const id = isEdit ? this.data.dto!.id : null;
    const siblings = await firstValueFrom(this.service.item_searchPaged(this.data.headerId, this.data.itemType, { pageIndex: 1, pageSize: EAL_ITEM_COMPARE_SIZE }).pipe(
      map((res) => (this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<TicketPriceEALCheckInItemDTO[]>(res) ?? [] : [])),
      catchError(() => of([] as TicketPriceEALCheckInItemDTO[])),
    ));
    const warnings = findAbnormalPrices({ ...value, id, type: this.data.itemType }, siblings);
    if (warnings.length && !(await this.confirmAbnormal(warnings))) return null;
    const payload = buildItemPayload(value, { headerId: this.data.headerId, type: this.data.itemType, id });
    return firstValueFrom(isEdit ? this.service.item_edit(payload) : this.service.item_create(payload));
  }

  /** Hộp M5 «Giá của mốc có vẻ bất thường»: liệt kê từng điểm lệch; «Vẫn lưu» ⇒ true, «Sửa lại» ⇒ false. */
  private async confirmAbnormal(warnings: EalPriceWarning[]): Promise<boolean> {
    const lines = warnings.slice(0, MAX_WARNING_LINES).map((w) => this.warningLine(w));
    if (warnings.length > MAX_WARNING_LINES) lines.push(this.translate.instant('ticket-price-early-late.confirm.abnormal.more', { n: warnings.length - MAX_WARNING_LINES }));
    const data: ConfirmationDialogData = {
      title: this.translate.instant('ticket-price-early-late.confirm.abnormal.title'),
      message: lines.join('\n'),
      okLabel: this.translate.instant('ticket-price-early-late.confirm.abnormal.ok'),
      cancelLabel: this.translate.instant('ticket-price-early-late.confirm.abnormal.cancel'),
      variant: 'warn',
    };
    const ref = this.dialog.open(ConfirmationDialogComponent, { data, disableClose: true, autoFocus: false, panelClass: ['dialog-md', 'dialog-confirmation'] });
    return !!(await firstValueFrom(ref.afterClosed()));
  }

  /** Một dòng của M5: thứ nào, mốc nào, hai giá nào. */
  private warningLine(warning: EalPriceWarning): string {
    const day = this.dayLabel(warning.field);
    if (warning.kind === 'over') {
      return this.translate.instant('ticket-price-early-late.confirm.abnormal.over', { day, price: fMoney(warning.price) });
    }
    return this.translate.instant('ticket-price-early-late.confirm.abnormal.lower', {
      day,
      higher: warning.higherHour, higherPrice: fMoney(warning.higherPrice),
      lower: warning.lowerHour, lowerPrice: fMoney(warning.lowerPrice),
    });
  }

  /** Nhãn thứ của một ô giá (khoá nhãn cột / ô). */
  private dayLabel(field: EalPriceField): string {
    return this.translate.instant(`ticket-price-early-late.${field}`);
  }

  /** Bảy ô giá theo thứ tự màn (HTML lặp). */
  readonly priceFields = EAL_PRICE_FIELDS;
}
