// tax-and-service-charge.component.ts — T1 «Danh sách mức thuế phí» (screens.yaml TaxAndServiceChargeList, type: list) — gen bởi fe-developer từ biến thể list-chips (cột trạng thái BOOL ⇒ hàng chip bản BOOL, OUTPUT RULE 18) + biến thể [B] có bulk.
// MÀN RIÊNG trong menu «Cấu hình khách sạn» (route FE `tax-and-service-charge` = RouterLink của adm.RoleController TaxAndServiceCharge, script sso-075; dev chốt 2026-11-23, A-92 — KHÔNG hộp mở từ khung dịch vụ, KHÔNG «Chọn nhanh»).
// Cùng khuôn Zone (#8): Xuất Excel + Nhập Excel + ô chọn dòng (colSelect, đầu tiên) + menu hàng loạt (listStandard KHÔNG exclude; bulkActions: [export, custom, delete]; R-02-13-15). KHÁC Zone: KHÔNG Mã / Tên (không ô tìm chữ — chỉ lọc Loại + Trạng thái ở
// TIÊU ĐỀ CỘT, luật L4), số tham chiếu LUÔN 0 (R-02-13-8) ⇒ KHÔNG hộp đếm B24 / M6: «Đặt Ngừng sử dụng» và «Xoá hàng loạt» gọi thẳng, dòng là MỨC MẶC ĐỊNH của khách sạn được máy chủ báo DEFAULT_LEVEL_LOCKED ở bảng kết quả từng dòng (R-02-13-10).
// Pill «Mặc định của khách sạn» sau số Mức = cell lõi `cellName(…, { suffixText })` đọc trường chuỗi `defaultLabel` mà `afterLoadData` gắn cho dòng `isHotelDefault` (prep-prompt mục 4; hàm thuần `withDefaultLabel`) — KHÔNG markup riêng, KHÔNG CSS riêng.
// Menu "Hành động (N)": Xuất đã chọn · Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt (đặt CUỐI). KHÔNG nút xoá ở dòng (batch_gate: bulkActions có delete ⇒ rowActions chỉ [edit]; xoá MỘT bản ghi = nút Xoá ở footer hộp Sửa T2, ẨN khi mức mặc định).
// LỖI MÃ KHÁCH SẠN (A-83, README H1 «Việc FE»): vai trò thuộc đơn vị CHƯA gắn khách sạn ⇒ SearchPaged 400 `HOTEL_NOT_ASSIGNED` (toast câu của máy chủ + lưới hiện lỗi «Thử lại»); màn bổ sung dòng mô tả cố định ở trạng thái lỗi (`tax-and-service-charge.loadError.*`).
// ĐỔI KHÁCH SẠN khi màn đang mở (A-140 C7 / A-145, khuôn Floor / BookingStatus): CHỈ khi khách sạn THẬT SỰ đổi (`!sameHotel`) — tăng lượt `hotelTurn`, bỏ NGAY dòng + lựa chọn + tổng số + chip của khách sạn cũ, xoá bộ lọc rồi tải lại;
//   lệnh ghi hàng loạt còn treo của lượt cũ (đồng ý hộp xác nhận Xoá, «Thử lại» của bảng kết quả) KHÔNG gửi, báo `tax-and-service-charge.hotelChanged`. Làm mới tài khoản cùng khách sạn ⇒ không làm gì.

import { Component, Injector, ChangeDetectionStrategy } from '@angular/core';
import { EMPTY, Observable } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state — import riêng (thiếu ⇒ ngc NG8001, tsc KHÔNG bắt)
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colSelect, colStt, colAction,
  addBtn, exportBtn, importBtn, editRow, bulkBtn, deleteBulk, exportSelectedBulk,
  cellBoolPillPreset, cellName, cellCategory, cellCreatedDate, cellUpdatedDate, findSelect, findBool,
} from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import type { BatchConfirmData } from '@ui/dialogs/batch-confirm/batch-confirm.component';
import { StatusOption } from '@ui/status-chips';
import { TAX_AND_SERVICE_CHARGE_PAGE_SIZE, TAX_AND_SERVICE_CHARGE_TYPE_ICONS, TaxAndServiceChargeDTO } from './tax-and-service-charge.model';
import { TaxAndServiceChargeService } from './tax-and-service-charge.service';
import { levelName, withDefaultLabel } from './tax-and-service-charge.util';
import { TaxAndServiceChargeEditComponent } from './edit/tax-and-service-charge-edit.component';
import { sameHotel } from '../../shared/catalog-edit-stamp.util';

@Component({
  selector: 'app-tax-and-service-charge',
  templateUrl: './tax-and-service-charge.component.html',
  imports: [SharedModule, GEmptyStateComponent],   // `g-status-chips` ĐÃ nằm trong SharedModule
  providers: [TaxAndServiceChargeService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class TaxAndServiceChargeComponent extends BaseMainModuleComponent<TaxAndServiceChargeDTO, TaxAndServiceChargeService> {
  override moduleName = 'TaxAndServiceCharge';           // = id adm.RoleController đăng ký ở SSO (script sso-075) — quyền + «Lịch sử»
  override tableColumnSettingKey = this.moduleName;  // khoá lưu cấu hình cột
  override modulePrefix = 'tax-and-service-charge';  // kebab = khoá i18n gốc = tên thư mục

  // Cột theo screens.yaml TaxAndServiceChargeList.columns (thứ tự + độ rộng): ô chọn dòng (đầu tiên, do bulkActions không rỗng) · STT · Loại (pill nhãn từ categoryData `taxServiceChargeTypes` + ô lọc chọn nhiều CÙNG key) ·
  // Mức (%) (chữ đậm + pill «Mặc định của khách sạn»; KHÔNG ô lọc) · Trạng thái (cờ bật/tắt + ô lọc Có/Không) · Ngày tạo · Ngày sửa.
  override columnConfigs: TableColumnConfig[] = [
    colSelect(),
    colStt(),
    // Loại = enum object-backed (C15 / C16): cellCategory + findSelect CÙNG key `taxServiceChargeTypes`; pill KHÔNG màu (trung tính) + icon theo giá trị.
    col('type', { cell: cellCategory('taxServiceChargeTypes', { pill: true, icons: TAX_AND_SERVICE_CHARGE_TYPE_ICONS }), find: findSelect('taxServiceChargeTypes', { multi: true }) }),
    // Mức (%): số phần trăm; pill «Mặc định của khách sạn» đọc `defaultLabel` (afterLoadData). Không ô lọc (prep-prompt mục 4: lọc Loại + Trạng thái).
    col('percentage', { field: 'percentageText', width: '260px', cell: cellName(undefined, { suffixText: { field: 'defaultLabel', color: 'info' } }) }),
    col('status', { cell: cellBoolPillPreset('inUse', 'success', 'muted'), find: findBool() }),   // pill «Sử dụng / Ngừng sử dụng» của lõi (dev 2026-12-24 chốt review UX D13 — thay cột icon ✓ / ✗ của DEVIATION cũ); độ rộng do lõi tính (UL27)
    col('createdDate', { width: '150px', hidden: true, cell: cellCreatedDate() }),
    col('updatedDate', { width: '150px', hidden: true, cell: cellUpdatedDate() }),
    colAction(),
  ];

  /**
   * FAIL-CLOSED quyền (RD-75): `hasRole(undefined)` của lõi trả TRUE, nên quyền spec khai mà DB chưa có RoleAction phải nhận khoá giả — nếu không nút hiện cho MỌI người rồi bấm ra 403.
   * Quyền của màn (api.yaml permission:): Index (SearchPaged · Count · GetById) · Edit (Create · Edit · ImportTemplate · Import · BatchActivate · BatchDeactivate) · Delete (Delete · BatchDelete) · Export.
   */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Edit', 'Delete', 'Export']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /**
   * Dựng màn danh sách: gắn service vào lớp nền rồi bật hàng chip trạng thái bằng MỘT dòng `initStatusChips` (SAU `super(...)`). Cột `status` là bool (`find: findBool()`) ⇒ bản BOOL:
   * `boolParam: true` (tham số lọc «true» / «false», danh mục chip tĩnh id 1 / 0), chọn đơn. Cột Loại là phân loại (không phải trạng thái) nên KHÔNG phải cột chip (PRD §12).
   */
  constructor(injector: Injector) {
    super(injector, TaxAndServiceChargeService);
    this.startStatusChips();
  }

  /** Bật (hoặc dựng lại từ đầu) hàng chip trạng thái: bộ nối mới của lớp nền ⇒ mọi số đếm về dấu chờ, lượt `Count` cũ bị huỷ; số mới được đếm sau lượt tải lưới thành công kế tiếp. */
  private startStatusChips(): void {
    this.initStatusChips({ param: 'status', boolParam: true, multi: false }, () => this.flagOptions(), (p) => this.service.count(p));
  }

  // ── ĐỔI KHÁCH SẠN KHI MÀN ĐANG MỞ (A-140 C7 / A-145, lessons #25 — khuôn Floor / BookingStatus) ──────────────────────────────

  /** Đơn vị của vai trò đang dùng ứng với dữ liệu đang hiện — máy chủ suy khách sạn từ đơn vị này (A-83), nên đơn vị đổi = khách sạn đổi. */
  private loadedDepartment = this.roleContext.currentDepartment;

  /** Số thứ tự lượt khách sạn: tăng mỗi lần đổi khách sạn; việc bắt đầu ở lượt cũ (hộp xác nhận Xoá hàng loạt, «thử lại» của lô) không được ghi tiếp. */
  private hotelTurn = 0;

  /**
   * Ngữ cảnh đổi tại chỗ (A-83, A-97). Chỉ xử lý `account` VÀ chỉ khi khách sạn THẬT SỰ đổi (`!sameHotel` — A-145: làm mới tài khoản / quyền cùng khách sạn ⇒ không làm gì).
   * Đổi khách sạn: tăng lượt, bỏ NGAY dòng + lựa chọn + tổng số + số đếm chip của khách sạn cũ (pill «Mặc định của khách sạn» thuộc khách sạn cũ), rồi xoá bộ lọc cũ và tải lại (`setDefaultFind` — lớp nền huỷ lượt tải đang bay).
   * Tham số: `change` sự kiện ngữ cảnh của lõi. Tác dụng phụ: đổi trạng thái lưới, gọi SearchPaged + Count.
   */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind !== 'account') return;
    const department = this.roleContext.currentDepartment;
    if (sameHotel(this.loadedDepartment, department)) return;
    this.loadedDepartment = department;
    this.hotelTurn++;
    this.listData = [];
    this.selection.clear();
    if (this.paginator) this.paginator.length = 0;
    this.startStatusChips();
    this.setDefaultFind();
  }

  /**
   * Lời gọi ghi của một thao tác hàng loạt bắt đầu ở lượt `turn`: còn đúng lượt ⇒ gọi như thường; đã đổi khách sạn ⇒ BÁO `tax-and-service-charge.hotelChanged` rồi không gọi gì (nguồn rỗng —
   * «Thử lại» / đồng ý hộp xác nhận lô gọi `runBulk` lõi ⇒ hộp đóng, không báo thì đóng IM LẶNG). Tham số: `turn` lượt lúc bắt đầu; `call` tạo lời gọi ghi.
   */
  private sameTurn<R>(turn: number, call: () => Observable<R>): Observable<R> {
    if (turn === this.hotelTurn) return call();
    this.gSnack.warn({ title: this.translate.instant('tax-and-service-charge.hotelChanged') });
    return EMPTY;
  }

  /** Mọi hộp xác nhận hàng loạt của lớp nền (ở màn này: Xoá hàng loạt): đồng ý hoặc «thử lại» sau khi đã đổi khách sạn thì KHÔNG gửi Id của khách sạn cũ. Tham số như lớp nền. */
  protected override confirmBulk(label: string, dialogData: BatchConfirmData, apiCall: (ids: any[], note?: string) => Observable<any>): void {
    const turn = this.hotelTurn;
    super.confirmBulk(label, dialogData, (ids, note) => this.sameTurn(turn, () => apiCall(ids, note)));
  }

  /** Dựng danh mục chip TĨNH của cột bool: id SỐ 1 = Sử dụng, 0 = Không sử dụng (khớp dây `Count`), nhãn từ khoá chung `statusChips.flagOn` / `flagOff` của platform. Trả về hai mục theo thứ tự «Sử dụng» rồi «Không sử dụng». */
  private flagOptions(): StatusOption[] {
    return [{ id: 1, name: this.translate.instant('base.pill.inUse') }, { id: 0, name: this.translate.instant('base.pill.notInUse') }];
  }

  /**
   * Cỡ trang MẶC ĐỊNH của màn = 50 (R-02-13-15; spec `model.yaml` root.listStandard.pageSize.default): ghi đè accessor của lớp nền (`BaseMainModuleComponent.defaultPageSize`) —
   * dùng cho `params` lúc dựng, «Xóa bộ lọc» và paginator. BE kẹp tối đa 100 (`ListStandard.ClampPageSize`).
   */
  protected override get defaultPageSize(): number { return TAX_AND_SERVICE_CHARGE_PAGE_SIZE; }

  /**
   * Sau mỗi lần tải lưới thành công: gắn chữ «Mặc định của khách sạn» (`tax-and-service-charge.defaultPill`) vào trường `defaultLabel` của dòng `isHotelDefault` (`withDefaultLabel` — dòng khác rỗng) để cột Mức vẽ pill sau chữ.
   * Sửa TẠI CHỖ các dòng vừa tải (cùng đối tượng với lưới, không tạo mảng mới ⇒ chọn dòng không lệch). Chữ dịch lúc tải: đổi ngôn ngữ giữa chừng thì nhãn đổi ở lần tải kế tiếp.
   */
  override afterLoadData(): void {
    withDefaultLabel(this.listData, this.translate.instant('tax-and-service-charge.defaultPill'));
  }

  /** Cột «Mức (%)» hiện chữ `percentageText` (dấu phẩy thập phân) nhưng máy chủ chỉ sắp theo `Percentage`: đổi tên cột trước khi lõi ghép `sortby`. */
  override handleSortData(e: any) {
    super.handleSortData(e.active === 'percentage' ? { ...e, active: 'Percentage' } : e);
  }

  // historyPageAction + historyRowAction BẮT BUỘC (gate check:history HIS-01/02); baseHelpAction tự ẩn khi i18n chưa có {prefix}.helpBody.
  // Nút trang theo screens.yaml: Thêm mới (form-dialog) · Xuất Excel (POST /Export, quyền Export, gửi bộ lọc đang áp — base R47) · Nhập Excel (hộp GImportDialog của lõi, quyền Edit) · Lịch sử (lõi).
  get pageActions() {
    return [
      addBtn(() => this.openEditDialogLocal(null), this.roleKey.Edit),
      exportBtn(() => this.exportExcel(), this.roleKey.Export),
      importBtn(() => this.openImportDialog(), this.roleKey.Edit),
      this.historyPageAction,
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  // Nút dòng: Sửa (bấm đúp dòng cũng mở) + Lịch sử. KHÔNG deleteRow (batch_gate: bulkActions có delete ⇒ bỏ rowActions.delete; xoá một bản ghi ở footer hộp Sửa).
  get rowActions() {
    return [
      editRow((el: TaxAndServiceChargeDTO) => this.openEditDialogLocal(el), this.roleKey.Edit),
      { ...this.historyRowAction, out: true },
    ];
  }

  // Menu "Hành động (N)" (screens.yaml bulkActions: [export, custom, delete]): quyền theo hành động đơn (Xuất = Export · Đặt Sử dụng / Ngừng sử dụng = Edit · Xoá = Delete); mục phá huỷ đặt CUỐI.
  // Nhãn đọc từ i18n của module (lõi chỉ gắn nhãn cố định «Xóa» / «Xuất đã chọn»).
  get bulkActions() {
    return [
      exportSelectedBulk(() => this.exportSelected(), this.roleKey.Export),
      bulkBtn('toggle_on', this.translate.instant('tax-and-service-charge.bulkActivate'), () => this.bulkActivate(), { role: this.roleKey.Edit }),
      bulkBtn('toggle_off', this.translate.instant('tax-and-service-charge.bulkDeactivate'), () => this.bulkDeactivate(), { role: this.roleKey.Edit }),
      { ...deleteBulk(() => this.bulkDelete(), this.roleKey.Delete), label: this.translate.instant('tax-and-service-charge.bulkDelete') },
    ];
  }

  /** Tên hiển thị của một dòng trong hộp xác nhận xoá hàng loạt và bảng kết quả từng dòng (BulkResultDialog): «Thuế 10%» / «Phí dịch vụ 7,5%» (hàm thuần `levelName`). Tham số: `item` dòng đã chọn. */
  protected override bulkItemName(item: any): string {
    return levelName(item, {
      tax: this.translate.instant('tax-and-service-charge.typeTax'),
      serviceCharge: this.translate.instant('tax-and-service-charge.typeServiceCharge'),
    }) || String(item?.id ?? '');
  }

  /** Mở hộp Thêm / Sửa mức (T2, `dialog-md`): `data` null ⇒ Thêm mới; có dòng ⇒ Sửa (hộp tự nạp lại bản ghi mới nhất bằng GetById). Đóng xong lớp nền tải lại lưới và đếm lại chip. */
  openEditDialogLocal(data: TaxAndServiceChargeDTO | null) {
    super.openEditDialog(TaxAndServiceChargeEditComponent, data, 'dialog-md');
  }

  // ── HÀNG LOẠT (R-02-13-8/9/10) ──────────────────────────────────────────────

  /**
   * Đặt Sử dụng hàng loạt (R-02-13-9): KHÔNG cần xác nhận ⇒ gọi thẳng BatchActivate cho các dòng đã chọn qua `runBulk` của lớp nền (toàn OK ⇒ toast; có lỗi từng dòng ⇒ BulkResultDialog + «thử lại»; xong bỏ chọn + tải lại lưới + đếm lại chip).
   * Tác dụng phụ: POST /BatchActivate (quyền Edit). Không có dòng chọn ⇒ không làm gì.
   */
  bulkActivate() {
    const ids = this.selectedIds();
    if (!ids.length) return;
    const turn = this.hotelTurn;
    this.runBulk(this.translate.instant('tax-and-service-charge.bulkActivate'), ids, (rows) => this.sameTurn(turn, () => this.service.batchActivate(rows)));
  }

  /**
   * Đặt Ngừng sử dụng hàng loạt (R-02-13-8/10): số tham chiếu LUÔN 0 ⇒ KHÔNG đếm trước, KHÔNG hộp xác nhận (prep-prompt mục 3) — gọi thẳng BatchDeactivate qua `runBulk`; dòng là MỨC MẶC ĐỊNH của khách sạn bị máy chủ chặn
   * DEFAULT_LEVEL_LOCKED (lý do từng dòng ở bảng kết quả), các dòng khác vẫn ngừng. Tác dụng phụ: POST /BatchDeactivate (quyền Edit).
   */
  bulkDeactivate() {
    const ids = this.selectedIds();
    if (!ids.length) return;
    const turn = this.hotelTurn;
    this.runBulk(this.translate.instant('tax-and-service-charge.bulkDeactivate'), ids, (rows) => this.sameTurn(turn, () => this.service.batchDeactivate(rows)));
  }

  /** Id các dòng đang được chọn trong trang hiện tại (chọn dòng chỉ trong trang; lớp nền tự bỏ chọn khi tải lại). Trả về: mảng Id (rỗng khi chưa chọn). */
  private selectedIds(): number[] {
    return this.selection.selected.map((x: TaxAndServiceChargeDTO) => x.id);
  }
}
