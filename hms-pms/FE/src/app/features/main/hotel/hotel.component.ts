// hotel.component.ts — M1 «Danh sách khách sạn» (screens.yaml HotelList, type: list) — gen bởi fe-developer từ biến thể list-chips (cột trạng thái BOOL ⇒ hàng chip bản BOOL, OUTPUT RULE 18) + biến thể [B] có bulk.
// Cùng khuôn PaymentMethod (#6): Xuất Excel + ô chọn dòng (colSelect, đầu tiên) + menu «Hành động (N)» CHỈ có «Xuất đã chọn» (screens.yaml bulkActions: [export]; prep-prompt).
// KHÔNG Nhập Excel (listStandard.exclude: [import] — tạo khách sạn là giao dịch K77), KHÔNG Xoá (R-02-01-36), KHÔNG «Đặt Sử dụng / Ngừng sử dụng» hàng loạt (Ngừng sử dụng cần xác nhận riêng cho TỪNG khách sạn, R-02-01-37, 38).
// Tìm ở TIÊU ĐỀ CỘT Mã / Tên / Mã số thuế / Điện thoại / Email / Trạng thái (Địa chỉ KHÔNG tìm), không ô tìm nhanh riêng (UI-02-01-2, luật L4). Sắp mặc định Code tăng dần do BE (R-02-01-51).
// Thêm mới ⇒ mở M2 (hộp thêm K77, dialog-xl) rồi mở NGAY M3 trên khách sạn vừa tạo (R-02-01-35, UI-02-01-1); bấm đúp / nút Sửa ⇒ mở M3 (hộp khách sạn, dialog-xl) — cả hai do MỘT component hộp `HotelEditComponent`
// (MỘT thân cho cả hai, không thanh tab — dev 2026-11-22; chế độ Thêm = không có dto).

import { Component, DestroyRef, Injector, ChangeDetectionStrategy } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state — import riêng (thiếu ⇒ ngc NG8001, tsc KHÔNG bắt)
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colSelect, colStt, colAction,
  addBtn, exportBtn, editRow, exportSelectedBulk,
  cellName, cellText, cellBoolPillPreset, cellCreatedDate, cellUpdatedDate, findText, findBool,
} from '@ui/base/base-main-module.component';
import { StatusOption } from '@ui/status-chips';
import { HOTEL_PAGE_SIZE, HotelDTO } from './hotel.model';
import { HotelService } from './hotel.service';
import { HotelEditComponent } from './edit/hotel-edit.component';

@Component({
  selector: 'app-hotel',
  templateUrl: './hotel.component.html',
  imports: [SharedModule, GEmptyStateComponent],   // `g-status-chips` ĐÃ nằm trong SharedModule
  providers: [HotelService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class HotelComponent extends BaseMainModuleComponent<HotelDTO, HotelService> {
  override moduleName = 'Hotel';                      // = id adm.RoleController đăng ký ở SSO (script sso-064) — quyền + «Lịch sử»
  override tableColumnSettingKey = this.moduleName;   // khoá lưu cấu hình cột
  override modulePrefix = 'hotel';                    // kebab = khoá i18n gốc = tên thư mục

  // Cột theo screens.yaml HotelList.columns (thứ tự + độ rộng): ô chọn dòng (đầu tiên, do bulkActions không rỗng) · STT · Mã (sticky, đậm) · Tên · Mã số thuế · Địa chỉ (không tìm) · Điện thoại · Email ·
  // Trạng thái (pill có viền «Sử dụng» / «Ngừng sử dụng» + ô lọc Có/Không) · Ngày tạo · Ngày sửa (ẨN mặc định, GAP G9: chọn hiện ở «Cấu hình cột»).
  override columnConfigs: TableColumnConfig[] = [
    colSelect(),
    colStt(),
    // Cột Mã (kinds/list.md L8 / UL19): Mã khách sạn = mã đơn vị ở SSO (nhập tay ở nơi khác), chỉ có giới hạn kỹ thuật ≤ 50, dev CHƯA chốt độ dài thực tế N ⇒ KHÔNG khai `codeLength` thấp để qua máy canh:
    // dùng mặc định «chưa biết độ dài» = 190px (cùng GuestClass / PaymentMethod); dev chốt N ⇒ khai `codeLength: N` và bỏ `width`.
    col('code', { width: '190px', sticky: true, cell: cellName(), find: findText() }),
    col('name', { cell: cellText('strong'), find: findText() }),   // emphasis [code, name] (ui.emphasis) ⇒ chữ nhấn ở cả Tên
    // Pill có viền — nhãn «Sử dụng / Ngừng sử dụng» qua i18n của lõi (`cellBoolPillPreset('inUse')`, `base.pill.*`; Platform 2.33.0 — khoá thiếu ⇒ chữ Việt); tắt = xám (không phải lỗi). KHÔNG khai `width` — lõi tự tính (UL27, kinds/list.md L10).
    col('status', { cell: cellBoolPillPreset('inUse', 'success', 'muted'), find: findBool() }),
    col('taxCode', { cell: cellText(), find: findText() }),
    col('address', { hidden: true, cell: cellText() }),                           // Địa chỉ KHÔNG tìm (UI-02-01-2)
    col('phone', { cell: cellText(), find: findText() }),
    col('email', { hidden: true, cell: cellText(), find: findText() }),
    col('createdDate', { width: '150px', hidden: true, cell: cellCreatedDate() }),
    col('updatedDate', { width: '150px', hidden: true, cell: cellUpdatedDate() }),
    colAction(),
  ];

  /**
   * FAIL-CLOSED quyền (RD-75): `hasRole(undefined)` của lõi trả TRUE, nên quyền spec khai mà DB chưa có RoleAction phải nhận khoá giả — nếu không nút hiện cho MỌI người rồi bấm ra 403.
   * Quyền của màn (api.yaml permission:): Index (SearchPaged · Count · CountReferences · SearchDepartments) · Detail (GetById · GetDefaultRateOptions) · Edit (Edit) · Export (Export) · Create (CreateHotel) · ChannelSync (ChannelSync).
   */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Detail', 'Edit', 'Export', 'Create', 'ChannelSync']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /** Cờ «màn đã huỷ» của riêng màn này: `afterClose` tự viết của hộp (khác mặc định của lớp nền) phải bỏ qua khi màn đã rời đi (đăng xuất / đổi màn đóng mọi hộp) để khỏi bắn request mồ côi. */
  private destroyed = false;

  /**
   * Dựng màn danh sách: gắn service vào lớp nền, ghi nhớ lúc màn bị huỷ rồi bật hàng chip trạng thái bằng MỘT dòng `initStatusChips` (SAU `super(...)`). Cột `status` là bool (`find: findBool()`) ⇒ bản BOOL:
   * `boolParam: true` (tham số lọc «true» / «false», danh mục chip tĩnh id 1 / 0), chọn đơn. Lớp nền tự nối cả vòng đời chip (đếm lại sau mỗi lần tải lưới trừ đổi trang / sắp xếp; dấu chờ khi đổi lọc).
   */
  constructor(injector: Injector) {
    super(injector, HotelService);
    this.injector.get(DestroyRef).onDestroy(() => { this.destroyed = true; });
    this.initStatusChips({ param: 'status', boolParam: true, multi: false }, () => this.flagOptions(), (p) => this.service.count(p));
  }

  /**
   * Dựng danh mục chip TĨNH của cột bool: id SỐ 1 = Sử dụng, 0 = Ngừng sử dụng (khớp dây `Count`). Nhãn lấy từ khoá RIÊNG của module (`hotel.chipOn` / `hotel.chipOff`) chứ không phải `statusChips.flagOff` của platform («Không sử dụng»)
   * vì pill, ghi chú và hộp M5 của màn đều gọi trạng thái này là «Ngừng sử dụng» (F-02-01 M1). Trả về hai mục theo thứ tự «Sử dụng» rồi «Ngừng sử dụng».
   */
  private flagOptions(): StatusOption[] {
    return [{ id: 1, name: this.translate.instant('hotel.chipOn') }, { id: 0, name: this.translate.instant('hotel.chipOff') }];
  }

  /**
   * Cỡ trang MẶC ĐỊNH của màn = 50 (R-02-01-51; spec `model.yaml` root.listStandard.pageSize.default): ghi đè accessor của lớp nền (`BaseMainModuleComponent.defaultPageSize`, platform ui/base 1.12.0) —
   * dùng cho `params` lúc dựng, «Xóa bộ lọc» và paginator. BE kẹp tối đa 100 (`NormalizePageSize`).
   */
  protected override get defaultPageSize(): number { return HOTEL_PAGE_SIZE; }

  // historyPageAction + historyRowAction BẮT BUỘC (gate check:history HIS-01/02); baseHelpAction tự ẩn khi i18n chưa có {prefix}.helpBody.
  // Nút trang theo screens.yaml: Thêm mới (quyền Create RIÊNG — mở M2) · Xuất Excel (POST /Export, quyền Export, gửi bộ lọc đang áp — base R47) · Lịch sử (lõi). KHÔNG Nhập Excel.
  get pageActions() {
    return [
      addBtn(() => this.openEditDialogLocal(null), this.roleKey.Create),
      exportBtn(() => this.exportExcel(), this.roleKey.Export),
      this.historyPageAction,
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  // Nút dòng: Sửa (bấm đúp dòng cũng mở M3) + Lịch sử. KHÔNG deleteRow (R-02-01-36: không có endpoint xoá).
  get rowActions() {
    return [
      editRow((el: HotelDTO) => this.openEditDialogLocal(el), this.roleKey.Edit),
      { ...this.historyRowAction, out: true },
    ];
  }

  // Menu «Hành động (N)» (screens.yaml bulkActions: [export]): CHỈ «Xuất đã chọn» (quyền Export RIÊNG, R-02-01-51) — không bật/tắt hàng loạt, không xoá.
  get bulkActions() {
    return [
      exportSelectedBulk(() => this.exportSelected(), this.roleKey.Export),
    ];
  }

  /** Tên hiển thị của một dòng trong bảng kết quả từng dòng của thao tác lô (BulkResultDialog): «Mã – Tên». Tham số: `item` dòng đã chọn. */
  protected override bulkItemName(item: { id?: number; code?: string; name?: string } | null | undefined): string {
    return item?.code && item?.name ? `${item.code} – ${item.name}` : String(item?.name ?? item?.code ?? item?.id ?? '');
  }

  /**
   * Mở hộp khách sạn (`dialog-xl` — dev 2026-11-22: không còn toàn màn hình; nút ở đầu hộp, không footer; `closeOnNavigation: false` — nút Back của trình duyệt không đóng ngầm hộp, bỏ qua câu hỏi «Bỏ thay đổi chưa lưu?»): `data` null ⇒ M2 Thêm khách sạn (K77);
   * có dòng ⇒ M3 hộp khách sạn (hộp tự nạp lại bản ghi mới nhất bằng GetById). Sau khi đóng: tải lại lưới + đếm lại chip; nếu vừa THÊM thành công thì mở NGAY M3 trên khách sạn vừa tạo.
   * Tham số: `data` dòng khách sạn (null = Thêm); `justCreated` true khi M3 này mở NGAY SAU lúc Thêm — hộp nhận cờ qua `data.justCreated` để mở sẵn thẻ «Thiết lập tiếp theo» (UI-02-01-18).
   */
  openEditDialogLocal(data: HotelDTO | null, justCreated = false) {
    const creating = !data;
    super.openEditDialog(HotelEditComponent, data, 'dialog-xl', (closeData) => this.afterHotelDialog(closeData, creating), justCreated ? { justCreated: true } : undefined, { closeOnNavigation: false });
  }

  /**
   * Việc sau khi hộp khách sạn đóng: màn đã huỷ ⇒ bỏ qua; ngược lại tải lại lưới (lớp nền tự đếm lại chip). Đóng sau khi THÊM thành công (kết quả đóng là phong bì CreateHotel có `data` là HotelDTO vừa tạo)
   * ⇒ mở NGAY M3 trên khách sạn đó (R-02-01-35; UI-02-01-1). Tham số: `closeData` kết quả đóng hộp (phong bì / undefined khi đóng bằng ×); `creating` hộp vừa đóng là hộp Thêm.
   */
  private afterHotelDialog(closeData: unknown, creating: boolean): void {
    if (this.destroyed) return;
    this.searchPage();
    if (!creating || !closeData) return;
    if (!this.responseAdapter.mutation(closeData).ok) return;
    const created = this.responseAdapter.payload<HotelDTO | null>(closeData);
    if (created?.id) this.openEditDialogLocal(created, true);
  }
}
