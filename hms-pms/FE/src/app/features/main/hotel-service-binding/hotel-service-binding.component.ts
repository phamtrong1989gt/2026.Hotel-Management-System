// hotel-service-binding.component.ts — G1 «Gán dịch vụ cấu hình» (screens.yaml HotelServiceBindingList, type: list CỐ ĐỊNH SÁU DÒNG) — gen bởi fe-developer từ khuôn list (BaseMainModuleComponent) nhưng KHÔNG phân trang / KHÔNG hàng tìm / KHÔNG chip / KHÔNG chọn dòng / KHÔNG Excel
// (ngoại lệ FIND-NA của khung — UI-02-12-5, R-02-12-19). MÀN RIÊNG trong menu «Thiết lập ▸ Dịch vụ và sản phẩm» (sso-096) (route FE `hotel-service-binding` = RouterLink của adm.RoleController HotelServiceBinding, script sso-072; dev chốt 2026-11-22).
//   • Dữ liệu: KHÔNG có `SearchPaged` — bảng sáu mã đọc bằng GetBindings ⇒ ghi đè `searchPageApi()` (lớp nền gọi hàm này cho MỌI lần tải: mở màn · đổi khách sạn · ghi xong · «Thử lại»); phong bì `data` là mảng sáu dòng (adapter `paged` đọc `data` làm hàng).
//   • Ô lọc KHÁCH SẠN ở ĐẦU màn (A-88): `ct-select-for-api` CHỌN MỘT, danh sách do MÁY CHỦ trả (SearchHotels — hiện CHỈ khách sạn của vai trò, H1 / A-83; Q-75 mở), chọn sẵn khách sạn `isCurrent`. `hotelId` chỉ là LỰA CHỌN gửi lên (máy chủ kiểm
//     thuộc tập được phép, khác ⇒ 403 do errorInterceptor, fe-patterns §B26). Hộp Gán / Đổi nhận khách sạn đang chọn, CHỌN SẴN và KHOÁ.
//   • Mỗi dòng: Gán (chưa gán) · Đổi + Bỏ gán (đã gán), quyền Edit / Edit / Delete; dòng chưa gán hiện nhãn «Chưa gán» + câu hậu quả (R-02-12-12), ROOM_DAY chưa gán thêm nhãn «Bắt buộc để qua kiểm tra sẵn sàng» (R-02-12-11).
//     Chữ «Ý nghĩa» / hậu quả là chữ của FE (i18n) — DTO chỉ mang `bindingCode`. Bỏ gán LUÔN hỏi xác nhận nêu hậu quả của mã (R-02-12-16).
//   • Nút trang: Lịch sử (lõi, nhật ký CẢ module). KHÔNG nút «Lịch sử» ở dòng (bảng khoá `bindingCode`, không có `id` để lọc nhật ký) và KHÔNG `addBtn` / `editRow` (nút dòng dựng bằng `rowBtn` — nên check:history không áp HIS-02).

import { Component, Injector, ChangeDetectionStrategy } from '@angular/core';
import { Observable, catchError, firstValueFrom, map, of, shareReplay } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state — import riêng (thiếu ⇒ ngc NG8001, tsc KHÔNG bắt)
import { CtSelectForApiComponent } from '@ui/forms/ct-select-for-api/ct-select-for-api.component';
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colStt, colAction, rowBtn,
  cellName, cellText,
} from '@ui/base/base-main-module.component';
import { ConfirmationDialogComponent } from '@ui/dialogs/confirmation/confirmation.component';
import { countConfirmDialogConfig } from '@ui/dialogs/count-confirm/count-confirm';
import { HotelOptionDTO, HotelServiceBindingDTO } from './hotel-service-binding.model';
import { HotelServiceBindingService } from './hotel-service-binding.service';
import type { ContextChange } from '@core/services/role-context.service';
import { acceptHotels, contextChangeAction, deleteParamsOf, expectedServiceIdOf, hotelIdOrNull, hotelOptionsOf, withBindingTexts } from './hotel-service-binding.util';
import { HotelServiceBindingEditComponent } from './edit/hotel-service-binding-edit.component';

@Component({
  selector: 'app-hotel-service-binding',
  templateUrl: './hotel-service-binding.component.html',
  imports: [SharedModule, GEmptyStateComponent, CtSelectForApiComponent],
  providers: [HotelServiceBindingService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class HotelServiceBindingComponent extends BaseMainModuleComponent<HotelServiceBindingDTO, HotelServiceBindingService> {
  override moduleName = 'HotelServiceBinding';              // = id adm.RoleController đăng ký ở SSO (script sso-072) — quyền + «Lịch sử»
  override tableColumnSettingKey = this.moduleName;     // khoá lưu cấu hình cột
  override modulePrefix = 'hotel-service-binding';      // kebab = khoá i18n gốc = tên thư mục

  // Mã cấu hình = một trong SÁU hằng cố định, dài nhất «COMPENSATION» = 12 ký tự ⇒ khai `codeLength: 12` (bảng tự tính độ rộng, không «…»); Mã dịch vụ NHẬP TAY ≤ 50 (dev chưa chốt N) ⇒ 190px mặc định (cùng Zone / Floor).
  // Cột theo screens.yaml HotelServiceBindingList.columns + cột chữ FE (Ý nghĩa · hậu quả): STT · Mã cấu hình (đậm, ghim) · Ý nghĩa (+ nhãn «Bắt buộc…») · Mã dịch vụ · Dịch vụ đã gán (+ nhãn «Chưa gán») · Giá · Thuế (%) · Phí dịch vụ (%) · Hậu quả khi chưa gán · thao tác.
  // KHÔNG ô chọn dòng (không có hàng loạt), KHÔNG ô lọc ở tiêu đề cột (FIND-NA), KHÔNG sắp (sáu dòng cố định theo thứ tự danh mục — R-02-12-19).
  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('bindingCode', { codeLength: 12, sticky: true, sortable: false, cell: cellName() }),
    col('meaning', { width: '260px', sortable: false, cell: cellText('strong', { suffixText: { field: 'requiredLabel', color: 'warn' } }) }),
    col('serviceCode', { width: '190px', sortable: false, cell: cellText() }),
    col('serviceName', { width: '240px', sortable: false, cell: cellText(undefined, { suffixText: { field: 'unassignedLabel', color: 'muted' } }) }),
    col('price', { width: '130px', sortable: false, cell: { type: 'price' } }),
    col('taxRateText', { width: '100px', sortable: false, cell: cellText() }),
    col('serviceChargeText', { width: '120px', sortable: false, cell: cellText() }),
    col('consequence', { width: '380px', sortable: false, cell: cellText('muted', { wrap: true }) }),
    colAction(),
  ];

  /** Khách sạn đang chọn ở ô lọc (Id) — null ⇒ khách sạn của vai trò (máy chủ tự suy). Hộp Gán / Đổi nhận giá trị này. */
  hotelId: number | null = null;

  /** Khách sạn ĐƯỢC PHÉP đã nạp (SearchHotels) — nuôi ô lọc và tên khách sạn ở hộp Gán / Đổi. */
  hotels: HotelOptionDTO[] = [];

  /** Danh sách khách sạn của ô lọc (chia sẻ; lỗi ⇒ rỗng — interceptor đã báo, màn vẫn tải được bảng của vai trò). NẠP LẠI mỗi lần đổi khách sạn (`onContextChanged`) — không giữ danh sách / Id của khách sạn cũ. */
  hotels$: Observable<HotelOptionDTO[]> = of([]);

  /** Đơn vị của vai trò ứng với dữ liệu đang hiện — máy chủ suy khách sạn từ đơn vị (A-83), nên đơn vị đổi = khách sạn đổi. */
  private loadedDepartment = this.roleContext.currentDepartment;

  /** Lượt khách sạn: tăng mỗi lần đổi khách sạn; việc bắt đầu ở lượt cũ (danh sách khách sạn về muộn, hộp xác nhận Bỏ gán đang mở) KHÔNG được áp / gửi (A-140 C7, lessons #25 — khuôn Floor). */
  private hotelTurn = 0;

  /** Địa chỉ gốc để ô lọc Khách sạn tự gọi tìm. */
  readonly hotelApiUrl: string;

  /**
   * FAIL-CLOSED quyền (RD-75): `hasRole(undefined)` của lõi trả TRUE, nên quyền spec khai mà DB chưa có RoleAction phải nhận khoá giả — nếu không nút hiện cho MỌI người rồi bấm ra 403.
   * Quyền của màn (api.yaml permission:): Index (GetBindings · SearchHotels · SearchEligibleServices) · Edit (SaveBinding) · Delete (DeleteBinding).
   */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Edit', 'Delete']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /**
   * Dựng màn: gắn service vào lớp nền rồi nạp danh sách khách sạn ĐƯỢC PHÉP (`loadHotels`, chia sẻ; nạp lại khi đổi khách sạn); khi về, chọn sẵn khách sạn của vai trò (`acceptHotels` → `initialHotelId`) nếu người dùng chưa chọn gì — việc chọn sẵn KHÔNG tải lại bảng
   * (lần tải đầu đã dùng khách sạn của vai trò). Không có quyền Index ⇒ không gọi.
   */
  constructor(injector: Injector) {
    super(injector, HotelServiceBindingService);
    this.hotelApiUrl = this.service.hotelSearchUrl;
    this.loadHotels();
  }

  /**
   * Nạp danh sách khách sạn ĐƯỢC PHÉP (SearchHotels, chia sẻ cho ô lọc) của lượt hiện tại; về muộn sau khi đã đổi khách sạn ⇒ BỎ (`acceptHotels`). Lỗi ⇒ rỗng, `hotelId` giữ nguyên (null = khách sạn của vai trò).
   * Tác dụng phụ: GET SearchHotels; đặt `hotels` / `hotelId`.
   */
  private loadHotels(): void {
    const turn = this.hotelTurn;
    this.hotels$ = this.service.searchHotels().pipe(
      map((res) => (this.responseAdapter.mutation(res).ok ? hotelOptionsOf(this.responseAdapter.payload<unknown>(res)) : [])),
      catchError(() => of([] as HotelOptionDTO[])),
      shareReplay({ bufferSize: 1, refCount: false }),
    );
    this.hotels$.subscribe((list) => {
      const next = acceptHotels(turn, this.hotelTurn, this.hotelId, list);
      if (!next) return;
      this.hotels = next.hotels;
      this.hotelId = next.hotelId;
      this.cdr.markForCheck();
    });
  }

  /**
   * Ngữ cảnh đổi tại chỗ (A-83, A-97; khuôn Floor — A-140 C7, lessons #25), quyết bằng `contextChangeAction`: cùng đơn vị ⇒ tải lại bảng, GIỮ khách sạn đang chọn. Đơn vị khác ⇒ khách sạn khác: tăng lượt, BỎ `hotelId` cũ
   * (Id cũ ngoài tập được phép ⇒ 403 ⇒ errorInterceptor đá /error) + danh sách khách sạn + dòng cũ, nạp LẠI danh sách khách sạn rồi tải bảng của khách sạn mới. Tham số: `change` sự kiện ngữ cảnh. Tác dụng phụ: SearchHotels + GetBindings.
   */
  protected override onContextChanged(change: ContextChange): void {
    const action = contextChangeAction(change.kind, this.loadedDepartment, this.roleContext.currentDepartment);
    if (action === 'ignore') return;
    if (action === 'reset') {
      this.loadedDepartment = this.roleContext.currentDepartment;
      this.hotelTurn++;
      this.hotelId = null;
      this.hotels = [];
      this.listData = [];
      this.loadHotels();
    }
    this.search();
  }

  /** Khách sạn đang chọn dạng mục đầy đủ (tên cho hộp Gán / Đổi); null khi chưa nạp / chưa chọn. */
  get selectedHotel(): HotelOptionDTO | null {
    return this.hotels.find((h) => h.id === this.hotelId) ?? null;
  }

  /**
   * Tải bảng sáu dòng (ghi đè `searchPageApi` của lớp nền — màn KHÔNG có `SearchPaged`): GetBindings theo khách sạn đang chọn ở ô lọc (null ⇒ khách sạn của vai trò). Chỉ gọi khi màn mở / đổi khách sạn / ghi xong / «Thử lại».
   * Trả về: Observable phong bì có `data` là mảng sáu dòng.
   */
  override searchPageApi(): Observable<any> {
    return this.service.getBindings(this.hotelId);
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

  /**
   * Người dùng chọn / xoá khách sạn ở ô lọc: ghi Id (xoá ⇒ null = khách sạn của vai trò) rồi tải lại bảng. Tham số: `value` giá trị ô chọn phát ra (Id số, '' khi xoá).
   * Tác dụng phụ: đổi `hotelId`, gọi GetBindings (qua `search()`).
   */
  onHotelPicked(value: unknown): void {
    this.hotelId = hotelIdOrNull(value);
    this.search();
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
   * Mở hộp Gán / Đổi dịch vụ (G2, `dialog-md`, dùng chung): truyền dòng + khách sạn đang chọn (Id + tên) để ô Khách sạn CHỌN SẴN và KHOÁ. Đóng xong lớp nền tải lại bảng. Tham số: `data` dòng cần Gán / Đổi.
   */
  openEditDialogLocal(data: HotelServiceBindingDTO) {
    const hotel = this.selectedHotel;
    super.openEditDialog(HotelServiceBindingEditComponent, data, 'dialog-md', undefined, { hotelId: this.hotelId, hotelName: hotel?.displayName ?? '' });
  }

  /**
   * Bỏ gán (G3, ServiceBindingDeleteConfirm): LUÔN hỏi xác nhận nêu HẬU QUẢ của mã (R-02-12-12/16) — đối tượng (mã cấu hình · dịch vụ đang gán) + «Giao dịch đã ghi giữ nguyên dịch vụ cũ»; Huỷ / đóng ⇒ không ghi.
   * Xác nhận ⇒ DELETE /DeleteBinding/{bindingCode}: thành công ⇒ toast + tải lại bảng; máy chủ báo lỗi (phong bì `status` false) ⇒ toast cảnh báo, giữ nguyên. Tham số: `el` dòng đang bỏ gán.
   * Tác dụng phụ: mở hộp xác nhận; gọi DeleteBinding (quyền Delete).
   */
  async unbind(el: HotelServiceBindingDTO) {
    if (!el?.isAssigned) return;
    const code = el.bindingCode;
    const turn = this.hotelTurn;                                         // CHỤP lúc bấm: dòng này thuộc khách sạn của lượt này
    const params = deleteParamsOf(this.hotelId, expectedServiceIdOf(el)); // khách sạn + dịch vụ ĐANG THẤY (A-142) — không đọc lại this.hotelId sau hộp xác nhận
    const ok = await firstValueFrom(this.dialog.open(ConfirmationDialogComponent, {
      ...countConfirmDialogConfig(),
      data: {
        title: this.translate.instant('hotel-service-binding.confirm.unassign.title'),
        message: [
          this.translate.instant(`hotel-service-binding.code.${code}.consequence`),
          this.translate.instant('hotel-service-binding.confirm.unassign.target', { code, service: `${el.serviceCode} – ${el.serviceName}` }),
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
