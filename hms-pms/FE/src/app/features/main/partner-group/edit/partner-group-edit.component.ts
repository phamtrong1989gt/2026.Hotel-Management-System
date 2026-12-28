// edit/partner-group-edit.component.ts — G2 «Hộp thêm / sửa nhóm đối tác» (screens.yaml PartnerGroupForm, form-dialog dual, dialog-md) + hộp xác nhận xoá G3 (extraScreens PartnerGroupDeleteConfirm, STUB).
// Gen bởi fe-developer (extends BaseDialogModuleComponent). Xoá hàng loạt nằm ở màn danh sách. Bốn ô: Mã* · Tên* · Nhóm OTA (ô tick, không tick sẵn) · Trạng thái (công tắc, bật sẵn) — MỘT khối không tiêu đề (4 < 5 ô ⇒ gate C30 không buộc chia nhóm).
//   • G3 XOÁ: nút «Xóa» CHUẨN của `g-dialog-footer` + móc lõi `[beforeDelete]="checkDelete"`: `refConfirm.deleteGate` đếm CountReferences > 0 ⇒ toast «Không thể xóa vì đã có N bản ghi khác sử dụng» (N = đối tác + đơn + bảng giá, mọi trạng thái), KHÔNG hộp xác nhận;
//     = 0 ⇒ hộp xác nhận chuẩn «Xóa nhóm đối tác '[Mã]'?» (`[confirmMessage]`) → `deleteApi` chuẩn của base. BE Delete tự đếm lại (không tin giao diện) — R-03-01-13/14.
//   • NGỪNG SỬ DỤNG (R-03-01-12): KHÔNG đếm, KHÔNG hộp cảnh báo, KHÔNG g-note — tắt công tắc rồi Lưu là ghi thẳng (khác Zone / Floor). Cờ Nhóm OTA đổi mọi lúc, không hộp xác nhận (R-03-01-16).
//   • Lỗi trùng Mã / Tên hiện DƯỚI ĐÚNG Ô (R-03-01-8): BE lõi gắn khoá `field` ("Code" / "Name") vào phong bì «Mã nhóm đối tác 'X' đã tồn tại» ⇒ `g-dialog-footer` đặt `{ server }` lên ô `code` / `name` và `ct-textbox` tự hiện dưới ô.
//   • PAYLOAD ĐỦ TRƯỜNG (lessons #13): `saveApi` dựng lệnh bằng hàm thuần `buildWritePayload` — luôn gửi `isOta` + `status` (boolean thật), `code`, `name`, `id` (khi Sửa) và `hotelId` = `writeHotelId` (khách sạn của vai trò đã biết lúc mở; đối chiếu ở máy chủ, A-88 / A-145).
//   • KHOÁ LẠC QUAN (A-140 C2): Sửa gửi thêm `expectedUpdatedDate` (mốc của `data.dto` lúc GỬI — hàm dùng chung `withEditStamp`); ERR-STATE ⇒ nạp lại bản mới nhất. «Lưu» giữ hộp: footer lõi thay `data.dto` bằng bản vừa lưu ⇒ lần sau gửi mốc mới.
//   • ĐỔI KHÁCH SẠN KHI HỘP MỞ (A-145, khuôn booking-status / floor): `hotelId` của lệnh = khách sạn đã biết LÚC MỞ (`writeHotelId`, khác null) ⇒ máy chủ 403 khi lệch; đơn vị của vai trò đổi THẬT (`!sameHotel`) ⇒ `hotelChanged`,
//     kiểm lại SAU MỖI await (đếm tham chiếu, Edit) — không gửi Lưu / Xoá, không nạp lại bản ghi của khách sạn cũ; báo `partner-group.hotelChanged`.
//   • Kiểm ô: `notBlank` (chuỗi toàn khoảng trắng ⇒ lỗi `required`); Mã KHÔNG có luật tập ký tự.
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, OnInit, Inject, Injector, ChangeDetectionStrategy } from '@angular/core';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { Validators } from '@angular/forms';
import { firstValueFrom, map } from 'rxjs';
import { notBlank } from '@core/utils/field-validators.util';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { createCountConfirm } from '@ui/dialogs/count-confirm/count-confirm.factory';
import { DeleteGateResult } from '@ui/dialogs/dialog-footer/dialog-footer.component';
import type { ContextChange } from '@core/services/role-context.service';
import { PartnerGroupCommand, PartnerGroupDTO } from '../partner-group.model';
import { PartnerGroupService } from '../partner-group.service';
import { buildWritePayload, type PartnerGroupWritePayload } from '../partner-group.util';
import { isStaleReply, sameHotel, withEditStamp } from '../../../shared/catalog-edit-stamp.util';
import { onlyOpenUsage } from '../../../shared/open-usage.util';

@Component({
  selector: 'app-partner-group-edit',
  templateUrl: './partner-group-edit.component.html',
  imports: [SharedModule],
  providers: [PartnerGroupService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class PartnerGroupEditComponent
  extends BaseDialogModuleComponent<PartnerGroupDTO, PartnerGroupCommand, PartnerGroupService>
  implements OnInit {

  override modulePrefix = 'partner-group';

  /** Bộ «đếm trước rồi xác nhận» dùng chung của lõi (recipe fe-patterns §B24): dựng ở khởi tạo trường (trong ngữ cảnh inject) để lấy MatDialog · RESPONSE_ADAPTER · GSnackbarService · TranslateService. */
  private readonly refConfirm = createCountConfirm();

  /** Dựng hộp Thêm / Sửa: gắn service + dialogRef vào base và khai form (ô + validator khớp model.yaml / command BE; Nhóm OTA không tick, Trạng thái bật sẵn — PRD §12). `writeHotelId` do màn danh sách truyền (khác null khi đã biết khách sạn của vai trò). */
  constructor(
    dialogRef: MatDialogRef<PartnerGroupEditComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: PartnerGroupCommand; dto: PartnerGroupDTO; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; historyObjectNames?: string[]; writeHotelId?: number | null },
    injector: Injector,
  ) {
    super(injector, PartnerGroupService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.form = this.fb.group({
      id: [0],
      code: [null, [Validators.required, notBlank, Validators.maxLength(50)]],     // R-03-01-3 · BR-M03-004 · model.yaml Code (≤ 50, KHÔNG luật tập ký tự)
      name: [null, [Validators.required, notBlank, Validators.maxLength(200)]],    // R-03-01-4 · BR-M03-006 · model.yaml Name (≤ 200)
      isOta: [false],                                                              // R-03-01-16 · BR-M03-184 · mặc định không tick
      status: [true],                                                              // R-03-01-10 · mặc định bật (Sử dụng)
    });
  }

  /** Khởi tạo form của hộp: nhờ base nạp form — có dto ⇒ gọi GetById (nạp lại bản MỚI NHẤT, F-03-01 luồng Sửa bước 1; base cập nhật `data.dto`) và đổ vào form; không có dto ⇒ giữ giá trị đầu (Thêm mới: không OTA, bật sẵn). */
  ngOnInit() {
    if (this.isEdit) this.form.get('code')?.disable({ emitEvent: false });   // dev 2026-12-09: Mã không đổi được sau khi tạo (R-03-01-9; máy chủ từ chối CODE_IMMUTABLE) — khoá TRƯỚC initFormWithDto (controlOptions chụp `disabled` lúc dựng); vẫn nằm trong getRawValue() nên lệnh Sửa mang đủ Mã
    this.initFormWithDto(
      (form, data) => { },
      (form, rs, data) => { },
      PartnerGroupCommand,
    );
  }

  /** Id nhóm đang sửa (từ lệnh hoặc DTO); 0 / undefined khi đang Thêm mới. */
  private get recordId(): number {
    return this.data?.command?.id ?? this.data?.dto?.id ?? 0;
  }

  /** Hộp đang SỬA bản ghi đã có ⇒ ô Mã chỉ đọc (dev 2026-12-09: Mã không đổi được sau khi tạo). */
  get isEdit(): boolean {
    return this.recordId > 0;
  }

  // ── ĐỔI KHÁCH SẠN KHI HỘP ĐANG MỞ (A-145, A-140 C7, lessons #25 — khuôn booking-status / floor) ──────────────

  /** Đơn vị của vai trò LÚC MỞ hộp — máy chủ suy khách sạn từ đơn vị (A-83), nên đơn vị đổi = khách sạn đổi. */
  private readonly openedDepartment = this.roleContext.currentDepartment;

  /** Khách sạn đã đổi sau khi mở hộp ⇒ KHÔNG gửi lệnh ghi / xoá nào nữa (bản ghi và số đếm thuộc khách sạn cũ); người dùng đóng hộp rồi mở lại từ danh sách. */
  hotelChanged = false;

  /** Ngữ cảnh đổi khi hộp đang mở (lõi gọi): làm mới tài khoản CÙNG đơn vị ⇒ bỏ qua; đơn vị khác lúc mở ⇒ bật `hotelChanged`. Tham số: `change` sự kiện ngữ cảnh. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedDepartment, this.roleContext.currentDepartment)) this.hotelChanged = true;
  }

  /** Phong bì lỗi «khách sạn đã đổi» cho footer (toast, giữ hộp, không ghi). */
  private hotelChangedResult(): { status: boolean; message: string } {
    return this.errorResult(this.translate.instant('partner-group.hotelChanged'));
  }

  /** Xoá CHUẨN (`service.delete`) nhưng chặn khi khách sạn đã đổi trong lúc hộp xác nhận xoá đang mở — báo câu, nhả nút, không gửi. Tham số: `done` báo footer kết quả. */
  override deleteApi = (done: (res: any) => void): void => {
    if (this.hotelChanged) { this.gSnack.warn({ title: this.hotelChangedResult().message }); done(null); return; }
    this.service.delete(this.recordId).subscribe({ next: done, error: () => done(null) });
  };

  // ── LƯU (Create / Edit) ─────────────────────────────────────────────────────

  /**
   * Lưu CHUẨN của hộp (ghi đè saveApi của base): form hợp lệ ⇒ Create / Edit với payload ĐỦ trường. Tham số `isEdit` do `g-dialog-footer` cấp (true khi hộp đang Sửa bản ghi đã có). Trả về Promise phong bì để footer toast + đóng
   * (lỗi trùng Mã / Tên mang `field` ⇒ footer đặt lỗi lên đúng ô, không toast, giữ hộp). Tắt công tắc Trạng thái mà nhóm còn đơn đang mở ⇒ hỏi trước (R-03-01-24, A-241). Tác dụng phụ: gọi Create / Edit.
   */
  override saveApi = (isEdit: boolean): any => {
    if (this.hotelChanged) return this.hotelChangedResult();
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    const payload = buildWritePayload(this.form.getRawValue(), this.data?.writeHotelId ?? null, isEdit);
    return isEdit ? this.submitEdit(payload) : firstValueFrom(this.service.create(payload));
  };

  /**
   * Sửa với khoá lạc quan (A-140 C2): thân + `expectedUpdatedDate` đọc từ bản ghi HIỆN TẠI của hộp (`data.dto` — sau «Lưu» giữ hộp, footer lõi đã thay bằng bản vừa lưu ⇒ mốc MỚI).
   * Máy chủ báo ERR-STATE (người khác đã sửa / bật-tắt hàng loạt) ⇒ nạp lại bản mới nhất (footer toast câu của máy chủ). Trả về: phong bì cho footer. Tác dụng phụ: PUT Edit; có thể GET GetById.
   */
  private async submitEdit(payload: PartnerGroupWritePayload): Promise<any> {
    if (this.data?.dto?.status === true && payload.status === false) {
      const id = this.recordId;
      // R-03-01-24 (A-241): còn đơn đặt phòng ĐANG MỞ của nhóm ⇒ nêu số đơn, hỏi trước khi Ngừng sử dụng; không còn ⇒ lưu thẳng.
      const gate = await this.refConfirm.inDialog({
        countApi: () => this.service.countReferences(id).pipe(map(onlyOpenUsage)),
        i18nPrefix: 'partner-group.confirm.deactivate',
        titleParams: { name: this.data?.dto?.name ?? payload.name },
        lineParams: (row) => ({ n: row.count }),
      });
      if (gate.outcome === 'failed') return this.errorResult(gate.message);   // không đếm được ⇒ KHÔNG ghi (fail-closed)
      if (gate.outcome === 'cancelled') return null;
      if (this.hotelChanged) return this.hotelChangedResult();   // khách sạn đổi trong lúc hỏi ⇒ không gửi (lessons #25)
    }
    const res = await firstValueFrom(this.service.edit(withEditStamp(payload, this.data?.dto)));
    if (this.hotelChanged) return res;   // khách sạn đổi trong lúc chờ Edit ⇒ KHÔNG nạp lại (GetById sẽ đọc khách sạn mới — lessons #25)
    if (isStaleReply(this.responseAdapter.mutation(res))) this.initFormWithDto((form, data) => { }, (form, rs, data) => { }, PartnerGroupCommand);
    return res;
  }

  // ── XOÁ (G3) ────────────────────────────────────────────────────────────────

  /**
   * Móc KIỂM TRƯỚC của `g-dialog-footer` (`[beforeDelete]`): `refConfirm.deleteGate` đếm tham chiếu TRƯỚC khi hỏi xác nhận xoá (G3, R-03-01-13/14). Còn tham chiếu ⇒ `{ ok: false, message }` — footer toast «Không thể xóa vì đã có N bản ghi khác sử dụng»,
   * KHÔNG mở hộp xác nhận, KHÔNG xoá; không còn ⇒ `{ ok: true }` ⇒ hộp xác nhận chuẩn rồi `deleteApi` chuẩn. Không đếm được (BE báo lỗi) ⇒ chặn kèm câu của BE (fail-closed); lỗi mạng ⇒ footer bắt. Chưa có Id (Thêm mới) ⇒ chặn.
   * Tác dụng phụ: gọi CountReferences (Index).
   */
  checkDelete = async (): Promise<DeleteGateResult> => {
    const id = this.recordId;
    if (!id) return { ok: false };
    if (this.hotelChanged) return { ok: false, message: this.hotelChangedResult().message };
    const gate = await this.refConfirm.deleteGate({ countApi: () => this.service.countReferences(id), blockedKey: 'partner-group.deleteBlocked' });
    if (this.hotelChanged) return { ok: false, message: this.hotelChangedResult().message };   // khách sạn đổi trong lúc đếm ⇒ không mở hộp xác nhận (kiểm lại SAU await)
    return gate;
  };

  /** Câu hỏi của hộp xác nhận xoá chuẩn của footer (G3): nêu Mã nhóm đang sửa + lời nhắc «chưa có đối tác, đơn hay bảng giá nào tham chiếu; xoá xong mã và tên dùng lại được». */
  get deleteConfirmMessage(): string {
    return this.translate.instant('partner-group.confirm.delete.message', { code: this.data?.dto?.code ?? this.form.get('code')?.value ?? '' });
  }
}
