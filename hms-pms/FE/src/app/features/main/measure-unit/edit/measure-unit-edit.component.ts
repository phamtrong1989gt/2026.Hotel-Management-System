// edit/measure-unit-edit.component.ts — M2 «Hộp thêm / sửa đơn vị tính» (screens.yaml MeasureUnitForm, form-dialog dual, dialog-md) + ba hộp xác nhận bespoke M3 / M4 / M5 (extraScreens MeasureUnitDeleteConfirm /
// MeasureUnitDeactivateConfirm / MeasureUnitRenameConfirm, STUB). Gen bởi fe-developer (extends BaseDialogModuleComponent). Điểm riêng so với khuôn CRUD (cùng khuôn GuestClass, thêm M5):
//   • M3 XOÁ: nút «Xóa» CHUẨN của `g-dialog-footer` + móc lõi `[beforeDelete]="checkDelete"` (footer 2.3.0): CountReferences > 0 ⇒ toast «Không thể xóa vì đã có N bản ghi khác sử dụng», KHÔNG hộp xác nhận; = 0 ⇒ hộp xác nhận chuẩn
//     (`[confirmMessage]`) → `deleteApi` chuẩn của base (service.delete). BE Delete tự đếm lại (không tin giao diện).
//   • M5 ĐỔI TÊN (R-01-03-11/12/13, BR-M01-056): `saveApi` khi Sửa mà Tên (đã cắt khoảng trắng, NFC) khác Tên đang lưu VÀ còn tham chiếu ⇒ hộp cảnh báo (variant warn, «Xác nhận đổi tên» / «Từ chối») nêu tổng N + số theo từng bảng;
//     Xác nhận ⇒ Edit gửi `confirmUnitRename: true`; Từ chối ⇒ không ghi, giữ hộp. BE vẫn TỪ CHỐI đổi tên thiếu cờ (ép ở máy chủ, kể cả gọi thẳng API).
//   • M4 NGỪNG SỬ DỤNG (R-01-03-8, BR-M01-039): cùng `saveApi`, Trạng thái bật → tắt VÀ còn tham chiếu ⇒ hộp cảnh báo (warn, «Xác nhận» / «Từ chối»). Máy chủ KHÔNG ép cờ này (decisions #8) — bước chỉ ở giao diện.
//   • Vừa đổi tên vừa tắt: CountReferences MỘT lần; M5 hiện TRƯỚC M4; từ chối ở hộp nào cũng không ghi gì; xác nhận cả hai ⇒ MỘT lệnh Edit (R-01-03-13). Không đếm được ⇒ trả lỗi, KHÔNG ghi (fail-closed).
//   • Lỗi trùng Mã / Tên hiện DƯỚI ĐÚNG Ô (R-01-03-5): BE lõi gắn khoá `field` ("Code" / "Name") vào phong bì «… đã tồn tại» ⇒ `g-dialog-footer` (2.4.0) tự đặt `{ server }` lên ô `code` / `name` và `ct-textbox` tự hiện dưới ô
//     (KHÔNG tách tiền tố câu, KHÔNG `<mat-error>` tay).
//   • Kiểm ô: `notBlank` (chuỗi toàn khoảng trắng ⇒ lỗi `required`) và `patternWithMessage(MEASURE_UNIT_CODE_PATTERN, 'measure-unit.codeFormat')` (Mã chỉ chữ không dấu / số / `_` / `-`, kiểm trên giá trị đã cắt khoảng trắng) lấy từ
//     `@core/utils/field-validators.util` — khoá lỗi mang `messageKey` nên `ct-textbox` TỰ hiện câu «Mã chỉ gồm…» dưới ô (KHÔNG `<mat-error>` tay, KHÔNG validator cục bộ — gỡ hai hàm trùng của decisions #29).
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
import type { ContextChange } from '@core/services/role-context.service';
import { isStaleReply, sameHotel, withEditStamp } from '../../../shared/catalog-edit-stamp.util';
import {
  MEASURE_UNIT_CODE_PATTERN, isUnitRenamed,
  UnitCommand, UnitDTO, UnitReferenceCountDTO,
} from '../measure-unit.model';
import { MeasureUnitService } from '../measure-unit.service';

/** Kết quả đếm tham chiếu dùng cho M4 / M5: `error` có giá trị khi không đếm được (phong bì lỗi để footer toast, KHÔNG ghi); ngược lại `items` (chỉ bảng có count > 0) + `total`. */
interface ReferenceCheck {
  error?: { status: boolean; message: string };
  items: UnitReferenceCountDTO[];
  total: number;
}

@Component({
  selector: 'app-measure-unit-edit',
  templateUrl: './measure-unit-edit.component.html',
  imports: [SharedModule],
  providers: [MeasureUnitService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class MeasureUnitEditComponent
  extends BaseDialogModuleComponent<UnitDTO, UnitCommand, MeasureUnitService>
  implements OnInit {

  override modulePrefix = 'measure-unit';

  /** Dựng hộp Thêm / Sửa: gắn service + dialogRef vào base và khai form (ô + validator khớp model.yaml / command BE; giá trị đầu null, Trạng thái bật sẵn — PRD §12). */
  constructor(
    dialogRef: MatDialogRef<MeasureUnitEditComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: UnitCommand; dto: UnitDTO; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; historyObjectNames?: string[] },
    injector: Injector,
  ) {
    super(injector, MeasureUnitService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.form = this.fb.group({
      id: [0],
      code: [null, [Validators.required, notBlank, Validators.maxLength(50), patternWithMessage(MEASURE_UNIT_CODE_PATTERN, 'measure-unit.codeFormat')]],   // R-01-03-1 · BR-M01-001/047/048 · model.yaml Code (≤ 50, a–z A–Z 0–9 _ -); validator CHUNG của lõi mang câu «Mã chỉ gồm…» — ct-textbox tự hiện dưới ô
      name: [null, [Validators.required, notBlank, Validators.maxLength(100)]],                                                                          // R-01-03-2 · BR-M01-003/047 · model.yaml Name (≤ 100)
      status: [true],                                                                                          // R-01-03-7 · mặc định bật (Sử dụng)
    });
  }

  /** Khởi tạo form của hộp: dựng `controlOptions` rồi nhờ base nạp form — có dto ⇒ gọi GetById (nạp lại bản MỚI NHẤT, F-01-03 luồng Sửa bước 1; base cập nhật `data.dto`) và đổ vào form; không có dto ⇒ để trống (Thêm mới). */
  ngOnInit() {
    this.initFormWithDto(
      (form, data) => { },
      (form, rs, data) => { },
      UnitCommand,
    );
  }

  /** Id đơn vị tính đang sửa (từ lệnh hoặc DTO); 0 / undefined khi đang Thêm mới. */
  private get recordId(): number {
    return this.data?.command?.id ?? this.data?.dto?.id ?? 0;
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
    return this.errorResult(this.translate.instant('measure-unit.hotelChanged'));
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
    const res = await firstValueFrom(this.service.edit(withEditStamp(payload, this.data?.dto) as unknown as UnitCommand));
    if (isStaleReply(this.responseAdapter.mutation(res))) this.initFormWithDto((form, data) => { }, (form, rs, data) => { }, UnitCommand);
    return res;
  }

  // ── LƯU (Create / Edit) + M5 + M4 ───────────────────────────────────────────

  /**
   * Lưu CHUẨN của hộp (ghi đè saveApi của base): form hợp lệ ⇒ `saveUnit`. Tham số `isEdit` do `g-dialog-footer` cấp (true khi hộp đang Sửa bản ghi đã có). Trả về Promise phong bì để footer toast + đóng (lỗi trùng Mã / Tên mang `field` ⇒ footer đặt lỗi dưới đúng ô, không toast, giữ hộp),
   * hoặc `null` khi người dùng Từ chối M4 / M5 — footer không toast, không đóng.
   */
  override saveApi = (isEdit: boolean): any => {
    if (this.hotelChanged) return this.hotelChangedResult();
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.saveUnit(isEdit);
  };

  /**
   * Ghi đơn vị tính. Thêm mới ⇒ Create (không cờ xác nhận — chưa có bản ghi nào tham chiếu, R-01-03-12). Sửa ⇒ nếu ĐỔI TÊN (so với `data.dto.name` vừa nạp bằng GetById) hoặc Trạng thái bật → tắt thì đếm tham chiếu MỘT lần;
   * còn tham chiếu ⇒ hỏi M5 (nếu đổi tên) TRƯỚC rồi M4 (nếu tắt) — từ chối ở hộp nào cũng dừng, không ghi; xác nhận hết ⇒ MỘT lệnh Edit mang `confirmUnitRename = true` khi đã qua M5 (R-01-03-13).
   * Trả NGUYÊN phong bì cho footer: thành công ⇒ toast + đóng; lỗi trùng Mã / Tên (BE gắn `field`) ⇒ footer đặt lỗi dưới đúng ô `code` / `name`; lỗi khác (kể cả câu «cần xác nhận đổi tên» của BE) ⇒ footer toast cảnh báo.
   * Tham số: `isEdit`. Tác dụng phụ: gọi CountReferences (khi đổi tên / ngừng sử dụng), Create / Edit; có thể mở hộp M5 / M4.
   */
  private async saveUnit(isEdit: boolean): Promise<any> {
    const value = this.form.getRawValue();
    if (!isEdit) return firstValueFrom(this.service.create(value));

    const stored = this.data?.dto;
    const renaming = isUnitRenamed(stored?.name, value.name);
    const deactivating = stored?.status === true && value.status === false;
    let confirmUnitRename = false;
    if (renaming || deactivating) {
      const refs = await this.loadReferences(this.recordId);
      if (refs.error) return refs.error;   // không đếm được ⇒ KHÔNG ghi (fail-closed), footer toast câu của BE
      if (refs.total > 0) {
        if (renaming) {
          if (!(await this.confirmRename(refs.items, refs.total))) return null;   // Từ chối M5 ⇒ không ghi, giữ hộp (R-01-03-11)
          confirmUnitRename = true;
        }
        if (deactivating && !(await this.confirmDeactivate(refs.items, refs.total))) return null;   // Từ chối M4 ⇒ không ghi, giữ hộp (R-01-03-8)
      }
    }
    if (this.hotelChanged) return this.hotelChangedResult();   // khách sạn đổi trong lúc đếm / hỏi M5 · M4 ⇒ không gửi (lessons #25)
    return this.submitEdit({ ...value, confirmUnitRename });
  }

  /**
   * Đếm tham chiếu của đơn vị đang sửa (GET CountReferences, quyền Index) cho M4 / M5. Tham số: `id` đơn vị tính. Trả về: `{ items, total }` (items chỉ gồm bảng count > 0; rỗng = không bị cản)
   * hoặc có `error` (phong bì `{ status: false, message }` khi BE báo lỗi — không ghi gì).
   */
  private async loadReferences(id: number): Promise<ReferenceCheck> {
    const res = await firstValueFrom(this.service.countReferences(id));
    const m = this.responseAdapter.mutation(res);
    if (!m.ok) return { items: [], total: 0, error: this.errorResult(m.message ?? this.translate.instant('base.msg-not-data')) };
    const payload = this.responseAdapter.payload<UnitReferenceCountDTO[]>(res);
    // Fail-closed: phản hồi THÀNH CÔNG nhưng data không phải mảng ⇒ coi như KHÔNG đếm được (không được hiểu là «không còn tham chiếu»).
    if (!Array.isArray(payload)) return { items: [], total: 0, error: this.errorResult(this.translate.instant('base.msg-not-data')) };
    return { items: payload, total: this.sumReferences(payload) };
  }

  /**
   * Mở hộp M5 «Cảnh báo đổi tên khi còn tham chiếu» (ConfirmationDialog lõi, variant warn, dialog-md, nút «Xác nhận đổi tên» / «Từ chối»): «Đơn vị tính đang được N bản ghi khác sử dụng:» + số theo từng bảng
   * + câu hậu quả (R-01-03-11, UI-01-03-4). Tham số: `items` các bảng còn tham chiếu; `total` tổng. Trả về: true khi người dùng Xác nhận đổi tên.
   */
  private async confirmRename(items: UnitReferenceCountDTO[], total: number): Promise<boolean> {
    return this.openWarning({
      title: this.translate.instant('measure-unit.confirm.rename.title'),
      message: [
        this.translate.instant('measure-unit.confirm.rename.summary', { n: total }),
        ...items.map((i) => this.translate.instant('measure-unit.confirm.rename.line', { table: this.referenceTableLabel(i.tableName), n: i.count })),
        this.translate.instant('measure-unit.confirm.rename.consequence'),
      ].join('\n'),
      okLabel: this.translate.instant('measure-unit.confirm.rename.ok'),
      cancelLabel: this.translate.instant('measure-unit.confirm.rename.cancel'),
    });
  }

  /**
   * Mở hộp M4 «Cảnh báo ngừng sử dụng khi còn tham chiếu» (ConfirmationDialog lõi, variant warn, dialog-md): «Bản ghi đang được N bản ghi khác sử dụng» + số theo từng bảng, nút Xác nhận / Từ chối (R-01-03-8, BR-M01-039).
   * Tham số: `items` các bảng còn tham chiếu; `total` tổng. Trả về: true khi người dùng Xác nhận.
   */
  private async confirmDeactivate(items: UnitReferenceCountDTO[], total: number): Promise<boolean> {
    return this.openWarning({
      title: this.translate.instant('measure-unit.confirm.deactivate.title'),
      message: [
        this.translate.instant('measure-unit.confirm.deactivate.summary', { n: total }),
        ...items.map((i) => this.translate.instant('measure-unit.confirm.deactivate.line', { table: this.referenceTableLabel(i.tableName), n: i.count })),
      ].join('\n'),
      okLabel: this.translate.instant('measure-unit.confirm.deactivate.ok'),
      cancelLabel: this.translate.instant('measure-unit.confirm.deactivate.cancel'),
    });
  }

  /**
   * Mở một hộp cảnh báo hai nút (ConfirmationDialog lõi, variant warn, `dialog-md`, không đóng khi bấm nền, không tự focus nút nào). Tham số: `base` tiêu đề + nội dung + nhãn hai nút (đã dịch).
   * Trả về: true khi người dùng bấm nút xác nhận, false khi bấm nút Từ chối / đóng.
   */
  private async openWarning(base: Pick<ConfirmationDialogData, 'title' | 'message' | 'okLabel' | 'cancelLabel'>): Promise<boolean> {
    const data: ConfirmationDialogData = { ...base, variant: 'warn' };
    const ref = this.dialog.open(ConfirmationDialogComponent, { data, disableClose: true, autoFocus: false, panelClass: ['dialog-md', 'dialog-confirmation'] });
    return !!(await firstValueFrom(ref.afterClosed()));
  }

  // ── XOÁ (M3) ────────────────────────────────────────────────────────────────

  /**
   * Móc KIỂM TRƯỚC của `g-dialog-footer` (`[beforeDelete]`): đếm tham chiếu TRƯỚC khi hỏi xác nhận xoá (M3, R-01-03-9). Còn tham chiếu ⇒ `{ ok: false, message }` — footer toast «Không thể xóa vì đã có N bản ghi khác sử dụng»,
   * KHÔNG mở hộp xác nhận, KHÔNG xoá; không còn ⇒ `{ ok: true }` ⇒ hộp xác nhận chuẩn rồi `deleteApi` chuẩn. Không đếm được (BE báo lỗi) ⇒ chặn kèm câu của BE (fail-closed). Tác dụng phụ: gọi CountReferences (Index).
   */
  checkDelete = async (): Promise<DeleteGateResult> => {
    const id = this.recordId;
    if (!id) return { ok: false };
    if (this.hotelChanged) return { ok: false, message: this.hotelChangedResult().message };
    const refs = await this.loadReferences(id);
    if (refs.error) return { ok: false, message: refs.error.message };
    return refs.total > 0 ? { ok: false, message: this.translate.instant('measure-unit.deleteBlocked', { n: refs.total }) } : { ok: true };
  };

  /** Câu hỏi của hộp xác nhận xoá chuẩn của footer (M3): nêu tên đơn vị tính đang sửa. */
  get deleteConfirmMessage(): string {
    return this.translate.instant('measure-unit.confirm.delete.message', { name: this.data?.dto?.name ?? this.form.get('name')?.value ?? '' });
  }

  /** Cộng tổng số bản ghi tham chiếu của mọi bảng. Tham số: `items` kết quả CountReferences. Trả về: tổng (0 khi rỗng). */
  private sumReferences(items: UnitReferenceCountDTO[]): number {
    return items.reduce((sum, i) => sum + (i.count ?? 0), 0);
  }

  /** Nhãn hiển thị của một bảng tham chiếu: tra khoá `measure-unit.refTable.<tableName>` (vd Service → «Dịch vụ», Product → «Sản phẩm»); chưa có khoá thì hiện nguyên tên bảng BE trả. Tham số: `tableName`. */
  private referenceTableLabel(tableName: string): string {
    const key = `measure-unit.refTable.${tableName}`;
    const label = this.translate.instant(key);
    return label && label !== key ? label : tableName;
  }
}
