// edit/guest-class-edit.component.ts — M2 «Hộp thêm / sửa hạng khách» (screens.yaml GuestClassForm, form-dialog dual, dialog-md) + hai hộp xác nhận bespoke M3 / M4 (extraScreens GuestClassDeleteConfirm / GuestClassDeactivateConfirm, STUB).
// Gen bởi fe-developer (extends BaseDialogModuleComponent). Điểm riêng so với khuôn CRUD:
// Luồng «đếm trước rồi xác nhận» của M3 / M4 do helper lõi `@ui/dialogs/count-confirm` giữ (createCountConfirm: deleteGate · inDialog — khuôn payment-method-edit, A-145) — fail-closed cả khi
// phản hồi đếm thành công mà `data` không phải mảng / dòng thiếu `count` (readCountResponse của lõi), thay cho `payload ?? []` cũ.
//   • M3 XOÁ: nút «Xóa» CHUẨN của `g-dialog-footer` + móc lõi `[beforeDelete]="checkDelete"` (footer 2.3.0): CountReferences > 0 ⇒ toast «Không thể xóa vì đã có N bản ghi khác sử dụng», KHÔNG hộp xác nhận; = 0 ⇒ hộp xác nhận chuẩn (`[confirmMessage]`) → `deleteApi` chuẩn của base (service.delete). BE Delete tự đếm lại (không tin giao diện).
//   • M4 NGỪNG SỬ DỤNG: `saveApi` đếm tham chiếu khi Sửa mà Trạng thái bật → tắt (R-01-02-8, BR-M01-039): > 0 ⇒ hộp cảnh báo (variant warn, «Xác nhận» / «Từ chối») kèm số theo từng bảng; Từ chối ⇒ không ghi, giữ hộp.
//     Máy chủ KHÔNG ép cờ xác nhận (decisions #6) — bước này chỉ ở giao diện.
//   • Lỗi trùng Mã / Tên hiện DƯỚI ĐÚNG Ô (R-01-02-5): BE lõi gắn khoá `field` ("Code" / "Name") vào phong bì «… đã tồn tại» ⇒ `g-dialog-footer` (2.4.0) tự đặt `{ server }` lên ô `code` / `name` và `ct-textbox` tự hiện dưới ô
//     (KHÔNG tách tiền tố câu, KHÔNG `<mat-error>` tay — thay cách vòng của decisions #16, xem `_pending/2026-11-21_GuestClass_loi-trung-ma-ten-…`).
//   • Kiểm ô: `notBlank` (chuỗi toàn khoảng trắng ⇒ lỗi `required`) và `patternWithMessage(GUEST_CLASS_CODE_PATTERN, 'guest-class.codeFormat')` (Mã chỉ chữ không dấu / số / `_` / `-`, kiểm trên giá trị đã cắt khoảng trắng) lấy từ
//     `@core/utils/field-validators.util` — khoá lỗi mang `messageKey` nên `ct-textbox` TỰ hiện câu «Mã chỉ gồm…» dưới ô (KHÔNG `<mat-error>` tay, KHÔNG validator cục bộ — gỡ hai hàm trùng với MeasureUnit).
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
  GUEST_CLASS_CODE_PATTERN,
  GuestClassCommand, GuestClassDTO,
} from '../guest-class.model';
import { GuestClassService } from '../guest-class.service';

@Component({
  selector: 'app-guest-class-edit',
  templateUrl: './guest-class-edit.component.html',
  imports: [SharedModule],
  providers: [GuestClassService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class GuestClassEditComponent
  extends BaseDialogModuleComponent<GuestClassDTO, GuestClassCommand, GuestClassService>
  implements OnInit {

  override modulePrefix = 'guest-class';

  /** Bộ «đếm trước rồi xác nhận» của lõi (B24): M3 `deleteGate` + M4 `inDialog` (lỗi mạng ném lại cho footer; không đếm được ⇒ không ghi, fail-closed). Dựng ở khởi tạo trường (trong ngữ cảnh inject). */
  private readonly refConfirm = createCountConfirm();

  /** Dựng hộp Thêm / Sửa: gắn service + dialogRef vào base và khai form (ô + validator khớp model.yaml / command BE; giá trị đầu null, Nổi bật tắt sẵn, Trạng thái bật sẵn — PRD §12). */
  constructor(
    dialogRef: MatDialogRef<GuestClassEditComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: GuestClassCommand; dto: GuestClassDTO; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; historyObjectNames?: string[] },
    injector: Injector,
  ) {
    super(injector, GuestClassService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.form = this.fb.group({
      id: [0],
      code: [null, [Validators.required, notBlank, Validators.maxLength(50), patternWithMessage(GUEST_CLASS_CODE_PATTERN, 'guest-class.codeFormat')]],   // R-01-02-1 · BR-M01-001/047/048 · model.yaml Code (≤ 50, a–z A–Z 0–9 _ -); validator CHUNG của lõi mang câu «Mã chỉ gồm…» — ct-textbox tự hiện dưới ô
      name: [null, [Validators.required, notBlank, Validators.maxLength(200)]],                                                                          // R-01-02-2 · BR-M01-003/047 · model.yaml Name (≤ 200)
      note: [null, Validators.maxLength(2000)],                                                                  // R-01-02-10 · BR-M01-019 · model.yaml Note (≤ 2000, tuỳ chọn)
      isHighlighted: [false],                                                                                    // R-01-02-12 · mặc định tắt
      status: [true],                                                                                            // R-01-02-7 · mặc định bật (Sử dụng)
    });
  }

  /** Khởi tạo form của hộp: dựng `controlOptions` rồi nhờ base nạp form — có dto ⇒ gọi GetById (nạp lại bản MỚI NHẤT, F-01-02 luồng Sửa bước 1) và đổ vào form; không có dto ⇒ để trống (Thêm mới). */
  ngOnInit() {
    if (this.isEdit) this.form.get('code')?.disable({ emitEvent: false });   // dev 2026-12-09: Mã không đổi được sau khi tạo (R-01-02-6; máy chủ từ chối CODE_IMMUTABLE) — khoá TRƯỚC initFormWithDto (controlOptions chụp `disabled` lúc dựng); vẫn nằm trong getRawValue() nên lệnh Sửa mang đủ Mã
    this.initFormWithDto(
      (form, data) => { },
      (form, rs, data) => { },
      GuestClassCommand,
    );
  }

  /** Id hạng khách đang sửa (từ lệnh hoặc DTO); 0 / undefined khi đang Thêm mới. */
  private get recordId(): number {
    return this.data?.command?.id ?? this.data?.dto?.id ?? 0;
  }

  /** Hộp đang SỬA bản ghi đã có ⇒ ô Mã chỉ đọc (dev 2026-12-09: Mã không đổi được sau khi tạo). */
  get isEdit(): boolean {
    return this.recordId > 0;
  }

  // ── ĐỔI KHÁCH SẠN KHI HỘP ĐANG MỞ (A-140 C7, lessons #25 — khuôn `hotelTurn` của booking-status / `writeGuard` của notification-rule) ──────────────

  /** Đơn vị của vai trò LÚC MỞ hộp — máy chủ suy khách sạn từ đơn vị (A-83), nên đơn vị đổi = khách sạn đổi. */
  private readonly openedDepartment = this.roleContext.currentDepartment;

  /** Khách sạn đã đổi sau khi mở hộp ⇒ KHÔNG gửi lệnh ghi / xoá nào nữa (bản ghi và mọi số đếm thuộc khách sạn cũ); người dùng đóng hộp rồi mở lại từ danh sách. */
  hotelChanged = false;

  /** Ngữ cảnh đổi khi hộp đang mở (lõi gọi): làm mới tài khoản cùng đơn vị ⇒ bỏ qua; đơn vị khác lúc mở ⇒ bật `hotelChanged`. Tham số: `change` sự kiện ngữ cảnh. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedDepartment, this.roleContext.currentDepartment)) this.hotelChanged = true;
  }

  /** Phong bì lỗi «khách sạn đã đổi» cho footer (toast, giữ hộp, không ghi). */
  private hotelChangedResult(): { status: boolean; message: string } {
    return this.errorResult(this.translate.instant('guest-class.hotelChanged'));
  }

  /** Xoá CHUẨN (`service.delete`) nhưng chặn khi khách sạn đã đổi trong lúc hộp xác nhận xoá đang mở — báo câu, nhả nút, không gửi. Tham số: `done` báo footer kết quả. */
  override deleteApi = (done: (res: any) => void): void => {
    if (this.hotelChanged) { this.gSnack.warn({ title: this.hotelChangedResult().message }); done(null); return; }
    this.service.delete(this.recordId).subscribe({ next: done, error: () => done(null) });
  };

  // ── KHOÁ LẠC QUAN (A-140 C2) ──────────────────────────────────────────────────

  /**
   * Gửi Sửa kèm `expectedUpdatedDate` = mốc của bản ghi HIỆN TẠI của hộp (`data.dto`: GetById lúc mở; «Lưu» giữ hộp thì footer đã thay bằng bản vừa lưu — phản hồi Edit có `id`).
   * ERR-STATE (máy chủ: «đã được người khác thay đổi», trường `ExpectedUpdatedDate`) ⇒ nạp lại bản MỚI NHẤT vào hộp (GetById) rồi trả phong bì để footer toast câu của máy chủ, giữ hộp.
   * Tham số: `payload` giá trị form (+ cờ riêng của lệnh). Trả về: phong bì Edit. Tác dụng phụ: PUT Edit; có thể GET GetById.
   */
  private async submitEdit(payload: Record<string, unknown>): Promise<any> {
    const res = await firstValueFrom(this.service.edit(withEditStamp(payload, this.data?.dto) as unknown as GuestClassCommand));
    if (isStaleReply(this.responseAdapter.mutation(res))) this.initFormWithDto((form, data) => { }, (form, rs, data) => { }, GuestClassCommand);
    return res;
  }

  // ── LƯU (Create / Edit) + M4 ────────────────────────────────────────────────

  /**
   * Lưu CHUẨN của hộp (ghi đè saveApi của base): form hợp lệ ⇒ `saveGuestClass`. Tham số `isEdit` do `g-dialog-footer` cấp (true khi hộp đang Sửa bản ghi đã có). Trả về Promise phong bì để footer toast + đóng (lỗi trùng Mã / Tên mang `field` ⇒ footer đặt lỗi dưới đúng ô, không toast, giữ hộp),
   * hoặc `null` khi người dùng Từ chối M4 — footer không toast, không đóng.
   */
  override saveApi = (isEdit: boolean): any => {
    if (this.hotelChanged) return this.hotelChangedResult();
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.saveGuestClass(isEdit);
  };

  /**
   * Ghi hạng khách: Sửa mà Trạng thái bật → tắt thì đếm tham chiếu và (nếu > 0) hỏi M4 TRƯỚC; rồi gọi Create / Edit và trả NGUYÊN phong bì cho footer: thành công ⇒ toast + đóng; lỗi trùng Mã / Tên (BE gắn `field`) ⇒ footer
   * đặt lỗi dưới đúng ô `code` / `name`; lỗi khác ⇒ footer toast cảnh báo. Tham số: `isEdit`. Tác dụng phụ: gọi CountReferences (khi ngừng sử dụng), Create / Edit; có thể mở hộp M4.
   */
  private async saveGuestClass(isEdit: boolean): Promise<any> {
    const value = this.form.getRawValue();
    if (isEdit && this.data?.dto?.status === true && value.status === false) {
      const id = this.recordId;
      // M4 (R-01-02-8, BR-M01-039): đếm tham chiếu (GET CountReferences, Index); còn tham chiếu ⇒ hộp cảnh báo (khoá `guest-class.confirm.deactivate.*`, «Bản ghi đang được N bản ghi khác sử dụng» + số theo từng bảng).
      const gate = await this.refConfirm.inDialog({
        countApi: () => this.service.countReferences(id),
        i18nPrefix: 'guest-class.confirm.deactivate',
        lineParams: (row) => ({ table: this.referenceTableLabel(row.tableName ?? ''), n: row.count }),
      });
      if (gate.outcome === 'failed') return this.errorResult(gate.message);   // không đếm được (kể cả data không phải mảng) ⇒ KHÔNG ghi (fail-closed), footer toast câu
      if (gate.outcome === 'cancelled') return null;                          // Từ chối M4 ⇒ không ghi, giữ hộp (R-01-02-8)
    }
    if (this.hotelChanged) return this.hotelChangedResult();   // khách sạn đổi trong lúc đếm / hỏi M4 ⇒ không gửi (lessons #25)
    return isEdit ? this.submitEdit(value) : firstValueFrom(this.service.create(value));
  }

  // ── XOÁ (M3) ────────────────────────────────────────────────────────────────

  /**
   * Móc KIỂM TRƯỚC của `g-dialog-footer` (`[beforeDelete]`): đếm tham chiếu TRƯỚC khi hỏi xác nhận xoá (M3, R-01-02-9). Còn tham chiếu ⇒ `{ ok: false, message }` — footer toast «Không thể xóa vì đã có N bản ghi khác sử dụng»,
   * KHÔNG mở hộp xác nhận, KHÔNG xoá; không còn ⇒ `{ ok: true }` ⇒ hộp xác nhận chuẩn rồi `deleteApi` chuẩn. Không đếm được (BE báo lỗi) ⇒ chặn kèm câu của BE (fail-closed). Tác dụng phụ: gọi CountReferences (Index).
   */
  checkDelete = async (): Promise<DeleteGateResult> => {
    const id = this.recordId;
    if (!id) return { ok: false };
    if (this.hotelChanged) return { ok: false, message: this.hotelChangedResult().message };
    // Câu chặn nêu LOẠI bản ghi đang dùng (dev 2026-12-24, luật 11): lấy từ chính lần đếm; không đọc được loại ⇒ giữ câu chung có {n}.
    let blockedBy = '';
    const gate = await this.refConfirm.deleteGate({ countApi: () => this.service.countReferences(id).pipe(tap((res) => { blockedBy = this.blockingTablesOf(res); })), blockedKey: 'guest-class.deleteBlocked' });   // data không phải mảng ⇒ chặn (fail-closed)
    return gate.ok || !blockedBy ? gate : { ...gate, message: this.translate.instant('guest-class.deleteBlockedBy', { tables: blockedBy }) };
  };


  /** Liệt kê loại bản ghi đang tham chiếu từ kết quả đếm («3 Phòng, 2 Tầng»); '' khi không đọc được hoặc không còn tham chiếu. Tham số: `res` phong bì của CountReferences. */
  private blockingTablesOf(res: unknown): string {
    const read = readCountResponse(res, this.responseAdapter, '');
    return read.ok ? read.rows.map((row) => `${(row.count ?? 0).toLocaleString('vi-VN')} ${this.referenceTableLabel(row.tableName ?? '')}`).join(', ') : '';
  }
  /** Câu hỏi của hộp xác nhận xoá chuẩn của footer (M3): nêu tên hạng khách đang sửa. */
  get deleteConfirmMessage(): string {
    return this.translate.instant('guest-class.confirm.delete.message', { name: this.data?.dto?.name ?? this.form.get('name')?.value ?? '' });
  }

  /** Nhãn hiển thị của một bảng tham chiếu: tra khoá `guest-class.refTable.<tableName>` (vd Customer → «Khách hàng»); chưa có khoá thì hiện nguyên tên bảng BE trả. Tham số: `tableName`. */
  private referenceTableLabel(tableName: string): string {
    const key = `guest-class.refTable.${tableName}`;
    const label = this.translate.instant(key);
    return label && label !== key ? label : tableName;
  }
}
