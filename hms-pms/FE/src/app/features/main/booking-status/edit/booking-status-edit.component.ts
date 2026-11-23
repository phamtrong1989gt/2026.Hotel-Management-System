// edit/booking-status-edit.component.ts — M2 «Hộp thêm / sửa nguồn đặt phòng» (screens.yaml BookingStatusForm, form-dialog dual, dialog-md) + hai hộp xác nhận bespoke M3 / M4 (extraScreens BookingStatusDeleteConfirm /
// BookingStatusDeactivateConfirm, STUB). Gen bởi fe-developer (extends BaseDialogModuleComponent). Khác MeasureUnit: KHÔNG luật xác nhận đổi tên (không M5, không cờ `confirmUnitRename`, F-01-04). M6 (hàng loạt) nằm ở màn danh sách.
//   • M3 XOÁ: nút «Xóa» CHUẨN của `g-dialog-footer` + móc lõi `[beforeDelete]="checkDelete"` (footer 2.3.0): CountReferences > 0 ⇒ toast «Không thể xóa vì đã có N bản ghi khác sử dụng», KHÔNG hộp xác nhận; = 0 ⇒ hộp xác nhận chuẩn
//     (`[confirmMessage]`) → `deleteApi` chuẩn của base (service.delete). BE Delete tự đếm lại (không tin giao diện) — R-01-04-9, R-01-04-11.
//   • M4 NGỪNG SỬ DỤNG (R-01-04-8, BR-M01-039): `saveApi` khi Sửa mà Trạng thái bật → tắt VÀ còn tham chiếu ⇒ hộp cảnh báo (variant warn, «Xác nhận» / «Từ chối») nêu tổng N + số theo từng bảng; Xác nhận ⇒ Edit;
//     Từ chối ⇒ không ghi, giữ hộp. Máy chủ KHÔNG ép cờ này (decisions #7) — bước chỉ ở giao diện. Không đếm được ⇒ trả lỗi, KHÔNG ghi (fail-closed).
//   • Lỗi trùng Mã / Tên hiện DƯỚI ĐÚNG Ô (R-01-04-5): BE lõi gắn khoá `field` ("Code" / "Name") vào phong bì «… đã tồn tại» ⇒ `g-dialog-footer` (2.4.0) tự đặt `{ server }` lên ô `code` / `name` và `ct-textbox` tự hiện dưới ô
//     (KHÔNG tách tiền tố câu, KHÔNG `<mat-error>` tay).
//   • Kiểm ô: `notBlank` (chuỗi toàn khoảng trắng ⇒ lỗi `required`) và `patternWithMessage(BOOKING_STATUS_CODE_PATTERN, 'booking-status.codeFormat')` (Mã chỉ chữ không dấu / số / `_` / `-`, kiểm trên giá trị đã cắt khoảng trắng)
//     lấy từ `@core/utils/field-validators.util` — khoá lỗi mang `messageKey` nên `ct-textbox` TỰ hiện câu «Mã chỉ gồm…» dưới ô.
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, OnInit, Inject, Injector, ChangeDetectionStrategy } from '@angular/core';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { Validators } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { notBlank, patternWithMessage } from '@core/utils/field-validators.util';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ConfirmationDialogComponent, ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import { DeleteGateResult } from '@ui/dialogs/dialog-footer/dialog-footer.component';
import {
  BOOKING_STATUS_CODE_PATTERN,
  BookingStatusCommand, BookingStatusDTO, BookingStatusReferenceCountDTO,
} from '../booking-status.model';
import { BookingStatusService } from '../booking-status.service';

/** Kết quả đếm tham chiếu dùng cho M3 / M4: `error` có giá trị khi không đếm được (phong bì lỗi để footer toast, KHÔNG ghi); ngược lại `items` (chỉ bảng có count > 0) + `total`. */
interface ReferenceCheck {
  error?: { status: boolean; message: string };
  items: BookingStatusReferenceCountDTO[];
  total: number;
}

@Component({
  selector: 'app-booking-status-edit',
  templateUrl: './booking-status-edit.component.html',
  imports: [SharedModule],
  providers: [BookingStatusService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class BookingStatusEditComponent
  extends BaseDialogModuleComponent<BookingStatusDTO, BookingStatusCommand, BookingStatusService>
  implements OnInit {

  override modulePrefix = 'booking-status';

  /** Dựng hộp Thêm / Sửa: gắn service + dialogRef vào base và khai form (ô + validator khớp model.yaml / command BE; giá trị đầu null, Trạng thái bật sẵn — PRD §12). */
  constructor(
    dialogRef: MatDialogRef<BookingStatusEditComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: BookingStatusCommand; dto: BookingStatusDTO; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; historyObjectNames?: string[] },
    injector: Injector,
  ) {
    super(injector, BookingStatusService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.form = this.fb.group({
      id: [0],
      code: [null, [Validators.required, notBlank, Validators.maxLength(50), patternWithMessage(BOOKING_STATUS_CODE_PATTERN, 'booking-status.codeFormat')]],   // R-01-04-1 · BR-M01-001/047/048 · model.yaml Code (≤ 50, a–z A–Z 0–9 _ -); ct-textbox tự hiện câu «Mã chỉ gồm…» dưới ô
      name: [null, [Validators.required, notBlank, Validators.maxLength(200)]],                                                                              // R-01-04-2 · BR-M01-003/047 · model.yaml Name (≤ 200)
      status: [true],                                                                                                                                       // R-01-04-7 · mặc định bật (Sử dụng)
    });
  }

  /** Khởi tạo form của hộp: nhờ base nạp form — có dto ⇒ gọi GetById (nạp lại bản MỚI NHẤT, F-01-04 luồng Sửa bước 1; base cập nhật `data.dto`) và đổ vào form; không có dto ⇒ để trống (Thêm mới). */
  ngOnInit() {
    this.initFormWithDto(
      (form, data) => { },
      (form, rs, data) => { },
      BookingStatusCommand,
    );
  }

  /** Id nguồn đặt phòng đang sửa (từ lệnh hoặc DTO); 0 / undefined khi đang Thêm mới. */
  private get recordId(): number {
    return this.data?.command?.id ?? this.data?.dto?.id ?? 0;
  }

  // ── LƯU (Create / Edit) + M4 ────────────────────────────────────────────────

  /**
   * Lưu CHUẨN của hộp (ghi đè saveApi của base): form hợp lệ ⇒ `saveStatus`. Tham số `isEdit` do `g-dialog-footer` cấp (true khi hộp đang Sửa bản ghi đã có). Trả về Promise phong bì để footer toast + đóng (lỗi trùng Mã / Tên mang `field` ⇒
   * footer đặt lỗi dưới đúng ô, không toast, giữ hộp), hoặc `null` khi người dùng Từ chối M4 — footer không toast, không đóng.
   */
  override saveApi = (isEdit: boolean): any => {
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.saveStatus(isEdit);
  };

  /**
   * Ghi nguồn đặt phòng. Thêm mới ⇒ Create. Sửa ⇒ nếu Trạng thái bật → tắt (so với `data.dto.status` vừa nạp bằng GetById) thì đếm tham chiếu MỘT lần; còn tham chiếu ⇒ hỏi M4 — Từ chối ⇒ dừng, không ghi; Xác nhận ⇒ Edit.
   * Trả NGUYÊN phong bì cho footer: thành công ⇒ toast + đóng; lỗi trùng Mã / Tên (BE gắn `field`) ⇒ footer đặt lỗi dưới đúng ô `code` / `name`; lỗi khác ⇒ footer toast cảnh báo. Tham số: `isEdit`.
   * Tác dụng phụ: gọi CountReferences (khi ngừng sử dụng), Create / Edit; có thể mở hộp M4.
   */
  private async saveStatus(isEdit: boolean): Promise<any> {
    const value = this.form.getRawValue();
    if (!isEdit) return firstValueFrom(this.service.create(value));

    const deactivating = this.data?.dto?.status === true && value.status === false;
    if (deactivating) {
      const refs = await this.loadReferences(this.recordId);
      if (refs.error) return refs.error;   // không đếm được ⇒ KHÔNG ghi (fail-closed), footer toast câu của BE
      if (refs.total > 0 && !(await this.confirmDeactivate(refs.items, refs.total))) return null;   // Từ chối M4 ⇒ không ghi, giữ hộp (R-01-04-8)
    }
    return firstValueFrom(this.service.edit(value));
  }

  /**
   * Đếm tham chiếu của nguồn đặt phòng đang sửa (GET CountReferences, quyền Index) cho M3 / M4. Tham số: `id` nguồn đặt phòng. Trả về: `{ items, total }` (items chỉ gồm bảng count > 0; rỗng = không bị cản)
   * hoặc có `error` (phong bì `{ status: false, message }` khi BE báo lỗi — không ghi gì).
   */
  private async loadReferences(id: number): Promise<ReferenceCheck> {
    const res = await firstValueFrom(this.service.countReferences(id));
    const m = this.responseAdapter.mutation(res);
    if (!m.ok) return { items: [], total: 0, error: this.errorResult(m.message ?? this.translate.instant('base.msg-not-data')) };
    const payload = this.responseAdapter.payload<BookingStatusReferenceCountDTO[]>(res);
    // Fail-closed: phản hồi THÀNH CÔNG nhưng data không phải mảng ⇒ coi như KHÔNG đếm được (không được hiểu là «không còn tham chiếu»).
    if (!Array.isArray(payload)) return { items: [], total: 0, error: this.errorResult(this.translate.instant('base.msg-not-data')) };
    return { items: payload, total: this.sumReferences(payload) };
  }

  /**
   * Mở hộp M4 «Cảnh báo ngừng sử dụng khi còn tham chiếu» (ConfirmationDialog lõi, variant warn, dialog-md): «Bản ghi đang được N bản ghi khác sử dụng» + số theo từng bảng, nút Xác nhận / Từ chối (R-01-04-8, BR-M01-039).
   * Tham số: `items` các bảng còn tham chiếu; `total` tổng. Trả về: true khi người dùng Xác nhận.
   */
  private async confirmDeactivate(items: BookingStatusReferenceCountDTO[], total: number): Promise<boolean> {
    const data: ConfirmationDialogData = {
      title: this.translate.instant('booking-status.confirm.deactivate.title'),
      message: [
        this.translate.instant('booking-status.confirm.deactivate.summary', { n: total }),
        ...items.map((i) => this.translate.instant('booking-status.confirm.deactivate.line', { table: this.referenceTableLabel(i.tableName), n: i.count })),
      ].join('\n'),
      okLabel: this.translate.instant('booking-status.confirm.deactivate.ok'),
      cancelLabel: this.translate.instant('booking-status.confirm.deactivate.cancel'),
      variant: 'warn',
    };
    const ref = this.dialog.open(ConfirmationDialogComponent, { data, disableClose: true, autoFocus: false, panelClass: ['dialog-md', 'dialog-confirmation'] });
    return !!(await firstValueFrom(ref.afterClosed()));
  }

  // ── XOÁ (M3) ────────────────────────────────────────────────────────────────

  /**
   * Móc KIỂM TRƯỚC của `g-dialog-footer` (`[beforeDelete]`): đếm tham chiếu TRƯỚC khi hỏi xác nhận xoá (M3, R-01-04-9). Còn tham chiếu ⇒ `{ ok: false, message }` — footer toast «Không thể xóa vì đã có N bản ghi khác sử dụng»,
   * KHÔNG mở hộp xác nhận, KHÔNG xoá; không còn ⇒ `{ ok: true }` ⇒ hộp xác nhận chuẩn rồi `deleteApi` chuẩn. Không đếm được (BE báo lỗi) ⇒ chặn kèm câu của BE (fail-closed). Tác dụng phụ: gọi CountReferences (Index).
   */
  checkDelete = async (): Promise<DeleteGateResult> => {
    const id = this.recordId;
    if (!id) return { ok: false };
    const refs = await this.loadReferences(id);
    if (refs.error) return { ok: false, message: refs.error.message };
    return refs.total > 0 ? { ok: false, message: this.translate.instant('booking-status.deleteBlocked', { n: refs.total }) } : { ok: true };
  };

  /** Câu hỏi của hộp xác nhận xoá chuẩn của footer (M3): nêu tên nguồn đặt phòng đang sửa. */
  get deleteConfirmMessage(): string {
    return this.translate.instant('booking-status.confirm.delete.message', { name: this.data?.dto?.name ?? this.form.get('name')?.value ?? '' });
  }

  /** Cộng tổng số bản ghi tham chiếu của mọi bảng. Tham số: `items` kết quả CountReferences. Trả về: tổng (0 khi rỗng). */
  private sumReferences(items: BookingStatusReferenceCountDTO[]): number {
    return items.reduce((sum, i) => sum + (i.count ?? 0), 0);
  }

  /** Nhãn hiển thị của một bảng tham chiếu: tra khoá `booking-status.refTable.<tableName>` (vd Reservation → «Đơn đặt phòng»); chưa có khoá thì hiện nguyên tên bảng BE trả. Tham số: `tableName`. */
  private referenceTableLabel(tableName: string): string {
    const key = `booking-status.refTable.${tableName}`;
    const label = this.translate.instant(key);
    return label && label !== key ? label : tableName;
  }
}
