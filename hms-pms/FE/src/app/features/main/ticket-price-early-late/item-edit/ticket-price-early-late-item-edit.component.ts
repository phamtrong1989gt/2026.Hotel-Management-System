// item-edit/ticket-price-early-late-item-edit.component.ts — M3 «Hộp mốc giờ lệch» (screens.yaml TicketPriceEALCheckInItemForm, form-dialog dialog-lg) + M5 «Xác nhận giá bất thường».
// Hộp nhận `data.headerId` + `data.itemType` từ lưới của tab (loại mốc nằm ở tiêu đề hộp, KHÔNG có ô chọn — R-04-03-14). Giá = ct-money hậu tố «đ», số lẻ bị TỪ CHỐI kèm câu (R-04-03-18), giá 0 có ghi chú mềm.
// M5 (R-04-03-19, cảnh báo MỀM, máy chủ không chặn): trước khi ghi lấy các mốc cùng loại, giá bất thường ⇒ hộp «Vẫn lưu» / «Sửa lại». Không lấy được mốc khác ⇒ chỉ cảnh báo phần «lớn hơn ngưỡng».
// KHÔNG nút Xoá ở chân hộp (xoá mốc = nút dòng M6) và KHÔNG nút «Lịch sử» (nhật ký mốc ghi dưới tiêu đề — xem ở hộp tiêu đề).
// ⚠️ ngOnInit KHÔNG `override`.

import { Component, OnInit, Inject, Injector, ChangeDetectionStrategy } from '@angular/core';
import type { ContextChange } from '@core/services/role-context.service';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { Validators } from '@angular/forms';
import { catchError, firstValueFrom, map, of } from 'rxjs';
import { isStaleReply, sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { withTierStamp } from '../../../shared/rate-price.util';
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
    public override data: { command: TicketPriceEALCheckInItemCommand; dto: TicketPriceEALCheckInItemDTO | null; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; headerId: number; itemType: number; openedDepartment?: number | null },
    injector: Injector,
  ) {
    super(injector, TicketPriceEarlyLateService, dialogRef);
    // Đơn vị LÚC MỞ hộp tiêu đề cha (lưới mốc truyền); thiếu ⇒ đơn vị lúc mở hộp mốc. Đã khác ngay khi mở ⇒ chặn từ đầu (A-143).
    this.openedDepartment = data.openedDepartment !== undefined ? data.openedDepartment : this.roleContext.currentDepartment;
    this.hotelChanged = !sameHotel(this.openedDepartment, this.roleContext.currentDepartment);
    const price = () => [null, [Validators.required, priceValidator]];
    this.form = this.fb.group({
      id: [0],
      hour: [null, [Validators.required, rangeWithMessage(EAL_HOUR_MIN, EAL_HOUR_MAX, 'ticket-price-early-late.hourInvalid'), patternWithMessage(/^-?\d+$/, 'ticket-price-early-late.hourInvalid')]],
      priceSunday: price(), priceMonday: price(), priceTuesday: price(), priceWednesday: price(), priceThursday: price(), priceFriday: price(), priceSaturday: price(),
    });
  }

  // ── ĐỔI KHÁCH SẠN KHI HỘP ĐANG MỞ (A-143 — Dev chốt theo đề xuất reviewer 2026-12-03; như hộp cha, khuôn floor-edit, lessons #25) ──────────────

  /** Đơn vị của vai trò LÚC MỞ hộp tiêu đề cha — máy chủ suy khách sạn từ đơn vị (A-83), nên đơn vị đổi = khách sạn đổi. */
  private readonly openedDepartment: number | null | undefined;

  /** Khách sạn đã đổi so với lúc mở hộp cha ⇒ KHÔNG gửi Thêm / Sửa mốc; người dùng đóng hộp rồi mở lại từ danh sách. */
  hotelChanged = false;

  /** Ngữ cảnh đổi khi hộp đang mở (lõi gọi): làm mới tài khoản cùng đơn vị ⇒ bỏ qua; đơn vị khác lúc mở ⇒ bật `hotelChanged`. Tham số: `change` sự kiện ngữ cảnh. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedDepartment, this.roleContext.currentDepartment)) this.hotelChanged = true;
  }

  /** Phong bì lỗi «khách sạn đã đổi» cho footer (toast, giữ hộp, không ghi). */
  private hotelChangedResult(): { status: boolean; message: string } {
    return this.errorResult(this.translate.instant('ticket-price-early-late.hotelChanged'));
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
    if (this.hotelChanged) return this.hotelChangedResult();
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
    if (this.hotelChanged) return this.hotelChangedResult();   // khách sạn đổi trong lúc đọc mốc / hỏi M5 ⇒ không gửi (lessons #25)
    const payload = buildItemPayload(value, { headerId: this.data.headerId, type: this.data.itemType, id });
    if (!isEdit) return firstValueFrom(this.service.item_create(payload));
    // Khoá lạc quan của mốc (A-142 — Dev chốt theo đề xuất reviewer 2026-12-03): gửi kèm giờ + bảy giá của mốc LÚC MỞ hộp (`data.dto`); người khác vừa đổi mốc ⇒ ERR-STATE ⇒ báo + nạp lại.
    const res = await firstValueFrom(this.service.item_edit(withTierStamp(payload, this.data.dto)));
    return isStaleReply(this.responseAdapter.mutation(res)) ? this.reloadAfterStale(res) : res;
  }

  /**
   * ERR-STATE của khoá lạc quan (A-142): mốc đã bị người khác đổi / xoá sau lúc mở hộp ⇒ toast câu của máy chủ, NẠP LẠI mốc mới nhất (GetById của mốc — giá trị mới vào `data.dto`, form đổ lại)
   * và trả null (footer không toast «đã lưu», không đóng). Mốc đã bị xoá ⇒ GetById báo «Dữ liệu không tồn tại». Tham số: `res` phong bì của Edit. Tác dụng phụ: GET GetById.
   */
  private async reloadAfterStale(res: unknown): Promise<null> {
    this.gSnack.warn({ title: this.responseAdapter.mutation(res).message ?? '' });
    await this.reloadDetailAfterCreate();
    this.cdr.markForCheck();
    return null;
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
