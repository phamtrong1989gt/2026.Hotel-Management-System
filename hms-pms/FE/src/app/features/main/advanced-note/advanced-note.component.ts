// advanced-note.component.ts — M1 «Danh sách ghi chú nâng cao» (screens.yaml AdvancedNoteList, type: list) — gen bởi fe-developer từ biến thể list-chips (cột trạng thái BOOL ⇒ hàng chip bản BOOL, OUTPUT RULE 18) + biến thể [B] có bulk.
// Cùng khuôn BookingStatus (#3) / ComplaintCategory (#5): ô chọn dòng (colSelect, đầu tiên) + menu hàng loạt (bulkActions: [custom, delete]; R-01-05-21…23). KHÁC #3 / #5: KHÔNG Xuất / Nhập Excel, KHÔNG «Xuất đã chọn» (dev chốt 2026-11-22, model.yaml
// listStandard.exclude: [export, import]) ⇒ KHÔNG nút Xuất / Nhập, KHÔNG quyền Export; danh mục THEO KHÁCH SẠN (A-97, R-01-05-17: máy chủ lọc / gán khách sạn theo vai trò — màn KHÔNG gửi HotelId, không ô chọn khách sạn; làm mới tài khoản / quyền thì tải lại trang lưới đang xem); KHÔNG có dữ liệu khởi tạo (R-01-05-14).
// Menu "Hành động (N)": Đặt Sử dụng · Đặt Ngừng sử dụng (M6 khi còn tham chiếu — recipe fe-patterns §B24, `createGuardedBulkConfirm` của lõi) · Xoá hàng loạt (đặt CUỐI). KHÔNG nút xoá ở dòng (batch_gate: bulkActions có delete ⇒ rowActions chỉ [edit]; xoá MỘT bản ghi = nút Xóa ở footer hộp Sửa M2).
// Tìm ở TIÊU ĐỀ CỘT Mã / Tên / Loại / Trạng thái, không ô tìm nhanh riêng (UI-01-05-1, luật L4).
// Đổi khách sạn (đơn vị của vai trò — A-83) khi màn đang mở (A-140 C7, khuôn payment-method / complaint-category): bỏ dòng, lựa chọn, số đếm, bộ lọc cũ và chặn mọi lệnh ghi hàng loạt còn treo của khách sạn cũ (số thứ tự lượt `hotelTurn`).
// Cột Loại (decisions #7, GAP G6): ô lọc chọn nhiều có thêm lựa chọn «Chưa phân loại» + ô lưới trống hiện chữ «Chưa phân loại» — khung chưa có khoá khai ⇒ dựng bằng `[headerFind]` / `[content]` của g-table-template (HTML) và
// `applyTypeFilter` (advanced-note-filter.util.ts) đổi mục giả thành `typeUnclassified=true` cho cả SearchPaged lẫn Count.

import { Component, Injector, ChangeDetectionStrategy } from '@angular/core';
import { EMPTY, Observable, takeWhile } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state — import riêng (thiếu ⇒ ngc NG8001, tsc KHÔNG bắt)
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colSelect, colStt, colAction,
  addBtn, editRow, bulkBtn, deleteBulk,
  cellName, cellText, cellCategory, cellBoolPillPreset, cellCreatedDate, cellUpdatedDate, findText, findSelect, findBool,
} from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import type { BatchConfirmData } from '@ui/dialogs/batch-confirm/batch-confirm.component';
import { createGuardedBulkConfirm } from '@ui/dialogs/count-confirm/count-confirm.factory';
import { StatusOption } from '@ui/status-chips';
import { ADVANCED_NOTE_PAGE_SIZE, ADVANCED_NOTE_TYPE_ICONS, AdvancedNoteDTO } from './advanced-note.model';
import { AdvancedNoteService } from './advanced-note.service';
import { AdvancedNoteEditComponent } from './edit/advanced-note-edit.component';
import { TypeFilterOption, applyTypeFilter, buildTypeFilterOptions } from './advanced-note-filter.util';

@Component({
  selector: 'app-advanced-note',
  templateUrl: './advanced-note.component.html',
  imports: [SharedModule, GEmptyStateComponent],   // `g-status-chips` ĐÃ nằm trong SharedModule
  providers: [AdvancedNoteService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class AdvancedNoteComponent extends BaseMainModuleComponent<AdvancedNoteDTO, AdvancedNoteService> {
  override moduleName = 'AdvancedNote';              // = id adm.RoleController đăng ký ở SSO (script sso-069) — quyền + «Lịch sử»
  override tableColumnSettingKey = this.moduleName;  // khoá lưu cấu hình cột
  override modulePrefix = 'advanced-note';           // kebab = khoá i18n gốc = tên thư mục

  // Cột theo screens.yaml AdvancedNoteList.columns (thứ tự + độ rộng): ô chọn dòng (đầu tiên, do bulkActions không rỗng) · STT · Mã (sticky, đậm) · Tên (nhấn) · Loại (nhãn từ categoryData `advancedNoteTypes`; ô lọc chọn nhiều CÙNG key
  // + «Chưa phân loại») · Trạng thái (cờ bật/tắt + ô lọc Có/Không) · Ngày tạo · Ngày sửa.
  override columnConfigs: TableColumnConfig[] = [
    colSelect(),
    colStt(),
    // Cột Mã (kinds/list.md L8 / UL19): Mã NHẬP TAY chỉ có giới hạn kỹ thuật ≤ 50, dev CHƯA chốt độ dài thực tế N ⇒ KHÔNG khai CODE-LEN thấp để qua máy canh: dùng mặc định «chưa biết độ dài» = 190px (cùng các danh mục #1…#6);
    // dev chốt N ⇒ khai `codeLength: N` (bảng tự tính N × 9 + 20) và bỏ `width`.
    col('code', { width: '190px', sticky: true, cell: cellName(), find: findText() }),
    col('name', { cell: cellText('strong', { wrap: true }), find: findText() }),   // emphasis [code, name] (ui.emphasis) ⇒ chữ nhấn ở cả Tên. KHÔNG khai width: bảng list `table-layout: fixed`, phải có MỘT cột nhận phần dư — mọi cột cố định thì màn rộng giãn cả cột nút dòng
    // Loại = enum object-backed (C15 / C16): cellCategory + findSelect CÙNG key `advancedNoteTypes`, chọn nhiều; pill KHÔNG màu (xám trung tính, như Zone / ServiceType — ux/kinds/list.md L68). Ô lọc THỰC TẾ do `#findTpl` ở .html vẽ (thêm
    // «Chưa phân loại»; hàng lọc của lõi dùng khoá `type_find` — xem chú thích đầu .html); ô lưới Loại trống (NULL) do `#cellTpl` vẽ chữ mờ «Chưa phân loại» (cột dữ liệu giữ khoá `type`).
    col('type', { cell: cellCategory('advancedNoteTypes', { pill: true, icons: ADVANCED_NOTE_TYPE_ICONS }), find: findSelect('advancedNoteTypes', { multi: true }) }),
    // dev 2026-12-24 (D13): chữ «Sử dụng / Ngừng sử dụng» (pill của lõi `base.pill.*` — cùng mẫu Hotel), tắt = xám; «Ngày tạo / Ngày sửa» ẨN mặc định (hiện ở «Cấu hình cột»).
    col('status', { cell: cellBoolPillPreset('inUse', 'success', 'muted'), find: findBool() }),   // UL27: độ rộng do lõi tự tính (nhãn dài nhất + tiêu đề + ô lọc)
    col('createdDate', { width: '120px', hidden: true, cell: cellCreatedDate() }),
    col('updatedDate', { width: '120px', hidden: true, cell: cellUpdatedDate() }),
    colAction(),
  ];

  /**
   * FAIL-CLOSED quyền (RD-75): `hasRole(undefined)` của lõi trả TRUE, nên quyền spec khai mà DB chưa có RoleAction phải nhận khoá giả — nếu không nút hiện cho MỌI người rồi bấm ra 403.
   * Quyền của màn (api.yaml permission:): Index (SearchPaged · Count · GetById · CountReferences · CountReferencesBatch) · Edit (Create · Edit · BatchActivate · BatchDeactivate) · Delete (Delete · BatchDelete). KHÔNG Export.
   */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Edit', 'Delete']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /**
   * Dựng màn danh sách: gắn service vào lớp nền rồi bật hàng chip trạng thái bằng MỘT dòng `initStatusChips` (SAU `super(...)`). Cột `status` là bool (`find: findBool()`) ⇒ bản BOOL:
   * `boolParam: true` (tham số lọc «true» / «false», danh mục chip tĩnh id 1 / 0), chọn đơn. Lớp nền tự nối cả vòng đời chip (đếm lại sau mỗi lần tải lưới trừ đổi trang / sắp xếp; dấu chờ khi đổi lọc).
   */
  constructor(injector: Injector) {
    super(injector, AdvancedNoteService);
    this.startStatusChips();
  }

  /** Bật (hoặc dựng lại từ đầu) hàng chip trạng thái: bộ nối mới của lớp nền ⇒ mọi số đếm về dấu chờ, lượt `Count` cũ bị huỷ; số mới được đếm sau lượt tải lưới thành công kế tiếp. */
  private startStatusChips(): void {
    this.initStatusChips({ param: 'status', boolParam: true, multi: false }, () => this.flagOptions(), (p) => this.service.count(p));
  }

  /** Đơn vị của vai trò đang dùng ứng với dữ liệu đang hiện — máy chủ suy khách sạn từ đơn vị này (A-83), nên đơn vị đổi = khách sạn đổi. */
  private loadedDepartment = this.roleContext.currentDepartment;

  /** Số thứ tự lượt khách sạn: tăng mỗi lần đổi khách sạn; việc bắt đầu ở lượt cũ (đếm tham chiếu, hộp xác nhận, «thử lại» của lô) không được ghi / mở tiếp. */
  private hotelTurn = 0;

  /** Dựng danh mục chip TĨNH của cột bool: id SỐ 1 = Sử dụng, 0 = Ngừng sử dụng (khớp dây `Count`), nhãn từ khoá RIÊNG của module `advanced-note.chipOn` / `chipOff` (dev 2026-12-24, D13 — mẫu Hotel; không dùng `statusChips.flagOff` «Không sử dụng»). Trả về hai mục theo thứ tự «Sử dụng» rồi «Ngừng sử dụng». */
  private flagOptions(): StatusOption[] {
    return [{ id: 1, name: this.translate.instant('advanced-note.chipOn') }, { id: 0, name: this.translate.instant('advanced-note.chipOff') }];
  }

  /**
   * Cỡ trang MẶC ĐỊNH của màn = 50 (R-01-05-18; spec `model.yaml` root.listStandard.pageSize.default): ghi đè accessor của lớp nền (`BaseMainModuleComponent.defaultPageSize`, platform ui/base 1.12.0) —
   * dùng cho `params` lúc dựng, «Xóa bộ lọc» và paginator. BE kẹp tối đa 100.
   */
  protected override get defaultPageSize(): number { return ADVANCED_NOTE_PAGE_SIZE; }

  /**
   * Ngữ cảnh đổi tại chỗ (A-83, A-97; A-140 C7). Chỉ xử lý `account` (danh mục đổi không liên quan). Cùng đơn vị (làm mới tài khoản / quyền) ⇒ tải lại TRANG ĐANG XEM, GIỮ bộ lọc.
   * Đổi đơn vị ⇒ khách sạn khác: tăng lượt, bỏ NGAY dòng + lựa chọn + tổng số + số đếm chip của khách sạn cũ (kể cả khi lượt tải mới lỗi), rồi xoá bộ lọc cũ (kể cả ô Loại / «Chưa phân loại») và tải lại
   * (`setDefaultFind` — lớp nền huỷ lượt tải đang bay nên phản hồi muộn không ghi đè). Tham số: `change` sự kiện ngữ cảnh của lõi. Tác dụng phụ: đổi trạng thái lưới, gọi SearchPaged + Count.
   */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind !== 'account') return;
    const department = this.roleContext.currentDepartment;
    if (department === this.loadedDepartment) {
      this.searchPage();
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
   * Lời gọi ghi của một thao tác hàng loạt bắt đầu ở lượt `turn`: còn đúng lượt ⇒ gọi như thường; đã đổi khách sạn ⇒ BÁO `advanced-note.hotelChanged` rồi không gọi gì (nguồn rỗng).
   * Vì sao báo (A-145, khuôn Khu vực / Tầng — review Room 2026-12-02 mục 3): «Thử lại» của bảng kết quả lô / đồng ý hộp xác nhận lô gọi `runBulk` lõi ⇒ hộp đóng; nguồn rỗng không phát gì nên trước đây đóng IM LẶNG.
   * Tham số: `turn` lượt lúc bắt đầu; `call` tạo lời gọi ghi.
   */
  private sameTurn<R>(turn: number, call: () => Observable<R>): Observable<R> {
    if (turn === this.hotelTurn) return call();
    this.gSnack.warn({ title: this.translate.instant('advanced-note.hotelChanged') });
    return EMPTY;
  }

  /** Mọi hộp xác nhận hàng loạt của lớp nền (ở màn này: Xoá hàng loạt): đồng ý hoặc «thử lại» sau khi đã đổi khách sạn thì KHÔNG gửi Id của khách sạn cũ. Tham số như lớp nền. */
  protected override confirmBulk(label: string, dialogData: BatchConfirmData, apiCall: (ids: any[], note?: string) => Observable<any>): void {
    const turn = this.hotelTurn;
    super.confirmBulk(label, dialogData, (ids, note) => this.sameTurn(turn, () => apiCall(ids, note)));
  }

  // ── Ô LỌC LOẠI CÓ «CHƯA PHÂN LOẠI» (decisions #7 (c), GAP G6) ───────────────────────────────────────────────

  /** Ô lọc chạy `search()` của màn (Enter / đóng danh sách chọn) — hàm mũi tên để truyền cho `<g-cell-find [search]>` của `#findTpl` mà không mất `this`. */
  readonly runSearch = (): void => this.search();

  /** Ghi giá trị ô lọc của một cột vào `params` (cùng việc `g-table-template.onFindChange` làm cho ô lọc mặc định): khoá tham số = `getParamKey(col)` (bỏ hậu tố `_find` của cột hàng lọc, vd `type_find` ⇒ `type`). Tham số: `col` cột hàng lọc; `value` giá trị ô lọc. Tác dụng phụ: sửa `params`. */
  setFindValue(col: any, value: unknown): void {
    (this.params as any)[this.getParamKey(col)] = value;
  }

  /** Danh mục ô lọc Loại đã dựng + nguồn / nhãn đã dùng để dựng — giữ THAM CHIẾU ỔN ĐỊNH giữa các lần kiểm tra thay đổi (mảng mới mỗi lần đọc ⇒ NG0100 ở chế độ dev, cùng lý do `GCellFindComponent.EMPTY`). */
  private typeOptionsMemo?: { src: unknown; label: string; value: TypeFilterOption[] };

  /**
   * Danh mục của ô lọc cột Loại: mục «Chưa phân loại» (id giả −1) đứng đầu + các giá trị enum thật của categoryData `advancedNoteTypes` (đọc LƯỜI mỗi lần vẽ — danh mục có thể về muộn hơn constructor).
   * Trả về: mảng mục `{ id, name }`; chỉ dựng lại khi danh mục nguồn hoặc nhãn đã dịch đổi (đổi ngôn ngữ).
   */
  get typeFindOptions(): TypeFilterOption[] {
    const src = this.categoryData?.['advancedNoteTypes'];
    const label: string = this.translate.instant('advanced-note.typeUnclassified');
    if (!this.typeOptionsMemo || this.typeOptionsMemo.src !== src || this.typeOptionsMemo.label !== label) {
      this.typeOptionsMemo = { src, label, value: buildTypeFilterOptions(src, label) };
    }
    return this.typeOptionsMemo.value;
  }

  /**
   * Biến tham số của màn thành tham số GỬI máy chủ — ghi đè điểm DUY NHẤT cấp tham số cho cả `SearchPaged` (`searchPageApi`) lẫn `Count` của hàng chip (`afterGridLoad` / `afterFilterChange`): sau khi lớp nền nối các mảng bằng dấu phẩy,
   * mục giả «Chưa phân loại» của cột Loại được đổi thành `typeUnclassified=true` và `type` chỉ còn giá trị enum thật (`applyTypeFilter`). KHÔNG sửa `params` gốc. Tham số: `params` tham số của màn. Trả về: bản sao để gửi.
   */
  protected override convertArrayParamsToString(params: any): any {
    return applyTypeFilter(super.convertArrayParamsToString(params));
  }

  // ── NÚT ─────────────────────────────────────────────────────────────────────

  // historyPageAction + historyRowAction BẮT BUỘC (gate check:history HIS-01/02); baseHelpAction tự ẩn khi i18n chưa có {prefix}.helpBody.
  // Nút trang theo screens.yaml: Thêm mới (form-dialog) · Lịch sử (lõi). KHÔNG Xuất Excel / Nhập Excel (dev chốt 2026-11-22).
  get pageActions() {
    return [
      addBtn(() => this.openEditDialogLocal(null), this.roleKey.Edit),
      this.historyPageAction,
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  // Nút dòng: Sửa (bấm đúp dòng cũng mở) + Lịch sử. KHÔNG deleteRow (batch_gate: bulkActions có delete ⇒ bỏ rowActions.delete; xoá một bản ghi ở footer hộp Sửa sau bước đếm tham chiếu M3).
  get rowActions() {
    return [
      editRow((el: AdvancedNoteDTO) => this.openEditDialogLocal(el), this.roleKey.Edit),
      { ...this.historyRowAction, out: true },   // dev 2026-12-24 (D13): menu «⋮» chỉ có «Lịch sử» ⇒ nút thẳng (mẫu einvoice-provider)
    ];
  }

  // Menu "Hành động (N)" (screens.yaml bulkActions: [custom, delete]): quyền theo hành động đơn (Đặt Sử dụng / Ngừng sử dụng = Edit · Xoá = Delete; R-01-05-22); mục phá huỷ đặt CUỐI. KHÔNG «Xuất đã chọn».
  // Nhãn đọc từ i18n của module (lõi chỉ gắn nhãn cố định «Xóa»).
  get bulkActions() {
    return [
      bulkBtn('toggle_on', this.translate.instant('advanced-note.bulkActivate'), () => this.bulkActivate(), { role: this.roleKey.Edit }),
      bulkBtn('toggle_off', this.translate.instant('advanced-note.bulkDeactivate'), () => this.bulkDeactivate(), { role: this.roleKey.Edit }),
      { ...deleteBulk(() => this.bulkDelete(), this.roleKey.Delete), label: this.translate.instant('advanced-note.bulkDelete') },
    ];
  }

  /** Tên hiển thị của một dòng trong hộp xác nhận xoá hàng loạt và bảng kết quả từng dòng (BulkResultDialog): «Mã – Tên». Tham số: `item` dòng đã chọn. */
  protected override bulkItemName(item: any): string {
    return item?.code && item?.name ? `${item.code} – ${item.name}` : (item?.name ?? item?.code ?? item?.id);
  }

  /** Mở hộp Thêm / Sửa ghi chú nâng cao (M2, `dialog-md`): `data` null ⇒ Thêm mới; có dòng ⇒ Sửa (hộp tự nạp lại bản ghi mới nhất bằng GetById). Đóng xong lớp nền tải lại lưới và đếm lại chip. */
  openEditDialogLocal(data: AdvancedNoteDTO | null) {
    super.openEditDialog(AdvancedNoteEditComponent, data, 'dialog-md');
  }

  // ── HÀNG LOẠT (R-01-05-21…23) ───────────────────────────────────────────────

  /**
   * Đặt Sử dụng hàng loạt (R-01-05-23): KHÔNG cần xác nhận ⇒ gọi thẳng BatchActivate cho các dòng đã chọn qua `runBulk` của lớp nền (toàn OK ⇒ toast; có lỗi từng dòng ⇒ BulkResultDialog + «thử lại»; xong bỏ chọn + tải lại lưới + đếm lại chip).
   * Tác dụng phụ: POST /BatchActivate (quyền Edit). Không có dòng chọn ⇒ không làm gì.
   */
  bulkActivate() {
    const ids = this.selectedIds();
    if (!ids.length) return;
    const turn = this.hotelTurn;
    this.runBulk(this.translate.instant('advanced-note.bulkActivate'), ids, (rows) => this.sameTurn(turn, () => this.service.batchActivate(rows)));
  }

  /**
   * «Đếm trước rồi xác nhận» hàng loạt ĐÃ GÓI SẴN cờ bận (lõi `createGuardedBulkConfirm`, recipe fe-patterns §B24): chặn bấm lần hai khi CountReferencesBatch / hộp M6 / BatchDeactivate chưa xong (tránh mở hai hộp hoặc gọi BatchDeactivate hai lần).
   * Dựng ở khởi tạo trường (trong ngữ cảnh inject) để lấy MatDialog · RESPONSE_ADAPTER · GSnackbarService · TranslateService.
   */
  private readonly deactivate = createGuardedBulkConfirm();

  /**
   * Đặt Ngừng sử dụng hàng loạt (R-01-05-23, R-01-05-8): `deactivate.run` gọi CountReferencesBatch cho các dòng đã chọn; tổng > 0 ⇒ MỘT hộp xác nhận chung M6 nêu TỔNG số ghi chú gắn phòng đang tham chiếu + số của TỪNG dòng
   * (khoá i18n `advanced-note.confirm.deactivateBulk.*`), Xác nhận ⇒ BatchDeactivate cho mọi dòng đã chọn, Từ chối ⇒ không ghi gì (giữ nguyên lựa chọn); tổng = 0 ⇒ KHÔNG hiện hộp, gọi thẳng BatchDeactivate.
   * Không đếm được (lỗi mạng / BE báo lỗi / phản hồi lạ) ⇒ không ghi (fail-closed; lỗi chưa ai báo thì toast). Ghi chú nâng cao KHÔNG có con chặn (máy chủ không chặn ngừng sử dụng) ⇒ KHÔNG khai `blockedBy` / `lineParams`.
   * Đổi khách sạn giữa chừng: phản hồi đếm về muộn bị bỏ (không mở M6; coi như không đếm được), đồng ý M6 / «thử lại» của lượt cũ không gửi gì.
   * Tác dụng phụ: POST /CountReferencesBatch (Index) rồi POST /BatchDeactivate (Edit); có thể mở hộp M6. Không có dòng chọn hoặc đang bận ⇒ không làm gì.
   */
  async bulkDeactivate() {
    const ids = this.selectedIds();
    if (!ids.length) return;
    const label = this.translate.instant('advanced-note.bulkDeactivate');
    const turn = this.hotelTurn;
    await this.deactivate.run({
      ids,
      countApi: (rows) => this.service.countReferencesBatch(rows).pipe(takeWhile(() => turn === this.hotelTurn)),
      i18nPrefix: 'advanced-note.confirm.deactivateBulk',   // title · summary({ n }) · line({ code, name, n } — mặc định của helper) · ok · cancel
      proceed: (track) => {
        if (turn !== this.hotelTurn) return;   // đã đổi khách sạn trong lúc hộp M6 mở ⇒ không ghi, không đụng lưới mới
        this.runBulk(label, ids, (rows) => this.sameTurn(turn, () => track(this.service.batchDeactivate(rows))));   // Từ chối M6 / không đếm được ⇒ không ghi gì (R-01-05-23)
      },
    });
  }

  /** Id các dòng đang được chọn trong trang hiện tại (chọn dòng chỉ trong trang; lớp nền tự bỏ chọn khi tải lại). Trả về: mảng Id (rỗng khi chưa chọn). */
  private selectedIds(): number[] {
    return this.selection.selected.map((x: AdvancedNoteDTO) => x.id);
  }
}
