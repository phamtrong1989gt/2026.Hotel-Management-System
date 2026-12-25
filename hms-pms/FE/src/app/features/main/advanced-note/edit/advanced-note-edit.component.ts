// edit/advanced-note-edit.component.ts — M2 «Hộp thêm / sửa ghi chú nâng cao» (screens.yaml AdvancedNoteForm, form-dialog dual, dialog-md) + hai hộp xác nhận bespoke M3 / M4 (extraScreens AdvancedNoteDeleteConfirm /
// AdvancedNoteDeactivateConfirm, STUB). Gen bởi fe-developer (extends BaseDialogModuleComponent). KHÔNG luật xác nhận đổi tên (không cờ phụ, F-01-05). M6 (hàng loạt) nằm ở màn danh sách. Bốn ô: Mã* · Tên* · Loại (ô chọn, BỎ chọn được, trống sẵn)
// · Trạng thái (công tắc, bật sẵn) — MỘT khối không tiêu đề (4 < 5 ô ⇒ gate C30 không buộc chia nhóm).
//   • M3 XOÁ: nút «Xóa» CHUẨN của `g-dialog-footer` + móc lõi `[beforeDelete]="checkDelete"`: `refConfirm.deleteGate` đếm CountReferences > 0 ⇒ toast «Không thể xóa vì đã có N bản ghi khác sử dụng», KHÔNG hộp xác nhận;
//     = 0 ⇒ hộp xác nhận chuẩn (`[confirmMessage]`) → `deleteApi` chuẩn của base (service.delete). BE Delete tự đếm lại (không tin giao diện) — R-01-05-9, R-01-05-11.
//   • M4 NGỪNG SỬ DỤNG (R-01-05-8, BR-M01-039): `saveApi` khi Sửa mà Trạng thái bật → tắt ⇒ CountReferences MỘT lần (qua `refConfirm.inDialog`); còn tham chiếu ⇒ hộp cảnh báo (variant warn, «Xác nhận» / «Từ chối») «Ngừng sử dụng ghi chú nâng cao '[Tên]'?»
//     (`titleParams`) nêu tổng N + số theo từng bảng («Ghi chú gắn phòng: n»); Xác nhận ⇒ Edit; Từ chối ⇒ không ghi, giữ hộp. Máy chủ KHÔNG ép cờ này (decisions #11) — bước chỉ ở giao diện. Không đếm được ⇒ trả lỗi, KHÔNG ghi (fail-closed).
//   • M3 + M4 dùng helper LÕI `createCountConfirm()` (`@ui/dialogs/count-confirm/count-confirm.factory`, recipe fe-patterns §B24): `deleteGate` cho M3, `inDialog` cho M4 — module chỉ khai «gọi API đếm nào» + tiền tố khoá i18n.
//   • Lỗi theo TRƯỜNG hiện DƯỚI ĐÚNG Ô, KHÔNG chiếu tay: trùng Mã / Tên (R-01-05-5; BE lõi gắn khoá `field` "Code" / "Name") ⇒ `g-dialog-footer` đặt `{ server }` lên ô `code` / `name` và `ct-textbox` tự hiện; «Loại không hợp lệ» (TYPE_INVALID, field Type)
//     / «Trạng thái không được để trống» (field Status) ⇒ ô chọn và công tắc của lõi (Platform 2.33.0) tự hiện khoá `server` (KHÔNG `<p class="g-field__note--warn">` như module cũ).
//   • Kiểm ô: `notBlank` (chuỗi toàn khoảng trắng ⇒ lỗi `required`) và `patternWithMessage(ADVANCED_NOTE_CODE_PATTERN, 'advanced-note.codeFormat')` (Mã chỉ chữ không dấu / số / `_` / `-`, kiểm trên giá trị đã cắt khoảng trắng) lấy từ
//     `@core/utils/field-validators.util` — khoá lỗi mang `messageKey` nên `ct-textbox` TỰ hiện câu «Mã chỉ gồm…» dưới ô.
//   • Thân lệnh dựng bằng `buildSavePayload` (advanced-note-payload.util.ts): lệnh Sửa là GHI ĐÈ ĐẦY ĐỦ ⇒ LUÔN gửi `type` (null khi trống = đặt lại «Chưa phân loại»); mục «Chưa phân loại» của ô chọn trả `''` ⇒ đổi về null.
//   • «Lưu và tạo mới tiếp» (R-01-05-13) = nút «Lưu và thêm mới» MẶC ĐỊNH của footer ở chế độ thêm (decisions #8, chờ coder chốt Q2): đặt lại TOÀN form về giá trị lúc mở rồi giữ hộp — KHÔNG `[hideSaveNew]`.
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, OnInit, Inject, Injector, ChangeDetectionStrategy } from '@angular/core';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { Validators } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { notBlank, patternWithMessage } from '@core/utils/field-validators.util';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { createCountConfirm } from '@ui/dialogs/count-confirm/count-confirm.factory';
import { DeleteGateResult } from '@ui/dialogs/dialog-footer/dialog-footer.component';
import type { ContextChange } from '@core/services/role-context.service';
import { isStaleReply, sameHotel, withEditStamp } from '../../../shared/catalog-edit-stamp.util';
import {
  ADVANCED_NOTE_CODE_PATTERN,
  AdvancedNoteCommand, AdvancedNoteDTO,
} from '../advanced-note.model';
import { AdvancedNoteService } from '../advanced-note.service';
import { buildSavePayload } from '../advanced-note-payload.util';

@Component({
  selector: 'app-advanced-note-edit',
  templateUrl: './advanced-note-edit.component.html',
  imports: [SharedModule],
  providers: [AdvancedNoteService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class AdvancedNoteEditComponent
  extends BaseDialogModuleComponent<AdvancedNoteDTO, AdvancedNoteCommand, AdvancedNoteService>
  implements OnInit {

  override modulePrefix = 'advanced-note';

  /** Hộp Sửa gọi GetById ⇒ đổ dto MỘT lần khi chi tiết về, không nháy (form-dialog.md T1–T5; dev 2026-12-24 chốt review UX S6). */
  protected override readonly patchDtoOnce = true;

  /** Bộ «đếm trước rồi xác nhận» dùng chung của lõi (recipe fe-patterns §B24): dựng ở khởi tạo trường (trong ngữ cảnh inject) để lấy MatDialog · RESPONSE_ADAPTER · GSnackbarService · TranslateService. */
  private readonly refConfirm = createCountConfirm();

  /** Dựng hộp Thêm / Sửa: gắn service + dialogRef vào base và khai form (ô + validator khớp model.yaml / command BE; giá trị đầu null, Loại TRỐNG, Trạng thái bật sẵn — PRD §12, R-01-05-7 / R-01-05-10). */
  constructor(
    dialogRef: MatDialogRef<AdvancedNoteEditComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: AdvancedNoteCommand; dto: AdvancedNoteDTO; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; historyObjectNames?: string[] },
    injector: Injector,
  ) {
    super(injector, AdvancedNoteService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.form = this.fb.group({
      id: [0],
      code: [null, [Validators.required, notBlank, Validators.maxLength(50), patternWithMessage(ADVANCED_NOTE_CODE_PATTERN, 'advanced-note.codeFormat')]],   // R-01-05-1 · BR-M01-001/047/048 · model.yaml Code (≤ 50, a–z A–Z 0–9 _ -); ct-textbox tự hiện câu «Mã chỉ gồm…» dưới ô
      name: [null, [Validators.required, notBlank, Validators.maxLength(200)]],                                                                                // R-01-05-2 · BR-M01-003/047 · model.yaml Name (≤ 200)
      type: [null],                                                                                                                                            // R-01-05-10 · KHÔNG bắt buộc, KHÔNG mặc định (trống = «Chưa phân loại»); miền 0 / 1 do máy chủ kiểm (TYPE_INVALID)
      status: [true],                                                                                                                                          // R-01-05-7 · mặc định bật (Sử dụng)
    });
  }

  /** Khởi tạo form của hộp: nhờ base nạp form — có dto ⇒ gọi GetById (nạp lại bản MỚI NHẤT, F-01-05 luồng Sửa bước 1; base cập nhật `data.dto`) và đổ vào form; không có dto ⇒ để trống (Thêm mới: Loại trống, bật sẵn). */
  ngOnInit() {
    if (this.isEdit) this.form.get('code')?.disable({ emitEvent: false });   // dev 2026-12-09: Mã không đổi được sau khi tạo (R-01-05-6; máy chủ từ chối CODE_IMMUTABLE) — khoá TRƯỚC initFormWithDto (controlOptions chụp `disabled` lúc dựng); vẫn nằm trong getRawValue() nên lệnh Sửa mang đủ Mã
    this.initFormWithDto(
      (form, data) => { },
      (form, rs, data) => { },
      AdvancedNoteCommand,
    );
  }

  /** Id ghi chú nâng cao đang sửa (từ lệnh hoặc DTO); 0 / undefined khi đang Thêm mới. */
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

  /** Khách sạn đã đổi sau khi mở hộp ⇒ KHÔNG gửi lệnh ghi / xoá nào nữa (bản ghi ghi chú nâng cao và mọi số đếm thuộc khách sạn cũ); người dùng đóng hộp rồi mở lại từ danh sách. */
  hotelChanged = false;

  /** Ngữ cảnh đổi khi hộp đang mở (lõi gọi): làm mới tài khoản cùng đơn vị ⇒ bỏ qua; đơn vị khác lúc mở ⇒ bật `hotelChanged`. Tham số: `change` sự kiện ngữ cảnh. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedDepartment, this.roleContext.currentDepartment)) this.hotelChanged = true;
  }

  /** Phong bì lỗi «khách sạn đã đổi» cho footer (toast, giữ hộp, không ghi). */
  private hotelChangedResult(): { status: boolean; message: string } {
    return this.errorResult(this.translate.instant('advanced-note.hotelChanged'));
  }

  /** Xoá CHUẨN (`service.delete`) nhưng chặn khi khách sạn đã đổi trong lúc hộp xác nhận xoá đang mở — báo câu, nhả nút, không gửi. Tham số: `done` báo footer kết quả. */
  override deleteApi = (done: (res: any) => void): void => {
    if (this.hotelChanged) { this.gSnack.warn({ title: this.hotelChangedResult().message }); done(null); return; }
    this.service.delete(this.recordId).subscribe({ next: done, error: () => done(null) });
  };

  // ── LƯU (Create / Edit) + M4 ────────────────────────────────────────────────

  /**
   * Lưu CHUẨN của hộp (ghi đè saveApi của base): form hợp lệ ⇒ `saveNote`. Tham số `isEdit` do `g-dialog-footer` cấp (true khi hộp đang Sửa bản ghi đã có). Trả về Promise phong bì để footer toast + đóng (lỗi theo trường — trùng Mã / Tên,
   * TYPE_INVALID — mang `field` ⇒ footer đặt lỗi dưới đúng ô, không toast, giữ hộp), hoặc `null` khi người dùng Từ chối M4 — footer không toast, không đóng.
   */
  override saveApi = (isEdit: boolean): any => {
    if (this.hotelChanged) return this.hotelChangedResult();   // khách sạn đã đổi ⇒ không gửi Thêm / Sửa (lessons #25)
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.saveNote(isEdit);
  };

  /**
   * Ghi ghi chú nâng cao. Thân lệnh dựng bằng `buildSavePayload` (Mã / Tên đã cắt khoảng trắng; `type` null khi trống). Thêm mới ⇒ Create. Sửa ⇒ nếu Trạng thái bật → tắt (so với `data.dto.status` vừa nạp bằng GetById) thì
   * `refConfirm.inDialog` đếm tham chiếu MỘT lần; còn tham chiếu ⇒ hộp M4 (khoá i18n `advanced-note.confirm.deactivate.*`, tiêu đề nêu Tên, mỗi dòng «bảng: số») — Từ chối ⇒ trả null (không ghi, giữ hộp, không toast);
   * không đếm được ⇒ trả phong bì lỗi (KHÔNG ghi, fail-closed); Xác nhận / không còn tham chiếu ⇒ Edit.
   * Trả NGUYÊN phong bì cho footer: thành công ⇒ toast + đóng; lỗi theo trường ⇒ footer đặt lỗi dưới đúng ô; lỗi khác ⇒ footer toast cảnh báo. Tham số: `isEdit`. Tác dụng phụ: gọi CountReferences (khi ngừng sử dụng), Create / Edit; có thể mở hộp M4.
   */
  private async saveNote(isEdit: boolean): Promise<any> {
    const value = buildSavePayload(this.form.getRawValue(), isEdit);
    if (!isEdit) return firstValueFrom(this.service.create(value as AdvancedNoteCommand));

    const deactivating = this.data?.dto?.status === true && value.status === false;
    if (deactivating) {
      const gate = await this.refConfirm.inDialog({
        countApi: () => this.service.countReferences(this.recordId),
        i18nPrefix: 'advanced-note.confirm.deactivate',
        titleParams: { name: value.name },   // «Ngừng sử dụng ghi chú nâng cao '[Tên]'?» — Tên vừa nhập (đã cắt khoảng trắng)
        lineParams: (row) => ({ table: this.referenceTableLabel(row.tableName ?? ''), n: row.count }),
      });
      if (gate.outcome === 'failed') return this.errorResult(gate.message);   // không đếm được ⇒ KHÔNG ghi (fail-closed), footer toast câu của BE
      if (gate.outcome === 'cancelled') return null;                          // Từ chối M4 ⇒ không ghi, giữ hộp (R-01-05-8)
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
   * Móc KIỂM TRƯỚC của `g-dialog-footer` (`[beforeDelete]`): `refConfirm.deleteGate` đếm tham chiếu TRƯỚC khi hỏi xác nhận xoá (M3, R-01-05-9). Còn tham chiếu ⇒ `{ ok: false, message }` — footer toast «Không thể xóa vì đã có N bản ghi khác sử dụng»,
   * KHÔNG mở hộp xác nhận, KHÔNG xoá; không còn ⇒ `{ ok: true }` ⇒ hộp xác nhận chuẩn rồi `deleteApi` chuẩn. Không đếm được (BE báo lỗi) ⇒ chặn kèm câu của BE (fail-closed); lỗi mạng ⇒ footer bắt. Chưa có Id (Thêm mới) ⇒ chặn.
   * Tác dụng phụ: gọi CountReferences (Index).
   */
  checkDelete = async (): Promise<DeleteGateResult> => {
    const id = this.recordId;
    if (!id) return { ok: false };
    if (this.hotelChanged) return { ok: false, message: this.hotelChangedResult().message };   // khách sạn đã đổi ⇒ không đếm, không mở hộp xoá
    return this.refConfirm.deleteGate({ countApi: () => this.service.countReferences(id), blockedKey: 'advanced-note.deleteBlocked' });
  };

  /** Câu hỏi của hộp xác nhận xoá chuẩn của footer (M3): nêu tên ghi chú nâng cao đang sửa. */
  get deleteConfirmMessage(): string {
    return this.translate.instant('advanced-note.confirm.delete.message', { name: this.data?.dto?.name ?? this.form.get('name')?.value ?? '' });
  }

  /** Nhãn hiển thị của một bảng tham chiếu: tra khoá `advanced-note.refTable.<tableName>` (vd RoomAdvancedNote → «Ghi chú gắn phòng»); chưa có khoá thì hiện nguyên tên bảng BE trả. Tham số: `tableName`. */
  private referenceTableLabel(tableName: string): string {
    const key = `advanced-note.refTable.${tableName}`;
    const label = this.translate.instant(key);
    return label && label !== key ? label : tableName;
  }
}
