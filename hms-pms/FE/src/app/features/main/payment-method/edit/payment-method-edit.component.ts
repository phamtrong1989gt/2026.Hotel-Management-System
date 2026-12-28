// edit/payment-method-edit.component.ts — M2 «Hộp thêm / sửa hình thức thanh toán» (screens.yaml PaymentMethodForm, form-dialog dual, dialog-md) + hai hộp xác nhận bespoke M3 / M4 (extraScreens PaymentMethodDeleteConfirm /
// PaymentMethodDeactivateConfirm, STUB). Gen bởi fe-developer (extends BaseDialogModuleComponent). KHÔNG luật xác nhận đổi tên (không cờ phụ, F-01-07). M6 (hàng loạt) nằm ở màn danh sách.
// Luồng «đếm trước rồi xác nhận» của M3 / M4 do helper lõi `@ui/dialogs/count-confirm` giữ (createCountConfirm: deleteGate · inDialog) — module chỉ khai API đếm + tiền tố khoá i18n; hành vi không đổi so với bản viết tay.
//   • M3 XOÁ: nút «Xóa» CHUẨN của `g-dialog-footer` + móc lõi `[beforeDelete]="checkDelete"` (footer 2.3.0): CountReferences > 0 ⇒ toast «Không thể xóa vì đã có N bản ghi khác sử dụng», KHÔNG hộp xác nhận; = 0 ⇒ hộp xác nhận chuẩn
//     (`[confirmMessage]`) → `deleteApi` chuẩn của base (service.delete). BE Delete tự đếm lại (không tin giao diện) — R-01-07-9, R-01-07-11.
//   • M4 NGỪNG SỬ DỤNG (R-01-07-8, BR-M01-039): `saveApi` khi Sửa mà Trạng thái bật → tắt VÀ còn tham chiếu ⇒ hộp cảnh báo (variant warn, «Xác nhận» / «Từ chối») nêu tổng N + số theo từng bảng; Xác nhận ⇒ Edit;
//     Từ chối ⇒ không ghi, giữ hộp. Máy chủ KHÔNG ép cờ này (api.yaml Edit) — bước chỉ ở giao diện. Không đếm được ⇒ trả lỗi, KHÔNG ghi (fail-closed).
//   • Lỗi trùng Mã / Tên hiện DƯỚI ĐÚNG Ô (R-01-07-5): BE lõi gắn khoá `field` ("Code" / "Name") vào phong bì «… đã tồn tại» ⇒ `g-dialog-footer` (2.4.0) tự đặt `{ server }` lên ô `code` / `name` và `ct-textbox` tự hiện dưới ô
//     (KHÔNG tách tiền tố câu, KHÔNG `<mat-error>` tay).
//   • Kiểm ô: `notBlank` (chuỗi toàn khoảng trắng ⇒ lỗi `required`) và `patternWithMessage(PAYMENT_METHOD_CODE_PATTERN, 'payment-method.codeFormat')` (Mã chỉ chữ không dấu / số / `_` / `-`, kiểm trên giá trị đã cắt khoảng trắng)
//     lấy từ `@core/utils/field-validators.util` — khoá lỗi mang `messageKey` nên `ct-textbox` TỰ hiện câu «Mã chỉ gồm…» dưới ô.
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, OnInit, Inject, Injector, ChangeDetectionStrategy } from '@angular/core';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { Validators } from '@angular/forms';
import { firstValueFrom, tap } from 'rxjs';
import { notBlank, patternWithMessage } from '@core/utils/field-validators.util';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { createCountConfirm } from '@ui/dialogs/count-confirm/count-confirm.factory';
import { readCountResponse } from '@ui/dialogs/count-confirm/count-confirm';
import { DeleteGateResult } from '@ui/dialogs/dialog-footer/dialog-footer.component';
import type { ContextChange } from '@core/services/role-context.service';
import { isStaleReply, sameHotel, withEditStamp } from '../../../shared/catalog-edit-stamp.util';
import {
  PAYMENT_METHOD_CODE_PATTERN,
  PaymentCommand, PaymentDTO,
} from '../payment-method.model';
import { PaymentMethodService } from '../payment-method.service';
import { openNote } from '../../../shared/open-usage.util';

@Component({
  selector: 'app-payment-method-edit',
  templateUrl: './payment-method-edit.component.html',
  imports: [SharedModule],
  providers: [PaymentMethodService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class PaymentMethodEditComponent
  extends BaseDialogModuleComponent<PaymentDTO, PaymentCommand, PaymentMethodService>
  implements OnInit {

  override modulePrefix = 'payment-method';

  /** Bộ «đếm trước rồi xác nhận» của lõi (B24): M3 `deleteGate` + M4 `inDialog` (lỗi mạng ném lại cho footer; không đếm được ⇒ không ghi, fail-closed). Dựng ở khởi tạo trường (trong ngữ cảnh inject). */
  private readonly refConfirm = createCountConfirm();

  /** Dựng hộp Thêm / Sửa: gắn service + dialogRef vào base và khai form (ô + validator khớp model.yaml / command BE; giá trị đầu null, Trạng thái bật sẵn — R-01-07-7). */
  constructor(
    dialogRef: MatDialogRef<PaymentMethodEditComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: PaymentCommand; dto: PaymentDTO; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; historyObjectNames?: string[] },
    injector: Injector,
  ) {
    super(injector, PaymentMethodService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.form = this.fb.group({
      id: [0],
      code: [null, [Validators.required, notBlank, Validators.maxLength(50), patternWithMessage(PAYMENT_METHOD_CODE_PATTERN, 'payment-method.codeFormat')]],   // R-01-07-1 · BR-M01-001/047/048 · model.yaml Code (≤ 50, a–z A–Z 0–9 _ -); ct-textbox tự hiện câu «Mã chỉ gồm…» dưới ô
      name: [null, [Validators.required, notBlank, Validators.maxLength(200)]],                                                                                  // R-01-07-2 · BR-M01-003/047 · model.yaml Name (≤ 200)
      status: [true],                                                                                                                                           // R-01-07-7 · mặc định bật (Sử dụng)
    });
  }

  /** Khởi tạo form của hộp: nhờ base nạp form — có dto ⇒ gọi GetById (nạp lại bản MỚI NHẤT, F-01-07 luồng Sửa bước 1; base cập nhật `data.dto`) và đổ vào form; không có dto ⇒ để trống (Thêm mới). */
  ngOnInit() {
    if (this.isEdit) this.form.get('code')?.disable({ emitEvent: false });   // dev 2026-12-09: Mã không đổi được sau khi tạo (R-01-07-6; máy chủ từ chối CODE_IMMUTABLE) — khoá TRƯỚC initFormWithDto (controlOptions chụp `disabled` lúc dựng); vẫn nằm trong getRawValue() nên lệnh Sửa mang đủ Mã
    this.initFormWithDto(
      (form, data) => { },
      (form, rs, data) => { },
      PaymentCommand,
    );
  }

  /** Id hình thức thanh toán đang sửa (từ lệnh hoặc DTO); 0 / undefined khi đang Thêm mới. */
  private get recordId(): number {
    return this.data?.command?.id ?? this.data?.dto?.id ?? 0;
  }

  /** Hộp đang SỬA bản ghi đã có ⇒ ô Mã chỉ đọc (dev 2026-12-09: Mã không đổi được sau khi tạo). */
  get isEdit(): boolean {
    return this.recordId > 0;
  }

  // ── ĐỔI KHÁCH SẠN KHI HỘP ĐANG MỞ (review A-140 nhóm 2 mục 1 / 2, lessons #25 — khuôn booking-status-edit) ──────────────

  /** Đơn vị của vai trò LÚC MỞ hộp — máy chủ suy khách sạn từ đơn vị (A-83), nên đơn vị đổi = khách sạn đổi. */
  private readonly openedDepartment = this.roleContext.currentDepartment;

  /** Khách sạn đã đổi sau khi mở hộp ⇒ KHÔNG gửi lệnh ghi / xoá nào nữa (bản ghi hình thức thanh toán và mọi số đếm thuộc khách sạn cũ); người dùng đóng hộp rồi mở lại từ danh sách. */
  hotelChanged = false;

  /** Ngữ cảnh đổi khi hộp đang mở (lõi gọi): làm mới tài khoản cùng đơn vị ⇒ bỏ qua; đơn vị khác lúc mở ⇒ bật `hotelChanged`. Tham số: `change` sự kiện ngữ cảnh. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedDepartment, this.roleContext.currentDepartment)) this.hotelChanged = true;
  }

  /** Phong bì lỗi «khách sạn đã đổi» cho footer (toast, giữ hộp, không ghi). */
  private hotelChangedResult(): { status: boolean; message: string } {
    return this.errorResult(this.translate.instant('payment-method.hotelChanged'));
  }

  /** Xoá CHUẨN (`service.delete`) nhưng chặn khi khách sạn đã đổi trong lúc hộp xác nhận xoá đang mở — báo câu, nhả nút, không gửi. Tham số: `done` báo footer kết quả. */
  override deleteApi = (done: (res: any) => void): void => {
    if (this.hotelChanged) { this.gSnack.warn({ title: this.hotelChangedResult().message }); done(null); return; }
    this.service.delete(this.recordId).subscribe({ next: done, error: () => done(null) });
  };

  // ── LƯU (Create / Edit) + M4 ────────────────────────────────────────────────

  /**
   * Lưu CHUẨN của hộp (ghi đè saveApi của base): form hợp lệ ⇒ `saveStatus`. Tham số `isEdit` do `g-dialog-footer` cấp (true khi hộp đang Sửa bản ghi đã có). Trả về Promise phong bì để footer toast + đóng (lỗi trùng Mã / Tên mang `field` ⇒
   * footer đặt lỗi dưới đúng ô, không toast, giữ hộp), hoặc `null` khi người dùng Từ chối M4 — footer không toast, không đóng.
   */
  override saveApi = (isEdit: boolean): any => {
    if (this.hotelChanged) return this.hotelChangedResult();   // khách sạn đã đổi ⇒ không gửi Thêm / Sửa (lessons #25)
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.saveStatus(isEdit);
  };

  /**
   * Ghi hình thức thanh toán. Thêm mới ⇒ Create. Sửa ⇒ nếu Trạng thái bật → tắt (so với `data.dto.status` vừa nạp bằng GetById) thì đếm tham chiếu MỘT lần; còn tham chiếu ⇒ hỏi M4 — Từ chối ⇒ dừng, không ghi; Xác nhận ⇒ Edit.
   * Trả NGUYÊN phong bì cho footer: thành công ⇒ toast + đóng; lỗi trùng Mã / Tên (BE gắn `field`) ⇒ footer đặt lỗi dưới đúng ô `code` / `name`; lỗi khác ⇒ footer toast cảnh báo. Tham số: `isEdit`.
   * Tác dụng phụ: gọi CountReferences (khi ngừng sử dụng), Create / Edit; có thể mở hộp M4.
   */
  private async saveStatus(isEdit: boolean): Promise<any> {
    const value = this.form.getRawValue();
    if (!isEdit) return firstValueFrom(this.service.create(value));

    const deactivating = this.data?.dto?.status === true && value.status === false;
    if (deactivating) {
      const id = this.recordId;
      // M4 (R-01-07-8, BR-M01-039): đếm tham chiếu (GET CountReferences, Index); còn tham chiếu ⇒ hộp cảnh báo (khoá `payment-method.confirm.deactivate.*`, «Bản ghi đang được N bản ghi khác sử dụng» + số theo từng bảng).
      const gate = await this.refConfirm.inDialog({
        countApi: () => this.service.countReferences(id),
        i18nPrefix: 'payment-method.confirm.deactivate',
        lineParams: (row) => ({ table: this.referenceTableLabel(row.tableName ?? ''), n: row.count, open: openNote((k, p) => this.translate.instant(k, p), 'payment-method.confirm.openNote', row) }),
      });
      if (gate.outcome === 'failed') return this.errorResult(gate.message);   // không đếm được ⇒ KHÔNG ghi (fail-closed), footer toast câu của BE
      if (gate.outcome === 'cancelled') return null;                          // Từ chối M4 ⇒ không ghi, giữ hộp, footer không toast / không đóng (R-01-07-8)
    }
    if (this.hotelChanged) return this.hotelChangedResult();   // khách sạn đổi trong lúc đếm / hỏi M4 ⇒ không gửi (lessons #25)
    return this.submitEdit(value);
  }

  /**
   * Gửi Sửa kèm mốc khoá lạc quan (A-140 C2): `expectedUpdatedDate` đọc từ `data.dto` ở LÚC GỬI — sau «Lưu» giữ hộp, footer đã thay `data.dto` bằng bản vừa lưu (phản hồi Edit có `id`) nên lần lưu sau mang mốc MỚI.
   * Máy chủ báo ERR-STATE (`field = ExpectedUpdatedDate`: người khác đã sửa / bật-tắt hàng loạt từ lúc mở hộp) ⇒ NẠP LẠI bản mới nhất (GetById qua `ngOnInit`; bỏ giá trị đang gõ — «tải lại rồi làm lại»)
   * và trả NGUYÊN phong bì: ô `expectedUpdatedDate` không có trên form nên footer toast câu của máy chủ, giữ hộp. Tham số: `value` thân lệnh từ form. Trả về: phong bì của Edit. Tác dụng phụ: PUT Edit; có thể GET GetById.
   */
  private async submitEdit(value: object): Promise<any> {
    const res = await firstValueFrom(this.service.edit(withEditStamp(value, this.data?.dto) as any));
    if (isStaleReply(this.responseAdapter.mutation(res))) this.ngOnInit();
    return res;
  }

  // ── XOÁ (M3) ────────────────────────────────────────────────────────────────

  /**
   * Móc KIỂM TRƯỚC của `g-dialog-footer` (`[beforeDelete]`): đếm tham chiếu TRƯỚC khi hỏi xác nhận xoá (M3, R-01-07-9). Còn tham chiếu ⇒ `{ ok: false, message }` — footer toast «Không thể xóa vì đã có N bản ghi khác sử dụng»,
   * KHÔNG mở hộp xác nhận, KHÔNG xoá; không còn ⇒ `{ ok: true }` ⇒ hộp xác nhận chuẩn rồi `deleteApi` chuẩn. Không đếm được (BE báo lỗi) ⇒ chặn kèm câu của BE (fail-closed). Chưa có Id (Thêm mới) ⇒ chặn, không gọi API. Tác dụng phụ: gọi CountReferences (Index).
   */
  checkDelete = async (): Promise<DeleteGateResult> => {
    const id = this.recordId;
    if (!id) return { ok: false };
    if (this.hotelChanged) return { ok: false, message: this.hotelChangedResult().message };   // khách sạn đã đổi ⇒ không đếm, không mở hộp xoá
    // Câu chặn nêu LOẠI bản ghi đang dùng (dev 2026-12-24, luật 11): lấy từ chính lần đếm; không đọc được loại ⇒ giữ câu chung có {n}.
    let blockedBy = '';
    const gate = await this.refConfirm.deleteGate({ countApi: () => this.service.countReferences(id).pipe(tap((res) => { blockedBy = this.blockingTablesOf(res); })), blockedKey: 'payment-method.deleteBlocked' });
    return gate.ok || !blockedBy ? gate : { ...gate, message: this.translate.instant('payment-method.deleteBlockedBy', { tables: blockedBy }) };
  };


  /** Liệt kê loại bản ghi đang tham chiếu từ kết quả đếm («3 Phòng, 2 Tầng»); '' khi không đọc được hoặc không còn tham chiếu. Tham số: `res` phong bì của CountReferences. */
  private blockingTablesOf(res: unknown): string {
    const read = readCountResponse(res, this.responseAdapter, '');
    return read.ok ? read.rows.map((row) => `${(row.count ?? 0).toLocaleString('vi-VN')} ${this.referenceTableLabel(row.tableName ?? '')}`).join(', ') : '';
  }
  /** Câu hỏi của hộp xác nhận xoá chuẩn của footer (M3): nêu tên hình thức thanh toán đang sửa. */
  get deleteConfirmMessage(): string {
    return this.translate.instant('payment-method.confirm.delete.message', { name: this.data?.dto?.name ?? this.form.get('name')?.value ?? '' });
  }

  /** Nhãn hiển thị của một bảng tham chiếu: tra khoá `payment-method.refTable.<tableName>` (vd Reservation → «Đơn đặt phòng»); chưa có khoá thì hiện nguyên tên bảng BE trả. Tham số: `tableName`. */
  private referenceTableLabel(tableName: string): string {
    const key = `payment-method.refTable.${tableName}`;
    const label = this.translate.instant(key);
    return label && label !== key ? label : tableName;
  }
}
