// warehouse.component.ts — M1 «Danh mục kho» (screens.yaml WarehouseList, type: list) — gen bởi fe-developer từ biến thể list-chips (cột trạng thái BOOL ⇒ hàng chip bản BOOL, OUTPUT RULE 18) + biến thể [B] có bulk.
// MÀN RIÊNG trong menu «Cấu hình khách sạn» (route FE `warehouse` = RouterLink của adm.RoleController Warehouse, script sso-071; dev chốt 2026-11-22 — KHÔNG phải hộp `dialog-lg` ở tab 7 của hộp khách sạn, decisions.md #1).
// KHÔNG Xuất / Nhập Excel (dev chốt 2026-11-22, model.yaml listStandard.exclude: [export, import], decisions.md #2) ⇒ KHÔNG nút Xuất / Nhập, KHÔNG «Xuất đã chọn», KHÔNG hộp M5. GIỮ ô chọn dòng (colSelect, ĐẦU TIÊN) + menu hàng loạt (bulkActions: [custom, delete]).
// Menu "Hành động (N)": Đặt Sử dụng · Đặt Ngừng sử dụng (M6 khi tổng số bản ghi tham chiếu > 0 — helper lõi bỏ dòng `count = 0`, decisions #27) · Xoá hàng loạt (đặt CUỐI). KHÔNG nút xoá ở dòng (batch_gate: bulkActions có delete ⇒ rowActions chỉ [edit]; xoá MỘT bản ghi = nút Xoá ở footer hộp Sửa M2, ẩn ở Kho chính).
// Tìm ở TIÊU ĐỀ CỘT Mã / Tên / Trạng thái, không ô tìm nhanh riêng (UI-02-16-5, luật L4). Cột Trạng thái là cột icon (decisions.md #20); sắp mặc định Mã tăng dần do máy chủ (R-02-16-19); cỡ trang mặc định 50 (R-02-16-19).
// KHO CHÍNH (decisions.md #5 / #18, GAP G3 — SLS chưa có khoá «nhãn / khoá theo dữ liệu dòng»): DTO KHÔNG có cờ riêng ⇒ nhận biết bằng Mã `KHO_CHINH` (hàm thuần `isMainRow`); pill «Kho mặc định» cạnh Mã = cell lõi `cellName(…, { suffixText })` đọc trường chuỗi
// `mainLabel` mà `afterLoadData` gắn cho dòng Kho chính (KHÔNG tự viết ô, KHÔNG CSS riêng).
// PHẠM VI KHÁCH SẠN (A-83, fe-patterns §B26): khách sạn do máy chủ suy từ VAI TRÒ, màn không gửi. Vai trò thuộc đơn vị CHƯA gắn khách sạn ⇒ SearchPaged 400 `HOTEL_NOT_ASSIGNED` (interceptor chung toast câu của máy chủ + lưới hiện lỗi «Thử lại» kèm dòng mô tả
// `warehouse.loadError.*`). 403 `HOTEL_ACCESS_DENIED` (dòng cũ sau khi đổi vai trò) do `errorInterceptor` xử lý — toast, KHÔNG sang /error — nên màn KHÔNG nhánh 403 riêng và KHÔNG `RAW_ERROR` cho request lưới.
// ĐỔI KHÁCH SẠN khi màn đang mở (A-140 C7 / A-145, khuôn Floor / BookingStatus): `onContextChanged` CHỈ khi đơn vị THẬT SỰ đổi — xoá lưới + bỏ chọn + tăng lượt `hotelTurn` + dựng lại chip + xoá bộ lọc rồi tải lại;
// lệnh ghi hàng loạt còn treo của lượt cũ (đếm M6 về muộn, M6 đang mở, «thử lại» / đồng ý xoá hàng loạt) KHÔNG gửi và BÁO `warehouse.hotelChanged`. Làm mới tài khoản cùng đơn vị ⇒ chỉ tải lại, giữ bộ lọc.

import { Component, Injector, ChangeDetectionStrategy } from '@angular/core';
import { EMPTY, Observable, takeWhile } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state — import riêng (thiếu ⇒ ngc NG8001, tsc KHÔNG bắt)
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colSelect, colStt, colAction,
  addBtn, editRow, bulkBtn, deleteBulk,
  cellName, cellText, cellBoolPillPreset, cellCreatedDate, cellUpdatedDate, findText, findBool,
} from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import type { BatchConfirmData } from '@ui/dialogs/batch-confirm/batch-confirm.component';
import { createGuardedBulkConfirm, trackBusy } from '@ui/dialogs/count-confirm/count-confirm.factory';
import { createBusyGuard } from '@ui/dialogs/count-confirm/count-confirm';
import { StatusOption } from '@ui/status-chips';
import { WAREHOUSE_PAGE_SIZE, WarehouseRow } from './warehouse.model';
import { WarehouseService } from './warehouse.service';
import { bulkBlockedActive, bulkLineParams, withMainLabel } from './warehouse-references.util';
import { WarehouseEditComponent } from './edit/warehouse-edit.component';

@Component({
  selector: 'app-warehouse',
  templateUrl: './warehouse.component.html',
  imports: [SharedModule, GEmptyStateComponent],   // `g-status-chips` ĐÃ nằm trong SharedModule
  providers: [WarehouseService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class WarehouseComponent extends BaseMainModuleComponent<WarehouseRow, WarehouseService> {
  override moduleName = 'Warehouse';                   // = id adm.RoleController đăng ký ở SSO (script sso-071) — quyền + «Lịch sử»
  override tableColumnSettingKey = this.moduleName;    // khoá lưu cấu hình cột
  override modulePrefix = 'warehouse';                 // kebab = khoá i18n gốc = tên thư mục

  // Cột theo screens.yaml WarehouseList.columns (thứ tự + độ rộng): ô chọn dòng (đầu tiên, do bulkActions không rỗng) · STT · Mã (sticky, đậm, tìm; Kho chính kèm pill «Kho mặc định») · Tên (nhấn, tìm) · Trạng thái (icon ✓ / ✗ + ô lọc Có/Không) · Ngày tạo · Ngày sửa.
  override columnConfigs: TableColumnConfig[] = [
    colSelect(),
    colStt(),
    // Cột Mã (kinds/list.md L8 / UL19): Mã NHẬP TAY chỉ có giới hạn kỹ thuật ≤ 50, dev CHƯA chốt độ dài thực tế N ⇒ KHÔNG khai `codeLength` thấp để qua máy canh: `width` tay ≥ 190px (mức «chưa biết độ dài»), nới thêm chỗ cho pill «Kho mặc định» sau Mã
    // (pill tự cắt «…» khi hẹp — không cắt chính Mã); dev chốt N ⇒ khai `codeLength: N` và bỏ `width`. Pill = `suffixText` đọc trường `mainLabel` trên dòng (do `afterLoadData` gắn cho Kho chính).
    col('code', { width: '260px', sticky: true, cell: cellName(undefined, { suffixText: { field: 'mainLabel', color: 'info' } }), find: findText() }),
    col('name', { cell: cellText('strong'), find: findText() }),   // emphasis [code, name] (ui.emphasis) ⇒ chữ nhấn ở cả Tên
    // Pill «Sử dụng / Ngừng sử dụng» (dev 2026-12-24 chốt review UX — chữ chung, mẫu hotel.component); tắt = xám. Dữ liệu cột = `isActive` (KHÔNG `status`)
    col('isActive', { cell: cellBoolPillPreset('inUse', 'success', 'muted'), find: findBool() }),
    col('createdDate', { width: '150px', hidden: true, cell: cellCreatedDate() }),   // ẨN mặc định (dev 2026-12-24); bật ở «cấu hình cột»
    col('updatedDate', { width: '150px', hidden: true, cell: cellUpdatedDate() }),
    colAction(),
  ];

  /**
   * FAIL-CLOSED quyền (RD-75): `hasRole(undefined)` của lõi trả TRUE, nên quyền spec khai mà DB chưa có RoleAction phải nhận khoá giả — nếu không nút hiện cho MỌI người rồi bấm ra 403.
   * Quyền của màn (api.yaml permission:): Index (SearchPaged · Count · GetById · CountReferences · CountReferencesBatch) · Edit (Create · Edit · BatchActivate · BatchDeactivate) · Delete (Delete · BatchDelete). KHÔNG `Export` (module không Xuất Excel).
   */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Edit', 'Delete']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /**
   * Dựng màn danh sách: gắn service vào lớp nền rồi bật hàng chip trạng thái bằng MỘT dòng `initStatusChips` (SAU `super(...)`). Cột `isActive` là bool (`find: findBool()`) ⇒ bản BOOL:
   * `boolParam: true` (tham số lọc «true» / «false», danh mục chip tĩnh id 1 / 0), chọn đơn. Lớp nền tự nối cả vòng đời chip (đếm lại sau mỗi lần tải lưới trừ đổi trang / sắp xếp; dấu chờ khi đổi lọc).
   */
  constructor(injector: Injector) {
    super(injector, WarehouseService);
    this.startStatusChips();
  }

  /** Bật (hoặc dựng lại từ đầu khi đổi khách sạn) hàng chip trạng thái: bộ nối mới của lớp nền ⇒ mọi số đếm về dấu chờ, lượt `Count` cũ bị huỷ; số mới được đếm sau lượt tải lưới thành công kế tiếp. */
  private startStatusChips(): void {
    this.initStatusChips({ param: 'isActive', boolParam: true, multi: false }, () => this.flagOptions(), (p) => this.service.count(p));
  }

  // ── ĐỔI KHÁCH SẠN KHI MÀN ĐANG MỞ (A-140 C7 / A-145, lessons #25 — khuôn floor.component) ─────────────

  /** Đơn vị của vai trò đang dùng ứng với dữ liệu đang hiện — máy chủ suy khách sạn từ đơn vị này (A-83), nên đơn vị đổi = khách sạn đổi. */
  private loadedDepartment = this.roleContext.currentDepartment;

  /** Số thứ tự lượt khách sạn: tăng mỗi lần đổi khách sạn; việc bắt đầu ở lượt cũ (đếm M6, hộp xác nhận, «thử lại» của lô) không được ghi / mở tiếp. */
  private hotelTurn = 0;

  /**
   * Ngữ cảnh đổi tại chỗ (A-83, A-97). Chỉ xử lý `account`. Cùng đơn vị (làm mới tài khoản / quyền) ⇒ tải lại lưới, GIỮ bộ lọc. Đơn vị KHÁC ⇒ khách sạn khác: tăng lượt, bỏ NGAY dòng + lựa chọn + tổng số + số đếm chip
   * của khách sạn cũ, rồi xoá bộ lọc cũ và tải lại (`setDefaultFind` — lớp nền huỷ lượt tải đang bay). Tham số: `change` sự kiện ngữ cảnh của lõi. Tác dụng phụ: đổi trạng thái lưới, gọi SearchPaged + Count.
   */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind !== 'account') return;
    const department = this.roleContext.currentDepartment;
    if (department === this.loadedDepartment) {
      this.search();
      return;
    }
    this.loadedDepartment = department;
    this.hotelTurn++;
    this.listData = [];
    this.selection.clear();
    if (this.paginator) this.paginator.length = 0;
    this.startStatusChips();
    this.setDefaultFind();
  }

  /**
   * Lời gọi ghi của một thao tác hàng loạt bắt đầu ở lượt `turn`: còn đúng lượt ⇒ gọi như thường; đã đổi khách sạn ⇒ BÁO `warehouse.hotelChanged` rồi không gọi gì (nguồn rỗng) — «thử lại» / đồng ý lô không đóng hộp im lặng.
   * Tham số: `turn` lượt lúc bắt đầu; `call` tạo lời gọi ghi. Trả về: lời gọi ghi hoặc nguồn rỗng.
   */
  private sameTurn<R>(turn: number, call: () => Observable<R>): Observable<R> {
    if (turn === this.hotelTurn) return call();
    this.gSnack.warn({ title: this.translate.instant('warehouse.hotelChanged') });
    return EMPTY;
  }

  /** Mọi hộp xác nhận hàng loạt của lớp nền (ở màn này: Xoá hàng loạt): đồng ý hoặc «thử lại» sau khi đã đổi khách sạn thì KHÔNG gửi Id của khách sạn cũ. Tham số như lớp nền. */
  protected override confirmBulk(label: string, dialogData: BatchConfirmData, apiCall: (ids: any[], note?: string) => Observable<any>): void {
    const turn = this.hotelTurn;
    super.confirmBulk(label, dialogData, (ids, note) => this.sameTurn(turn, () => apiCall(ids, note)));
  }

  /** Dựng danh mục chip TĨNH của cột bool: id SỐ 1 = Sử dụng, 0 = Không sử dụng (khớp dây `Count`), nhãn từ khoá RIÊNG của module `warehouse.chipOn` / `chipOff` («Sử dụng» / «Ngừng sử dụng» — dev 2026-12-24). Trả về hai mục theo thứ tự «Sử dụng» rồi «Ngừng sử dụng». */
  private flagOptions(): StatusOption[] {
    return [{ id: 1, name: this.translate.instant('warehouse.chipOn') }, { id: 0, name: this.translate.instant('warehouse.chipOff') }];
  }

  /**
   * Cỡ trang MẶC ĐỊNH của màn = 50 (R-02-16-19; spec `model.yaml` root.listStandard.pageSize.default): ghi đè accessor của lớp nền (`BaseMainModuleComponent.defaultPageSize`, platform ui/base 1.12.0) —
   * dùng cho `params` lúc dựng, «Xóa bộ lọc» và paginator. BE kẹp tối đa 100 (`NormalizePageSize`).
   */
  protected override get defaultPageSize(): number { return WAREHOUSE_PAGE_SIZE; }

  /**
   * Sau mỗi lần tải lưới thành công: gắn chữ «Kho mặc định» (`warehouse.mainPill`) vào trường `mainLabel` của dòng Kho chính (`withMainLabel` — dòng khác rỗng) để cột Mã vẽ pill sau chữ. Sửa TẠI CHỖ các dòng vừa tải
   * (cùng đối tượng với lưới, không tạo mảng mới ⇒ chọn dòng / dòng đang chọn không lệch). Chữ dịch lúc tải: đổi ngôn ngữ giữa chừng thì nhãn đổi ở lần tải kế tiếp.
   */
  override afterLoadData(): void {
    withMainLabel(this.listData, this.translate.instant('warehouse.mainPill'));
  }

  // historyPageAction + historyRowAction BẮT BUỘC (gate check:history HIS-01/02); baseHelpAction tự ẩn khi i18n chưa có {prefix}.helpBody.
  // Nút trang theo screens.yaml: Thêm mới (form-dialog) · Lịch sử (lõi). KHÔNG Xuất / Nhập Excel.
  get pageActions() {
    return [
      addBtn(() => this.openEditDialogLocal(null), this.roleKey.Edit),
      this.historyPageAction,
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  // Nút dòng, hiện thẳng (dev 2026-12-24: menu «⋮» chỉ còn «Lịch sử» ⇒ nút thẳng, mẫu einvoice-provider): Sửa (bấm đúp dòng cũng mở) + Lịch sử. KHÔNG deleteRow (batch_gate: bulkActions có delete ⇒ bỏ rowActions.delete; xoá một bản ghi ở footer hộp Sửa sau bước đếm tham chiếu M3).
  get rowActions() {
    return [
      editRow((el: WarehouseRow) => this.openEditDialogLocal(el), this.roleKey.Edit),
      { ...this.historyRowAction, out: true },
    ];
  }

  // Menu "Hành động (N)" (screens.yaml bulkActions: [custom, delete]): quyền theo hành động đơn (Đặt Sử dụng / Ngừng sử dụng = Edit · Xoá = Delete); mục phá huỷ đặt CUỐI. KHÔNG «Xuất đã chọn».
  // Nhãn đọc từ i18n của module (lõi chỉ gắn nhãn cố định «Xóa»).
  get bulkActions() {
    return [
      bulkBtn('toggle_on', this.translate.instant('warehouse.bulkActivate'), () => this.bulkActivate(), { role: this.roleKey.Edit }),
      bulkBtn('toggle_off', this.translate.instant('warehouse.bulkDeactivate'), () => this.bulkDeactivate(), { role: this.roleKey.Edit }),
      { ...deleteBulk(() => this.bulkDelete(), this.roleKey.Delete), label: this.translate.instant('warehouse.bulkDelete') },
    ];
  }

  /** Tên hiển thị của một dòng trong hộp xác nhận xoá hàng loạt và bảng kết quả từng dòng (BulkResultDialog): «Mã – Tên». Tham số: `item` dòng đã chọn. */
  protected override bulkItemName(item: any): string {
    return item?.code && item?.name ? `${item.code} – ${item.name}` : (item?.name ?? item?.code ?? item?.id);
  }

  /** Mở hộp Thêm / Sửa kho (M2, `dialog-md`): `data` null ⇒ Thêm mới; có dòng ⇒ Sửa (hộp tự nạp lại bản ghi mới nhất bằng GetById). Đóng xong lớp nền tải lại lưới và đếm lại chip. */
  openEditDialogLocal(data: WarehouseRow | null) {
    super.openEditDialog(WarehouseEditComponent, data, 'dialog-md');
  }

  // ── HÀNG LOẠT (R-02-16-8, 11, 12, 13, 14) ───────────────────────────────────

  /** Cờ bận của nút Đặt Sử dụng (không cần đếm / xác nhận nên chỉ cần cờ + `trackBusy`, không cần `createGuardedBulkConfirm`). */
  private readonly activateBusy = createBusyGuard();

  /**
   * Đặt Sử dụng hàng loạt (R-02-16-13, PRD 9.17): KHÔNG cần xác nhận ⇒ gọi thẳng BatchActivate cho các dòng đã chọn qua `runBulk` của lớp nền (toàn OK ⇒ toast; có lỗi từng dòng ⇒ BulkResultDialog + «thử lại»;
   * xong bỏ chọn + tải lại lưới + đếm lại chip). Cờ bận `activateBusy` (helper lõi B24) chặn bấm đôi: giữ suốt lúc lệnh ghi đang bay (`trackBusy`) nên không gửi hai lô.
   * Tác dụng phụ: POST /BatchActivate (quyền Edit). Không có dòng chọn ⇒ không làm gì.
   */
  async bulkActivate() {
    const ids = this.selectedIds();
    if (!ids.length) return;
    const label = this.translate.instant('warehouse.bulkActivate');
    const turn = this.hotelTurn;
    await this.activateBusy.run(() => this.runBulk(label, ids, (rows) => this.sameTurn(turn, () => trackBusy(this.activateBusy, this.service.batchActivate(rows)))));
  }

  /**
   * «Đếm trước rồi xác nhận» hàng loạt ĐÃ GÓI SẴN cờ bận (lõi `createGuardedBulkConfirm`, recipe fe-patterns §B24): chặn bấm lần hai khi CountReferencesBatch / hộp M6 / BatchDeactivate chưa xong.
   * Dựng ở khởi tạo trường (trong ngữ cảnh inject) để lấy MatDialog · RESPONSE_ADAPTER · GSnackbarService · TranslateService.
   */
  private readonly deactivateGate = createGuardedBulkConfirm();

  /**
   * Đặt Ngừng sử dụng hàng loạt (R-02-16-12, M6; thống nhất với Zone / RoomType / ServiceType — decisions.md #10): `deactivateGate.run` gọi CountReferencesBatch cho các dòng đã chọn; tổng > 0 ⇒ MỘT hộp xác nhận chung nêu TỔNG số bản ghi
   * + số của TỪNG dòng (khoá i18n `warehouse.confirm.deactivateBulk.*`, tiêu đề nêu số kho đã chọn qua `titleParams`). Dòng BỊ CHẶN vẫn tính vào tổng và được ghi «sẽ bị chặn (…)» ở chính dòng: kho xuất của dịch vụ đang Sử dụng nhờ `blockedBy`
   * (helper nối `blockedNote`), Kho chính nhờ `lineParams.mainNote`. Xác nhận ⇒ BatchDeactivate cho MỌI dòng đã chọn (máy chủ chặn riêng dòng bị chặn, hiện ở bảng kết quả), Từ chối ⇒ không ghi gì; tổng = 0 ⇒ KHÔNG hộp, gọi thẳng.
   * Không đếm được (lỗi mạng / BE báo lỗi / phản hồi lạ) ⇒ không ghi (fail-closed; phong bì lỗi được toast). Tác dụng phụ: POST /CountReferencesBatch (Index) rồi POST /BatchDeactivate (Edit); có thể mở hộp M6.
   */
  async bulkDeactivate() {
    const ids = this.selectedIds();
    if (!ids.length) return;
    const label = this.translate.instant('warehouse.bulkDeactivate');
    const turn = this.hotelTurn;
    await this.deactivateGate.run({
      ids,
      countApi: (rows) => this.service.countReferencesBatch(rows).pipe(takeWhile(() => turn === this.hotelTurn)),   // số đếm về MUỘN sau khi đổi khách sạn ⇒ bỏ (không mở M6, không ghi)
      i18nPrefix: 'warehouse.confirm.deactivateBulk',
      titleParams: { n: ids.length },
      blockedBy: bulkBlockedActive,
      lineParams: (row) => bulkLineParams(row, this.translate.instant('warehouse.confirm.deactivateBulk.mainNote')),
      proceed: (track) => {
        if (turn !== this.hotelTurn) return;   // đã đổi khách sạn trong lúc hộp M6 mở ⇒ không ghi, không đụng lưới mới
        this.runBulk(label, ids, (rows) => this.sameTurn(turn, () => track(this.service.batchDeactivate(rows))));   // Từ chối M6 / không đếm được ⇒ không ghi gì
      },
    });
  }

  /** Id các dòng đang được chọn trong trang hiện tại (chọn dòng chỉ trong trang; lớp nền tự bỏ chọn khi tải lại). Trả về: mảng Id (rỗng khi chưa chọn). */
  private selectedIds(): number[] {
    return this.selection.selected.map((x: WarehouseRow) => x.id);
  }
}
