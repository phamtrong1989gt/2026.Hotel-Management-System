// edit/partner-group-edit.component.ts — G2 «Hộp thêm / sửa nhóm đối tác» (screens.yaml PartnerGroupForm, form-dialog dual, dialog-md) + hộp xác nhận xoá G3 (extraScreens PartnerGroupDeleteConfirm, STUB).
// Gen bởi fe-developer (extends BaseDialogModuleComponent). Xoá hàng loạt nằm ở màn danh sách. Bốn ô: Mã* · Tên* · Nhóm OTA (ô tick, không tick sẵn) · Trạng thái (công tắc, bật sẵn) — MỘT khối không tiêu đề (4 < 5 ô ⇒ gate C30 không buộc chia nhóm).
//   • G3 XOÁ: nút «Xóa» CHUẨN của `g-dialog-footer` + móc lõi `[beforeDelete]="checkDelete"`: `refConfirm.deleteGate` đếm CountReferences > 0 ⇒ toast «Không thể xóa vì đã có N bản ghi khác sử dụng» (N = đối tác + đơn + bảng giá, mọi trạng thái), KHÔNG hộp xác nhận;
//     = 0 ⇒ hộp xác nhận chuẩn «Xóa nhóm đối tác '[Mã]'?» (`[confirmMessage]`) → `deleteApi` chuẩn của base. BE Delete tự đếm lại (không tin giao diện) — R-03-01-13/14.
//   • NGỪNG SỬ DỤNG (R-03-01-12): KHÔNG đếm, KHÔNG hộp cảnh báo, KHÔNG g-note — tắt công tắc rồi Lưu là ghi thẳng (khác Zone / Floor). Cờ Nhóm OTA đổi mọi lúc, không hộp xác nhận (R-03-01-16).
//   • Lỗi trùng Mã / Tên hiện DƯỚI ĐÚNG Ô (R-03-01-8): BE lõi gắn khoá `field` ("Code" / "Name") vào phong bì «Mã nhóm đối tác 'X' đã tồn tại» ⇒ `g-dialog-footer` đặt `{ server }` lên ô `code` / `name` và `ct-textbox` tự hiện dưới ô.
//   • PAYLOAD ĐỦ TRƯỜNG (lessons #13): `saveApi` dựng lệnh bằng hàm thuần `buildWritePayload` — luôn gửi `isOta` + `status` (boolean thật), `code`, `name`, `id` (khi Sửa) và `hotelId` = khách sạn màn đang XEM (đối chiếu ở máy chủ, A-88; null = không gửi).
//   • Kiểm ô: `notBlank` (chuỗi toàn khoảng trắng ⇒ lỗi `required`); Mã KHÔNG có luật tập ký tự.
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, OnInit, Inject, Injector, ChangeDetectionStrategy } from '@angular/core';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { Validators } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { notBlank } from '@core/utils/field-validators.util';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { createCountConfirm } from '@ui/dialogs/count-confirm/count-confirm.factory';
import { DeleteGateResult } from '@ui/dialogs/dialog-footer/dialog-footer.component';
import { PartnerGroupCommand, PartnerGroupDTO } from '../partner-group.model';
import { PartnerGroupService } from '../partner-group.service';
import { buildWritePayload } from '../partner-group.util';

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

  /** Dựng hộp Thêm / Sửa: gắn service + dialogRef vào base và khai form (ô + validator khớp model.yaml / command BE; Nhóm OTA không tick, Trạng thái bật sẵn — PRD §12). `viewedHotelId` do màn danh sách truyền (khách sạn đang xem). */
  constructor(
    dialogRef: MatDialogRef<PartnerGroupEditComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: PartnerGroupCommand; dto: PartnerGroupDTO; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; historyObjectNames?: string[]; viewedHotelId?: number | null },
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

  // ── LƯU (Create / Edit) ─────────────────────────────────────────────────────

  /**
   * Lưu CHUẨN của hộp (ghi đè saveApi của base): form hợp lệ ⇒ Create / Edit với payload ĐỦ trường. Tham số `isEdit` do `g-dialog-footer` cấp (true khi hộp đang Sửa bản ghi đã có). Trả về Promise phong bì để footer toast + đóng
   * (lỗi trùng Mã / Tên mang `field` ⇒ footer đặt lỗi lên đúng ô, không toast, giữ hộp). KHÔNG đếm tham chiếu, KHÔNG hộp xác nhận kể cả khi tắt công tắc Trạng thái (R-03-01-12). Tác dụng phụ: gọi Create / Edit.
   */
  override saveApi = (isEdit: boolean): any => {
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    const payload = buildWritePayload(this.form.getRawValue(), this.data?.viewedHotelId ?? null, isEdit);
    return firstValueFrom(isEdit ? this.service.edit(payload) : this.service.create(payload));
  };

  // ── XOÁ (G3) ────────────────────────────────────────────────────────────────

  /**
   * Móc KIỂM TRƯỚC của `g-dialog-footer` (`[beforeDelete]`): `refConfirm.deleteGate` đếm tham chiếu TRƯỚC khi hỏi xác nhận xoá (G3, R-03-01-13/14). Còn tham chiếu ⇒ `{ ok: false, message }` — footer toast «Không thể xóa vì đã có N bản ghi khác sử dụng»,
   * KHÔNG mở hộp xác nhận, KHÔNG xoá; không còn ⇒ `{ ok: true }` ⇒ hộp xác nhận chuẩn rồi `deleteApi` chuẩn. Không đếm được (BE báo lỗi) ⇒ chặn kèm câu của BE (fail-closed); lỗi mạng ⇒ footer bắt. Chưa có Id (Thêm mới) ⇒ chặn.
   * Tác dụng phụ: gọi CountReferences (Index).
   */
  checkDelete = async (): Promise<DeleteGateResult> => {
    const id = this.recordId;
    if (!id) return { ok: false };
    return this.refConfirm.deleteGate({ countApi: () => this.service.countReferences(id), blockedKey: 'partner-group.deleteBlocked' });
  };

  /** Câu hỏi của hộp xác nhận xoá chuẩn của footer (G3): nêu Mã nhóm đang sửa + lời nhắc «chưa có đối tác, đơn hay bảng giá nào tham chiếu; xoá xong mã và tên dùng lại được». */
  get deleteConfirmMessage(): string {
    return this.translate.instant('partner-group.confirm.delete.message', { code: this.data?.dto?.code ?? this.form.get('code')?.value ?? '' });
  }
}
