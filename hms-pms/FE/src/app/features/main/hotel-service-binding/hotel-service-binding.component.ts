// hotel-service-binding.component.ts — G1 «Gán dịch vụ cấu hình» (screens.yaml HotelServiceBindingList, type: list CỐ ĐỊNH BẢY DÒNG) — gen bởi fe-developer từ khuôn list (BaseMainModuleComponent) nhưng KHÔNG phân trang / KHÔNG hàng tìm / KHÔNG chip / KHÔNG chọn dòng / KHÔNG Excel
// (ngoại lệ FIND-NA của khung — UI-02-12-5, R-02-12-19). MÀN RIÊNG trong menu «Thiết lập ▸ Dịch vụ và sản phẩm» (sso-096) (route FE `hotel-service-binding` = RouterLink của adm.RoleController HotelServiceBinding, script sso-072; dev chốt 2026-11-22).
//   • Dữ liệu: KHÔNG có `SearchPaged` — bảng sáu mã đọc bằng GetBindings ⇒ ghi đè `searchPageApi()` (lớp nền gọi hàm này cho MỌI lần tải: mở màn · đổi khách sạn · ghi xong · «Thử lại»); phong bì `data` là mảng sáu dòng (adapter `paged` đọc `data` làm hàng).
//   • KHÔNG ô chọn Khách sạn (dev 2026-12-13, decisions #13 — thay phần ô lọc của A-88): khách sạn = đơn vị của vai trò, FE không gửi `hotelId`, máy chủ tự suy. Cột «Mã cấu hình» ẩn mặc định — người dùng đọc «Ý nghĩa».
//   • Mỗi dòng: Gán (chưa gán) · Đổi + Bỏ gán (đã gán), quyền Edit / Edit / Delete; dòng chưa gán hiện nhãn «Chưa gán» + câu hậu quả (R-02-12-12), ROOM_DAY chưa gán thêm nhãn «Bắt buộc để qua kiểm tra sẵn sàng» (R-02-12-11).
//     Chữ «Ý nghĩa» / hậu quả là chữ của FE (i18n) — DTO chỉ mang `bindingCode`. Bỏ gán LUÔN hỏi xác nhận nêu hậu quả của mã (R-02-12-16).
//   • Nút trang: Lịch sử (lõi, nhật ký CẢ module). KHÔNG nút «Lịch sử» ở dòng (bảng khoá `bindingCode`, không có `id` để lọc nhật ký) và KHÔNG `addBtn` / `editRow` (nút dòng dựng bằng `rowBtn` — nên check:history không áp HIS-02).

import { Component, DestroyRef, Injector, ChangeDetectionStrategy } from '@angular/core';
import { Observable, firstValueFrom } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state — import riêng (thiếu ⇒ ngc NG8001, tsc KHÔNG bắt)
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colStt, colAction, rowBtn,
  cellText,
} from '@ui/base/base-main-module.component';
import { ConfirmationDialogComponent } from '@ui/dialogs/confirmation/confirmation.component';
import { countConfirmDialogConfig } from '@ui/dialogs/count-confirm/count-confirm';
import { HotelServiceBindingDTO } from './hotel-service-binding.model';
import { HotelServiceBindingService } from './hotel-service-binding.service';
import type { ContextChange } from '@core/services/role-context.service';
import { contextChangeAction, deleteParamsOf, expectedServiceIdOf, withBindingTexts } from './hotel-service-binding.util';
import { HotelServiceBindingEditComponent } from './edit/hotel-service-binding-edit.component';
import { openWhenReady } from '../../shared/stable-load.util';

@Component({
  selector: 'app-hotel-service-binding',
  templateUrl: './hotel-service-binding.component.html',
  imports: [SharedModule, GEmptyStateComponent],
  providers: [HotelServiceBindingService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class HotelServiceBindingComponent extends BaseMainModuleComponent<HotelServiceBindingDTO, HotelServiceBindingService> {
  override moduleName = 'HotelServiceBinding';              // = id adm.RoleController đăng ký ở SSO (script sso-072) — quyền + «Lịch sử»
  override tableColumnSettingKey = this.moduleName;     // khoá lưu cấu hình cột
  override modulePrefix = 'hotel-service-binding';      // kebab = khoá i18n gốc = tên thư mục

  // Cột: STT · Ý nghĩa (đậm, ghim, + nhãn «Bắt buộc…») · Dịch vụ đã gán (+ nhãn «Chưa gán») · Giá · Thuế (%) · Phí dịch vụ (%) · Khi chưa gán (KHÔNG khai width: nhận phần dư để cột thao tác không giãn) · thao tác.
  // «Mã cấu hình» (mã kỹ thuật ROOM_DAY…) và «Mã dịch vụ» ẨN MẶC ĐỊNH — bật lại ở nút bánh răng.
  // KHÔNG ô chọn dòng (không có hàng loạt), KHÔNG ô lọc ở tiêu đề cột (FIND-NA), KHÔNG sắp (bảy dòng cố định theo thứ tự danh mục — R-02-12-19).
  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('meaning', { width: '200px', sticky: true, sortable: false, cell: cellText('strong', { wrap: true, suffixText: { field: 'requiredLabel', color: 'warn' } }) }),
    col('bindingCode', { codeLength: 12, hidden: true, sortable: false, cell: cellText() }),
    col('serviceCode', { width: '190px', hidden: true, sortable: false, cell: cellText() }),
    col('serviceName', { width: '220px', sortable: false, cell: cellText(undefined, { wrap: true, suffixText: { field: 'unassignedLabel', color: 'muted' } }) }),
    col('price', { width: '115px', align: 'right', sortable: false, cell: { type: 'price' } }),
    col('taxRateText', { width: '70px', align: 'right', sortable: false, cell: cellText() }),
    col('serviceChargeText', { width: '90px', align: 'right', sortable: false, cell: cellText() }),
    col('consequence', { sortable: false, cell: cellText('muted', { wrap: true }) }),
    colAction(),
  ];

  /** Đơn vị của vai trò ứng với dữ liệu đang hiện — máy chủ suy khách sạn từ đơn vị (A-83), nên đơn vị đổi = khách sạn đổi. */
  private loadedDepartment = this.roleContext.currentDepartment;

  /** Lượt khách sạn: tăng mỗi lần đổi khách sạn; việc bắt đầu ở lượt cũ (hộp xác nhận Bỏ gán đang mở) KHÔNG được gửi (A-140 C7, lessons #25 — khuôn Floor). */
  private hotelTurn = 0;

  /**
   * FAIL-CLOSED quyền (RD-75): `hasRole(undefined)` của lõi trả TRUE, nên quyền spec khai mà DB chưa có RoleAction phải nhận khoá giả — nếu không nút hiện cho MỌI người rồi bấm ra 403.
   * Quyền của màn (api.yaml permission:): Index (GetBindings · SearchEligibleServices) · Edit (SaveBinding) · Delete (DeleteBinding).
   */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Edit', 'Delete']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /** Đang nạp trước danh sách để mở hộp Gán / Đổi (chặn bấm đúp). */
  private openingDialog = false;

  /** Huỷ lượt nạp trước khi hộp chưa mở (rời màn / đổi khách sạn). */
  private cancelOpening: (() => void) | null = null;

  /** Dựng màn: gắn service vào lớp nền (lần tải đầu do lớp nền gọi `searchPageApi`). */
  constructor(injector: Injector) {
    super(injector, HotelServiceBindingService);
    injector.get(DestroyRef).onDestroy(() => this.cancelOpening?.());
  }

  /**
   * Ngữ cảnh đổi tại chỗ (A-83, A-97; khuôn Floor — A-140 C7, lessons #25), quyết bằng `contextChangeAction`: cùng đơn vị ⇒ tải lại bảng. Đơn vị khác ⇒ khách sạn khác: tăng lượt, BỎ dòng cũ rồi tải bảng của khách sạn mới.
   * Tham số: `change` sự kiện ngữ cảnh. Tác dụng phụ: GetBindings.
   */
  protected override onContextChanged(change: ContextChange): void {
    const action = contextChangeAction(change.kind, this.loadedDepartment, this.roleContext.currentDepartment);
    if (action === 'ignore') return;
    if (action === 'reset') {
      this.loadedDepartment = this.roleContext.currentDepartment;
      this.hotelTurn++;
      this.cancelOpening?.();
      this.listData = [];
    }
    this.search();
  }

  /**
   * Tải bảng bảy dòng (ghi đè `searchPageApi` của lớp nền — màn KHÔNG có `SearchPaged`): GetBindings của khách sạn của vai trò. Chỉ gọi khi màn mở / đổi khách sạn / ghi xong / «Thử lại».
   * Trả về: Observable phong bì có `data` là mảng bảy dòng.
   */
  override searchPageApi(): Observable<any> {
    return this.service.getBindings();
  }

  /**
   * Sau MỖI lần tải bảng thành công: gắn chữ FE vào từng dòng (`withBindingTexts` — ý nghĩa, hậu quả khi thiếu mã, nhãn «Chưa gán», nhãn «Bắt buộc để qua kiểm tra sẵn sàng» cho ROOM_DAY) bằng i18n.
   * Sửa TẠI CHỖ các dòng vừa tải (không gọi mạng); đổi ngôn ngữ giữa chừng thì tải lại mới đổi chữ.
   */
  override afterLoadData(): void {
    super.afterLoadData();
    withBindingTexts(this.listData, {
      meaning: (code) => this.translate.instant(`hotel-service-binding.code.${code}.meaning`),
      consequence: (code) => this.translate.instant(`hotel-service-binding.code.${code}.consequence`),
      unassigned: this.translate.instant('hotel-service-binding.unassigned'),
      required: this.translate.instant('hotel-service-binding.requiredForReadiness'),
    });
  }

  // historyPageAction BẮT BUỘC cho màn có thanh nút (gate check:history); baseHelpAction tự ẩn khi i18n chưa có {prefix}.helpBody.
  // Nút trang theo screens.yaml: Lịch sử (lõi). KHÔNG Thêm / Xuất / Nhập (sáu mã cố định, KHÔNG Excel).
  get pageActions() {
    return [
      this.historyPageAction,
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  // Nút dòng: Gán (dòng chưa gán) · Đổi (đã gán) · Bỏ gán (đã gán) — nút icon `out`, `show` theo dữ liệu dòng, quyền Edit / Edit / Delete. KHÔNG `historyRowAction` (dòng không có `id`).
  get rowActions() {
    return [
      rowBtn('add_link', (el: HotelServiceBindingDTO) => this.openEditDialogLocal(el), { tooltip: this.translate.instant('hotel-service-binding.rowAssign'), role: this.roleKey.Edit, out: true, show: (el: HotelServiceBindingDTO) => !el?.isAssigned }),
      rowBtn('swap_horiz', (el: HotelServiceBindingDTO) => this.openEditDialogLocal(el), { tooltip: this.translate.instant('hotel-service-binding.rowChange'), role: this.roleKey.Edit, out: true, show: (el: HotelServiceBindingDTO) => !!el?.isAssigned }),
      rowBtn('link_off', (el: HotelServiceBindingDTO) => this.unbind(el), { tooltip: this.translate.instant('hotel-service-binding.rowUnassign'), role: this.roleKey.Delete, out: true, color: 'danger', show: (el: HotelServiceBindingDTO) => !!el?.isAssigned }),
    ];
  }

  /**
   * Mở hộp Gán / Đổi dịch vụ (G2, `dialog-lg`, dùng chung): NẠP TRƯỚC danh sách dịch vụ đủ điều kiện rồi mới mở (không nháy — `openWhenReady`), truyền dòng đang chọn. Đóng xong lớp nền tải lại bảng.
   * Tham số: `data` dòng cần Gán / Đổi. Tác dụng phụ: gọi SearchEligibleServices; mở hộp.
   */
  openEditDialogLocal(data: HotelServiceBindingDTO) {
    if (this.openingDialog) return;
    this.cancelOpening = openWhenReady(this.service.searchEligibleServices(data.bindingCode), (ready) => {
      super.openEditDialog(HotelServiceBindingEditComponent, data, 'dialog-lg', undefined, { ready });
    }, { onBusy: (busy) => (this.openingDialog = busy) });
  }

  /**
   * Bỏ gán (G3, ServiceBindingDeleteConfirm): LUÔN hỏi xác nhận nêu HẬU QUẢ của mã (R-02-12-12/16) — đối tượng (ý nghĩa của dòng · dịch vụ đang gán) + «Giao dịch đã ghi giữ nguyên dịch vụ cũ»; Huỷ / đóng ⇒ không ghi.
   * Xác nhận ⇒ DELETE /DeleteBinding/{bindingCode}: thành công ⇒ toast + tải lại bảng; máy chủ báo lỗi (phong bì `status` false) ⇒ toast cảnh báo, giữ nguyên. Tham số: `el` dòng đang bỏ gán.
   * Tác dụng phụ: mở hộp xác nhận; gọi DeleteBinding (quyền Delete).
   */
  async unbind(el: HotelServiceBindingDTO) {
    if (!el?.isAssigned) return;
    const code = el.bindingCode;
    const turn = this.hotelTurn;                                         // CHỤP lúc bấm: dòng này thuộc khách sạn của lượt này
    const params = deleteParamsOf(expectedServiceIdOf(el));              // dịch vụ ĐANG THẤY (A-142)
    const ok = await firstValueFrom(this.dialog.open(ConfirmationDialogComponent, {
      ...countConfirmDialogConfig(),
      data: {
        title: this.translate.instant('hotel-service-binding.confirm.unassign.title'),
        message: [
          this.translate.instant(`hotel-service-binding.code.${code}.consequence`),
          this.translate.instant('hotel-service-binding.confirm.unassign.target', { meaning: el.meaning, service: `${el.serviceCode} – ${el.serviceName}` }),
          this.translate.instant('hotel-service-binding.confirm.unassign.history'),
        ].join('\n'),
        variant: 'warn',
        okLabel: this.translate.instant('hotel-service-binding.confirm.unassign.ok'),
        cancelLabel: this.translate.instant('hotel-service-binding.confirm.unassign.cancel'),
      },
    }).afterClosed());
    if (ok !== true) return;   // Huỷ ⇒ KHÔNG ghi gì (R-02-12-16)
    if (turn !== this.hotelTurn) {                                       // đổi khách sạn khi hộp xác nhận đang mở ⇒ KHÔNG bỏ gán mã cùng tên của khách sạn MỚI
      this.gSnack.warn({ title: this.translate.instant('hotel-service-binding.hotelChanged') });
      return;
    }
    this.service.deleteBinding(code, params).subscribe({
      next: (res) => {
        const m = this.responseAdapter.mutation(res);
        if (m.ok) this.gSnack.success({ title: m.message || this.translate.instant('hotel-service-binding.unassignDone') });
        else this.gSnack.warn({ title: m.message ?? '' });   // gồm ERR-STATE (dòng đã bị người khác Đổi) ⇒ bảng nạp lại ngay dưới để thấy dịch vụ mới
        if (turn !== this.hotelTurn) return;                             // đã đổi khách sạn trong lúc gửi ⇒ không tải lại bảng cũ (onContextChanged đã tải bảng mới)
        this.searchPage();
      },
      error: () => { /* errorInterceptor đã báo (403 mã khách sạn · 404 · mạng) — giữ nguyên bảng */ },
    });
  }
}
