// service-type.component.ts — M1 «Danh sách loại dịch vụ» (screens.yaml ServiceTypeList, type: list) — gen bởi fe-developer từ biến thể list-chips (cột trạng thái BOOL ⇒ hàng chip bản BOOL, OUTPUT RULE 18) + biến thể [B] có bulk.
// MÀN RIÊNG trong menu (dev chốt 2026-11-22; route `service-type`), KHÔNG chia đôi `.g-split`, KHÔNG SPLIT-OK: khung phải «Dịch vụ của loại» thuộc module #15 CHƯA có ⇒ màn chỉ có lưới loại dịch vụ, chọn dòng chưa nạp gì.
// Cùng khuôn BookingStatus (#3): Xuất Excel + Nhập Excel + ô chọn dòng (colSelect, đầu tiên) + menu hàng loạt (bulkActions: [export, custom, delete]; listStandard KHÔNG exclude).
// Menu "Hành động (N)": Xuất đã chọn · Đặt Sử dụng · Đặt Ngừng sử dụng (M6 khi còn tham chiếu) · Xoá hàng loạt (đặt CUỐI). KHÔNG nút xoá ở dòng (batch_gate: bulkActions có delete ⇒ rowActions chỉ [edit]; xoá MỘT bản ghi = nút Xóa ở footer hộp Sửa).
// Tìm ở TIÊU ĐỀ CỘT Mã / Tên / Bản chất (chọn nhiều) / Trạng thái, không ô tìm nhanh riêng (UI-02-09-5, luật L4). Gắn phòng · Loại thanh toán CHỈ hiển thị, không ô lọc.
// LỖI MÃ KHÁCH SẠN (A-83, README H1 «Việc FE», PRD §9.19; cùng cách Zone / RoomType): bảng THEO KHÁCH SẠN (HotelId suy từ vai trò) ⇒ vai trò thuộc đơn vị CHƯA gắn khách sạn bị SearchPaged 400 `HOTEL_NOT_ASSIGNED` / `HOTEL_RESOLVE_FAILED`
// (400 KHÔNG bị đá sang trang lỗi: interceptor chung toast câu của máy chủ + lưới hiện trạng thái lỗi «Thử lại»); màn bổ sung dòng mô tả cố định ở trạng thái lỗi (`service-type.loadError.*`) để người dùng biết phải chọn vai trò thuộc khách sạn.
// KHÔNG RAW_ERROR / không đổi đường tải của lớp nền (giữ toast chung của 400 khác · 404 · 0 · 413 · 429 · 503 và retry). 403 `HOTEL_ACCESS_DENIED` HIẾM GẶP: chỉ khi đổi vai trò sang khách sạn khác mà lưới chưa tải lại rồi thao tác trên dòng cũ;
// khi đó lõi đá sang /error — nợ `_pending` interceptor (error-interceptor-thieu-nhanh-ma-hotel), module không chặn được trong khung.

import { Component, Injector, ChangeDetectionStrategy } from '@angular/core';
import { EMPTY, Observable, takeWhile } from 'rxjs';
import type { ContextChange } from '@core/services/role-context.service';
import type { BatchConfirmData } from '@ui/dialogs/batch-confirm/batch-confirm.component';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state — import riêng (thiếu ⇒ ngc NG8001, tsc KHÔNG bắt)
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colSelect, colStt, colAction,
  addBtn, exportBtn, importBtn, editRow, bulkBtn, deleteBulk, exportSelectedBulk,
  cellBoolPillPreset, cellName, cellText, cellCategory, cellBoolText, findText, findSelect, findBool,
} from '@ui/base/base-main-module.component';
import { createGuardedBulkConfirm, trackBusy } from '@ui/dialogs/count-confirm/count-confirm.factory';
import { createBusyGuard, type CountedRow } from '@ui/dialogs/count-confirm/count-confirm';
import { StatusOption } from '@ui/status-chips';
import { SERVICE_TYPE_NATURE_ICONS, SERVICE_TYPE_PAGE_SIZE, SERVICE_TYPE_PAYMENT_KIND_ICONS, ServiceTypeBatchReferenceCountDTO, ServiceTypeDTO } from './service-type.model';
import { ServiceTypeService } from './service-type.service';
import { ServiceTypeEditComponent } from './edit/service-type-edit.component';

@Component({
  selector: 'app-service-type',
  templateUrl: './service-type.component.html',
  imports: [SharedModule, GEmptyStateComponent],   // `g-status-chips` ĐÃ nằm trong SharedModule
  providers: [ServiceTypeService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ServiceTypeComponent extends BaseMainModuleComponent<ServiceTypeDTO, ServiceTypeService> {
  override moduleName = 'ServiceType';                 // = id adm.RoleController đăng ký ở SSO (script sso-068) — quyền + «Lịch sử»
  override tableColumnSettingKey = this.moduleName;    // khoá lưu cấu hình cột
  override modulePrefix = 'service-type';              // kebab = khoá i18n gốc = tên thư mục

  // Cột theo screens.yaml ServiceTypeList.columns (thứ tự + độ rộng): ô chọn dòng (đầu tiên, do bulkActions không rỗng) · STT · Mã (sticky, đậm, tìm) · Tên (tìm) · Bản chất (pill xám, ô lọc chọn nhiều) ·
  // Gắn phòng (Có / Không) · Loại thanh toán (pill; rỗng ở loại Doanh thu) · Trạng thái (pill «Sử dụng / Ngừng sử dụng» + ô lọc). Không cột Ngày tạo / Ngày sửa ở lưới (chỉ ở xuất Excel — PRD §12).
  override columnConfigs: TableColumnConfig[] = [
    colSelect(),
    colStt(),
    // Cột Mã (kinds/list.md L8 / UL19): Mã NHẬP TAY chỉ có giới hạn kỹ thuật ≤ 50, dev CHƯA chốt độ dài thực tế N ⇒ KHÔNG khai CODE-LEN thấp để qua máy canh: dùng mặc định «chưa biết độ dài» = 190px (cùng BookingStatus);
    // dev chốt N ⇒ khai `codeLength: N` và bỏ `width`.
    col('code', { width: '190px', sticky: true, cell: cellName(), find: findText() }),
    col('name', { cell: cellText('strong'), find: findText() }),   // emphasis [code, name] (ui.emphasis) ⇒ chữ nhấn ở cả Tên
    col('status', { cell: cellBoolPillPreset('inUse', 'success', 'muted'), find: findBool() }),   // pill «Sử dụng / Ngừng sử dụng» của lõi (dev 2026-12-24 chốt review UX D13 — thay cột icon ✓ / ✗ của DEVIATION cũ); độ rộng do lõi tính (UL27)
    // Enum ⇒ cell category CÙNG khoá với ô lọc (RD-01 / C16); pill xám trung tính (SLS không có khoá màu cho cột category — màu do khung quyết, nợ UI hoãn).
    col('nature', { cell: cellCategory('serviceTypeNatures', { pill: true, icons: SERVICE_TYPE_NATURE_ICONS }), find: findSelect('serviceTypeNatures', { multi: true }) }),
    col('requireRoom', { hidden: true, label: 'service-type.requireRoomShort', cell: cellBoolText() }),   // tiêu đề «Gắn phòng» (nhãn ô trong hộp là «Yêu cầu gắn phòng»)
    col('paymentKind', { cell: cellCategory('serviceTypePaymentKinds', { pill: true, icons: SERVICE_TYPE_PAYMENT_KIND_ICONS }) }),
    colAction(),
  ];

  /**
   * FAIL-CLOSED quyền (RD-75): `hasRole(undefined)` của lõi trả TRUE, nên quyền spec khai mà DB chưa có RoleAction phải nhận khoá giả — nếu không nút hiện cho MỌI người rồi bấm ra 403.
   * Quyền của màn (api.yaml permission:): Index (SearchPaged · Count · GetById · CountReferences · CountReferencesBatch) · Edit (Create · Edit · ImportTemplate · Import · BatchActivate · BatchDeactivate) · Delete (Delete · BatchDelete) · Export.
   */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Edit', 'Delete', 'Export']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /**
   * Dựng màn danh sách: gắn service vào lớp nền rồi bật hàng chip trạng thái bằng MỘT dòng `initStatusChips` (SAU `super(...)`). Cột `status` là bool (`find: findBool()`) ⇒ bản BOOL:
   * `boolParam: true` (tham số lọc «true» / «false», danh mục chip tĩnh id 1 / 0), chọn đơn. Lớp nền tự nối cả vòng đời chip (đếm lại sau mỗi lần tải lưới trừ đổi trang / sắp xếp; dấu chờ khi đổi lọc).
   */
  constructor(injector: Injector) {
    super(injector, ServiceTypeService);
    this.startStatusChips();
  }

  /** Bật (hoặc dựng lại từ đầu) hàng chip trạng thái: bộ nối mới của lớp nền ⇒ mọi số đếm về dấu chờ, lượt `Count` cũ bị huỷ; số mới được đếm sau lượt tải lưới thành công kế tiếp. */
  private startStatusChips(): void {
    this.initStatusChips({ param: 'status', boolParam: true, multi: false }, () => this.flagOptions(), (p) => this.service.count(p));
  }

  /** Đơn vị của vai trò đang dùng ứng với dữ liệu đang hiện — máy chủ suy khách sạn từ đơn vị này (A-83), nên đơn vị đổi = khách sạn đổi. */
  private loadedDepartment = this.roleContext.currentDepartment;

  /** Số thứ tự lượt khách sạn: tăng mỗi lần đổi khách sạn; việc bắt đầu ở lượt cũ (đếm tham chiếu, hộp xác nhận, «thử lại» của lô) không được ghi / mở tiếp (review N3, lessons #25). */
  private hotelTurn = 0;

  /**
   * Ngữ cảnh đổi tại chỗ (A-83, A-97; khuôn zone.component — review N3). Chỉ xử lý `account`. Cùng đơn vị (làm mới tài khoản / quyền) ⇒ tải lại lưới, GIỮ bộ lọc.
   * Đổi đơn vị ⇒ khách sạn khác: tăng lượt, bỏ NGAY dòng + lựa chọn + tổng số + số đếm chip của khách sạn cũ, rồi xoá bộ lọc cũ và tải lại (`setDefaultFind` — lớp nền huỷ lượt tải đang bay).
   * Không làm vậy thì lưới giữ Id của khách sạn cũ và CountReferencesBatch / lệnh ghi theo Id bị 403 ⇒ lõi đá sang /error. Tham số: `change` sự kiện ngữ cảnh của lõi. Tác dụng phụ: đổi trạng thái lưới, gọi SearchPaged + Count.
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
   * Lời gọi ghi của một thao tác hàng loạt bắt đầu ở lượt `turn`: còn đúng lượt ⇒ gọi như thường; đã đổi khách sạn ⇒ BÁO `service-type.hotelChanged` rồi không gọi gì (nguồn rỗng).
   * Vì sao báo ở đây (review Room 2026-12-02 mục 3, áp cùng cách Tầng / Phòng): «Thử lại» của bảng kết quả lô / đồng ý hộp xác nhận lô gọi `runBulk` lõi ⇒ hộp đóng; nguồn rỗng không phát gì nên trước đây đóng IM LẶNG.
   * Tham số: `turn` lượt lúc bắt đầu; `call` tạo lời gọi ghi.
   */
  private sameTurn<R>(turn: number, call: () => Observable<R>): Observable<R> {
    if (turn === this.hotelTurn) return call();
    this.gSnack.warn({ title: this.translate.instant('service-type.hotelChanged') });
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
   * Cỡ trang MẶC ĐỊNH của màn = 50 (R-02-09-22; spec `model.yaml` root.listStandard.pageSize.default): ghi đè accessor của lớp nền (`BaseMainModuleComponent.defaultPageSize`, platform ui/base 1.12.0) —
   * dùng cho `params` lúc dựng, «Xóa bộ lọc» và paginator. BE kẹp tối đa 100 (`NormalizePageSize`).
   */
  protected override get defaultPageSize(): number { return SERVICE_TYPE_PAGE_SIZE; }

  // historyPageAction + historyRowAction BẮT BUỘC (gate check:history HIS-01/02); baseHelpAction tự ẩn khi i18n chưa có {prefix}.helpBody.
  // Nút trang theo screens.yaml: Thêm loại (form-dialog; nhãn riêng) · Xuất Excel (POST /Export, quyền Export, gửi bộ lọc đang áp — base R47) · Nhập Excel (hộp GImportDialog của lõi, quyền Edit) · Lịch sử (lõi).
  get pageActions() {
    return [
      { ...addBtn(() => this.openEditDialogLocal(null), this.roleKey.Edit), label: this.translate.instant('service-type.addButton') },
      exportBtn(() => this.exportExcel(), this.roleKey.Export),
      importBtn(() => this.openImportDialog(), this.roleKey.Edit),
      this.historyPageAction,
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  // Nút dòng: Sửa (bấm đúp dòng cũng mở) + Lịch sử. KHÔNG deleteRow (batch_gate: bulkActions có delete ⇒ bỏ rowActions.delete; xoá một bản ghi ở footer hộp Sửa sau bước đếm tham chiếu M3).
  get rowActions() {
    return [
      editRow((el: ServiceTypeDTO) => this.openEditDialogLocal(el), this.roleKey.Edit),
      { ...this.historyRowAction, out: true },
    ];
  }

  // Menu "Hành động (N)" (screens.yaml bulkActions: [export, custom, delete]): quyền theo hành động đơn (Xuất = Export · Đặt Sử dụng / Ngừng sử dụng = Edit · Xoá = Delete); mục phá huỷ đặt CUỐI.
  // Nhãn đọc từ i18n của module (lõi chỉ gắn nhãn cố định «Xóa» / «Xuất đã chọn»).
  get bulkActions() {
    return [
      exportSelectedBulk(() => this.exportSelected(), this.roleKey.Export),
      bulkBtn('toggle_on', this.translate.instant('service-type.bulkActivate'), () => this.bulkActivate(), { role: this.roleKey.Edit }),
      bulkBtn('toggle_off', this.translate.instant('service-type.bulkDeactivate'), () => this.bulkDeactivate(), { role: this.roleKey.Edit }),
      { ...deleteBulk(() => this.bulkDelete(), this.roleKey.Delete), label: this.translate.instant('service-type.bulkDelete') },
    ];
  }

  /** Tên hiển thị của một dòng trong hộp xác nhận xoá hàng loạt và bảng kết quả từng dòng (BulkResultDialog): «Mã – Tên». Tham số: `item` dòng đã chọn. */
  protected override bulkItemName(item: any): string {
    return item?.code && item?.name ? `${item.code} – ${item.name}` : (item?.name ?? item?.code ?? item?.id);
  }

  /** Mở hộp Thêm / Sửa loại dịch vụ (M2, `dialog-lg`): `data` null ⇒ Thêm mới; có dòng ⇒ Sửa (hộp tự nạp lại bản ghi mới nhất bằng GetById và đếm tham chiếu bằng CountReferences). Đóng xong lớp nền tải lại lưới và đếm lại chip. */
  openEditDialogLocal(data: ServiceTypeDTO | null) {
    super.openEditDialog(ServiceTypeEditComponent, data, 'dialog-lg');
  }

  // ── HÀNG LOẠT (R-02-09-16…19) ───────────────────────────────────────────────

  /**
   * Đặt Sử dụng hàng loạt (R-02-09-18): KHÔNG cần xác nhận, không điều kiện cha ⇒ gọi thẳng BatchActivate cho các dòng đã chọn qua `runBulk` của lớp nền (toàn OK ⇒ toast; có lỗi từng dòng ⇒ BulkResultDialog + «thử lại»;
   * xong bỏ chọn + tải lại lưới + đếm lại chip). Cờ bận `activateBusy` (helper lõi B24) chặn bấm đôi: giữ suốt lúc lệnh ghi đang bay (`trackBusy`) nên không gửi hai lô.
   * Tác dụng phụ: POST /BatchActivate (quyền Edit). Không có dòng chọn ⇒ không làm gì.
   */
  async bulkActivate() {
    const ids = this.selectedIds();
    if (!ids.length) return;
    const label = this.translate.instant('service-type.bulkActivate');
    const turn = this.hotelTurn;
    await this.activateBusy.run(() => this.runBulk(label, ids, (rows) => this.sameTurn(turn, () => trackBusy(this.activateBusy, this.service.batchActivate(rows)))));
  }

  /** Cờ bận của nút Đặt Sử dụng (không cần đếm / xác nhận nên chỉ cần cờ + `trackBusy`, không cần `createGuardedBulkConfirm`). */
  private readonly activateBusy = createBusyGuard();

  /** Cờ bận + luồng «đếm trước rồi xác nhận» của nút Đặt Ngừng sử dụng (helper lõi B24: chặn bấm đôi, đếm, hộp xác nhận, bọc lệnh ghi) — dựng ở khởi tạo trường (ngữ cảnh inject). */
  private readonly deactivateGate = createGuardedBulkConfirm();

  /**
   * Đặt Ngừng sử dụng hàng loạt (R-02-09-16/17, M6; helper lõi B24 `createGuardedBulkConfirm`): gọi CountReferencesBatch cho các dòng đã chọn; tổng > 0 ⇒ MỘT hộp xác nhận chung nêu TỔNG số dịch vụ đang tham chiếu + số của TỪNG loại
   * (loại còn dịch vụ ĐANG Sử dụng ghi «sẽ bị chặn»), Xác nhận ⇒ BatchDeactivate cho mọi dòng đã chọn (máy chủ chặn riêng dòng HAS_ACTIVE_CHILD), Từ chối ⇒ không ghi gì; tổng = 0 ⇒ KHÔNG hiện hộp, gọi thẳng BatchDeactivate.
   * Không đếm được (BE báo lỗi / phản hồi lạ) ⇒ toast, KHÔNG ghi (fail-closed). Tác dụng phụ: POST /CountReferencesBatch (Index) rồi POST /BatchDeactivate (Edit); có thể mở hộp M6.
   */
  async bulkDeactivate() {
    const ids = this.selectedIds();
    if (!ids.length) return;
    const label = this.translate.instant('service-type.bulkDeactivate');
    const turn = this.hotelTurn;
    await this.deactivateGate.run({
      ids,
      countApi: (rows) => this.service.countReferencesBatch(rows).pipe(takeWhile(() => turn === this.hotelTurn)),
      i18nPrefix: 'service-type.confirm.deactivateBulk',
      lineParams: (row) => this.deactivateLineParams(row),
      proceed: (track) => {
        if (turn !== this.hotelTurn) return;   // đã đổi khách sạn trong lúc hộp M6 mở ⇒ không ghi, không đụng lưới mới
        this.runBulk(label, ids, (rows) => this.sameTurn(turn, () => track(this.service.batchDeactivate(rows))));
      },
    });
  }

  /**
   * Tham số của MỘT dòng trong hộp M6: `code` · `name` · `n` (số dịch vụ tham chiếu) và `note` — câu «sẽ bị chặn (còn N dịch vụ đang Sử dụng)» khi loại còn dịch vụ ĐANG Sử dụng (R-02-09-16), rỗng khi chỉ còn dịch vụ đã ngừng.
   * Tham số: `row` dòng kết quả CountReferencesBatch. Trả về: tham số nội suy cho khoá `service-type.confirm.deactivateBulk.line`.
   */
  private deactivateLineParams(row: CountedRow): Record<string, unknown> {
    const r = row as Partial<ServiceTypeBatchReferenceCountDTO>;
    const active = typeof r.activeCount === 'number' && r.activeCount > 0 ? r.activeCount : 0;
    return {
      code: r.code,
      name: r.name,
      n: r.count,
      note: active > 0 ? this.translate.instant('service-type.confirm.deactivateBulk.blockedNote', { a: active }) : '',
    };
  }

  /** Id các dòng đang được chọn trong trang hiện tại (chọn dòng chỉ trong trang; lớp nền tự bỏ chọn khi tải lại). Trả về: mảng Id (rỗng khi chưa chọn). */
  private selectedIds(): number[] {
    return this.selection.selected.map((x: ServiceTypeDTO) => x.id);
  }
}
