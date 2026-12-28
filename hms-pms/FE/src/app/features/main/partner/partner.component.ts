// partner.component.ts — M1 «Danh sách đối tác» (screens.yaml PartnerList, type: list) — biến thể list có hàng chip trạng thái BOOL + hàng loạt, cùng khuôn PartnerGroup (#18).
// MÀN RIÊNG trong menu (route FE `partner` = RouterLink của adm.RoleController Partner, script sso-079).
// Menu «Hành động (N)» (R-03-02-35): Xuất đã chọn · Đặt Sử dụng · Đặt Ngừng sử dụng (xác nhận thường) · Xoá hàng loạt (đếm trước bằng createGuardedBulkConfirm, đặt CUỐI). KHÔNG nút xoá ở dòng (batch_gate) —
// xoá MỘT bản ghi = nút Xoá ở chân hộp Sửa sau bước đếm tham chiếu (M3). Đối tác mặc định trong lô: máy chủ loại (DEFAULT_PROTECTED — R-03-02-24), báo ở bảng kết quả từng dòng.
// Tìm ở TIÊU ĐỀ CỘT Mã / MST / Tên / Điện thoại / Email / Địa chỉ (khi bật cột) / Trạng thái (luật L4); cột Nhóm nguồn khách KHÔNG có ô lọc (R-03-02-31).
// Ô «Mã / MST» hai dòng = ô BESPOKE của `[content]` (xem .html — khung chưa có kiểu ô hai dòng); ô lọc của cột gửi `code`, máy chủ khớp Mã HOẶC Mã số thuế.
//
// MỘT VAI TRÒ = MỘT KHÁCH SẠN (dev 2026-12-11): không cột / ô lọc Khách sạn, không xem khách sạn khác. `readOnly` (fail-closed) chỉ khoá lúc chưa chắc dòng đang hiện thuộc khách sạn của vai trò:
// đang hỏi lại khách sạn sau khi ngữ cảnh đổi · chưa tải xong lượt nào. Khi khoá: Thêm mới · Sửa · hàng loạt · Nhập Excel · Xuất Excel không bấm được, tooltip nút đầu trang nói lý do.
// DẢI «chưa có đối tác mặc định» (R-03-02-27): hỏi GetDefaultStatus sau mỗi lượt tải lưới; hiện cả khi chỉ đọc nhưng khi đó không kèm liên kết tạo.
// KHÔNG tra cứu mã số thuế (R-03-02-36).
// ĐỔI KHÁCH SẠN khi màn đang mở (A-140 C7, lessons #25 — khuôn floor): đơn vị của vai trò đổi ⇒ tăng lượt `hotelTurn` + bỏ chọn; lệnh ghi hàng loạt còn treo của lượt cũ (`sameTurn`) không gửi mà báo `partner.hotelChanged`.

import { Component, Injector, ChangeDetectionStrategy, DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { EMPTY, map, Observable, Subscription, takeWhile } from 'rxjs';
import type { ContextChange } from '@core/services/role-context.service';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state — import riêng
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colSelect, colStt, colAction,
  addBtn, exportBtn, importBtn, editRow, bulkBtn, deleteBulk, exportSelectedBulk,
  cellBoolPillPreset, cellName, cellText, cellCreatedDate, cellUpdatedDate, findText, findBool,
} from '@ui/base/base-main-module.component';
import type { BatchConfirmData } from '@ui/dialogs/batch-confirm/batch-confirm.component';
import { createGuardedBulkConfirm } from '@ui/dialogs/count-confirm/count-confirm.factory';
import { StatusOption } from '@ui/status-chips';
import { PARTNER_HOTEL_PARAM, PARTNER_PAGE_SIZE, PartnerDTO } from './partner.model';
import { PartnerService } from './partner.service';
import {
  DefaultStatusState, ReadOnlyReason, bulkLineParams, currentHotelIdOf, defaultStatusOf, isDefaultWarningVisible, needsGridReload, readOnlyHintKey, readOnlyReasonOf, withDefaultTag,
} from './partner.util';
import { PartnerEditComponent } from './edit/partner-edit.component';
import { onlyOpenUsage } from '../../shared/open-usage.util';

@Component({
  selector: 'app-partner',
  templateUrl: './partner.component.html',
  imports: [SharedModule, GEmptyStateComponent],
  providers: [PartnerService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class PartnerComponent extends BaseMainModuleComponent<PartnerDTO, PartnerService> {
  override moduleName = 'Partner';                     // = id adm.RoleController đăng ký ở SSO (script sso-079) — quyền + «Lịch sử»
  override tableColumnSettingKey = this.moduleName;    // khoá lưu cấu hình cột
  override modulePrefix = 'partner';                   // kebab = khoá i18n gốc = tên thư mục

  // Cột theo screens.yaml PartnerList.columns (UI-03-02-4: 8 cột hiện mặc định): ô chọn dòng · STT · Nhóm nguồn khách · Mã / MST · Tên (nhãn «Mặc định») · Điện thoại · Email · Trạng thái; Địa chỉ, Ngày tạo, Ngày sửa ẩn mặc định.
  override columnConfigs: TableColumnConfig[] = [
    colSelect(),
    colStt(),
    col('partnerGroupName', { width: '120px', sortable: false, cell: cellText(undefined, { wrap: true }) }),   // KHÔNG ô lọc (R-03-02-31)
    // Một ô hai dòng: Mã (dòng trên, `g-cell` lõi) + Mã số thuế (dòng dưới) — vẽ ở `[content]` của .html. Nhãn cột «Mã / MST» khác nhãn ô «Mã» trong hộp.
    col('code', { label: 'partner.codeTaxColumn', width: '190px', sticky: true, cell: cellName(), find: findText() }),
    col('name', { cell: cellText('strong', { suffixText: { field: 'defaultTag', color: 'muted' } }), find: findText() }),
    col('status', { cell: cellBoolPillPreset('inUse', 'success', 'muted'), find: findBool() }),   // pill «Sử dụng / Ngừng sử dụng» của lõi (dev 2026-12-24 chốt review UX D13 — thay cột icon ✓ / ✗ của DEVIATION cũ); độ rộng do lõi tính (UL27)
    col('phone', { width: '120px', cell: cellText(), find: findText() }),
    col('email', { width: '155px', cell: cellText(), find: findText() }),
    col('address', { hidden: true, cell: cellText(), find: findText() }),
    col('createdDate', { width: '150px', hidden: true, cell: cellCreatedDate() }),
    col('updatedDate', { width: '150px', hidden: true, cell: cellUpdatedDate() }),
    colAction(),
  ];

  /** Khách sạn của vai trò theo câu trả lời gần nhất (SearchHotels, phần tử `isCurrent`) — mốc so khi hỏi lại. */
  private knownRoleHotelId: number | null = null;

  /** TRUE trong lúc hỏi lại khách sạn của vai trò sau khi ngữ cảnh đổi ⇒ chỉ đọc. */
  private checkingRoleHotel = false;

  /** Lượt SearchHotels đang bay — huỷ khi hỏi lại để câu trả lời cũ không đè câu mới. */
  private hotelsSub?: Subscription;

  /** Đã tải xong ít nhất một lượt lưới cho khách sạn hiện tại; chưa ⇒ chỉ đọc. */
  private gridLoaded = false;

  /** Câu trả lời gần nhất của GetDefaultStatus (gắn với khách sạn đã hỏi); null = chưa biết ⇒ không cảnh báo. */
  defaultStatus: DefaultStatusState | null = null;

  /** Lượt GetDefaultStatus đang bay — huỷ khi có lượt mới để câu trả lời cũ không đè câu mới. */
  private defaultStatusSub?: Subscription;

  /** FAIL-CLOSED quyền (RD-75): quyền spec khai mà DB chưa có RoleAction phải nhận khoá giả — nếu không nút hiện cho MỌI người rồi bấm ra 403. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Edit', 'Delete', 'Export']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /** Dựng màn: gắn service, bật hàng chip trạng thái bản BOOL (`status`) và nạp khách sạn của vai trò. */
  constructor(injector: Injector) {
    super(injector, PartnerService);
    this.initStatusChips({ param: 'status', boolParam: true, multi: false }, () => this.flagOptions(), (p) => this.service.count(p));
    this.loadHotels();
  }

  /** Danh mục chip TĨNH của cột bool: 1 = Sử dụng, 0 = Không sử dụng (khớp `Count`). */
  private flagOptions(): StatusOption[] {
    return [{ id: 1, name: this.translate.instant('base.pill.inUse') }, { id: 0, name: this.translate.instant('base.pill.notInUse') }];
  }

  /**
   * Nạp danh sách khách sạn (GET /SearchHotels) để biết khách sạn CỦA VAI TRÒ. Lỗi / phản hồi lạ ⇒ null (fail-closed). Huỷ lượt cũ.
   * Tham số: `recheck` = đang hỏi lại sau khi ngữ cảnh đổi (được phép tải lại lưới).
   */
  private loadHotels(recheck = false): void {
    this.hotelsSub?.unsubscribe();
    this.hotelsSub = this.service.searchHotels().pipe(takeUntilDestroyed(this.injector.get(DestroyRef))).subscribe({
      next: (res) => {
        const mutation = this.responseAdapter.mutation(res);
        const payload = mutation.ok ? this.responseAdapter.payload<unknown>(res) : null;
        this.applyRoleHotel(currentHotelIdOf(payload), recheck);
      },
      error: () => this.applyRoleHotel(null, recheck),
    });
  }

  /** Nhận khách sạn của vai trò; khi hỏi lại mà nó ĐỔI (hoặc trước đó chưa biết) thì dòng đang hiện không còn tin được ⇒ quên lượt tải và trạng thái mặc định rồi tải lại lưới. */
  private applyRoleHotel(hotelId: number | null, recheck: boolean): void {
    const reload = recheck && needsGridReload(this.knownRoleHotelId, hotelId);
    this.knownRoleHotelId = hotelId;
    this.checkingRoleHotel = false;
    if (reload) {
      this.gridLoaded = false;
      this.defaultStatus = null;
      this.search();
    }
    this.cdr.markForCheck();
  }

  /** Đơn vị của vai trò ứng với dữ liệu đang hiện — máy chủ suy khách sạn từ đơn vị này (A-83), nên đơn vị đổi = khách sạn đổi. */
  private loadedDepartment = this.roleContext.currentDepartment;

  /** Số thứ tự lượt khách sạn: tăng mỗi lần đổi khách sạn; việc bắt đầu ở lượt cũ (đếm tham chiếu, hộp xác nhận, «thử lại» của lô) không được ghi / mở tiếp (A-140 C7, lessons #25). */
  private hotelTurn = 0;

  /**
   * Ngữ cảnh đổi: lõi phát cả khi làm mới danh mục (`catalog`) lẫn MỌI lần làm mới tài khoản (`account`, không chỉ đổi vai trò) ⇒ không suy từ loại sự kiện mà hỏi lại khách sạn của vai trò
   * (chỉ đọc trong lúc hỏi); chỉ khi khách sạn đó đổi mới tải lại lưới (`applyRoleHotel`). Đơn vị đổi (`account`) ⇒ tăng `hotelTurn` + bỏ chọn NGAY (Id của khách sạn cũ không được gửi đi).
   */
  protected override onContextChanged(change?: ContextChange): void {
    const department = this.roleContext.currentDepartment;
    if (change?.kind === 'account' && department !== this.loadedDepartment) {
      this.loadedDepartment = department;
      this.hotelTurn++;
      this.selection.clear();
    }
    this.checkingRoleHotel = true;
    this.loadHotels(true);
  }

  /**
   * Lời gọi ghi của một thao tác hàng loạt bắt đầu ở lượt `turn`: còn đúng lượt ⇒ gọi như thường; đã đổi khách sạn ⇒ BÁO `partner.hotelChanged` rồi không gọi gì (nguồn rỗng — hộp lô đóng không im lặng).
   * Tham số: `turn` lượt lúc bắt đầu; `call` tạo lời gọi ghi.
   */
  private sameTurn<R>(turn: number, call: () => Observable<R>): Observable<R> {
    if (turn === this.hotelTurn) return call();
    this.gSnack.warn({ title: this.translate.instant('partner.hotelChanged') });
    return EMPTY;
  }

  /** Mọi hộp xác nhận hàng loạt của lớp nền (ở màn này: Xoá hàng loạt): đồng ý hoặc «thử lại» sau khi đã đổi khách sạn thì KHÔNG gửi Id của khách sạn cũ. Tham số như lớp nền. */
  protected override confirmBulk(label: string, dialogData: BatchConfirmData, apiCall: (ids: any[], note?: string) => Observable<any>): void {
    const turn = this.hotelTurn;
    super.confirmBulk(label, dialogData, (ids, note) => this.sameTurn(turn, () => apiCall(ids, note)));
  }

  /** Sau mỗi lượt tải lưới thành công (kể cả sau khi ghi / nhập / hàng loạt): mở lại đường ghi, gắn nhãn «Mặc định» và hỏi lại trạng thái đối tác mặc định. */
  override afterLoadData(): void {
    this.gridLoaded = true;
    withDefaultTag(this.listData, this.translate.instant('partner.defaultTag'));
    this.loadDefaultStatus();
  }

  /** GET /GetDefaultStatus của khách sạn đang làm việc; lỗi / phản hồi lạ ⇒ null (không cảnh báo). Huỷ lượt cũ. */
  private loadDefaultStatus(): void {
    this.defaultStatusSub?.unsubscribe();
    this.defaultStatusSub = this.service.getDefaultStatus(null).pipe(takeUntilDestroyed(this.injector.get(DestroyRef))).subscribe({
      next: (res) => {
        const mutation = this.responseAdapter.mutation(res);
        this.defaultStatus = mutation.ok ? defaultStatusOf(this.responseAdapter.payload<unknown>(res), null) : null;
        this.cdr.markForCheck();
      },
      error: () => { this.defaultStatus = null; this.cdr.markForCheck(); },
    });
  }

  /** TRUE ⇒ hiện dải cảnh báo «Khách sạn chưa có đối tác mặc định Khách lẻ…» (R-03-02-27). */
  get showDefaultWarning(): boolean {
    return this.gridLoaded && isDefaultWarningVisible(this.defaultStatus, null);
  }

  // ── KHOÁ GHI KHI CHƯA CHẮC KHÁCH SẠN ─────────────────────────────────────────

  /** Lý do đang khoá (null = ghi được) — nguồn duy nhất của `readOnly` và câu nhắc ở tooltip. */
  get readOnlyReason(): ReadOnlyReason | null {
    return readOnlyReasonOf(this.checkingRoleHotel, this.gridLoaded);
  }

  /** TRUE ⇒ khoá Thêm mới · Sửa · hàng loạt · Nhập · Xuất. */
  get readOnly(): boolean {
    return this.readOnlyReason !== null;
  }

  /** Lớp nền đọc mọi tham số trên địa chỉ và giữ nguyên cột đã lưu mà mã không còn khai ⇒ bỏ `hotelId` của liên kết cũ và cột Khách sạn cũ. */
  override initSettings() {
    super.initSettings();
    delete (this.params as unknown as Record<string, unknown>)[PARTNER_HOTEL_PARAM];
    this.columnConfigs = this.columnConfigs.filter((c) => c.key !== 'hotelName');
  }

  /** Cỡ trang MẶC ĐỊNH = 50 (F-03-02 luồng Xem); BE kẹp tối đa 100. */
  protected override get defaultPageSize(): number { return PARTNER_PAGE_SIZE; }

  // historyPageAction + historyRowAction BẮT BUỘC (gate check:history). Chế độ chỉ đọc: Thêm mới · Xuất Excel · Nhập Excel `disabled` (hiện nhưng không bấm được — UI-03-02-13) kèm tooltip nêu ĐÚNG lý do.
  get pageActions() {
    const reason = this.readOnlyReason;
    const readOnly = reason !== null;
    const why = readOnly ? this.translate.instant(readOnlyHintKey(reason)) : undefined;
    return [
      { ...addBtn(() => this.openEditDialogLocal(null), this.roleKey.Edit), disabled: readOnly, tooltip: why },
      { ...exportBtn(() => this.exportList(), this.roleKey.Export), disabled: readOnly, tooltip: why },
      { ...importBtn(() => this.openImport(), this.roleKey.Edit), disabled: readOnly, tooltip: why },
      this.historyPageAction,
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  // Nút dòng: Sửa (bấm đúp dòng cũng mở) + Lịch sử. KHÔNG deleteRow (batch_gate). Đang khoá: ẩn nút Sửa (nút dòng của lõi không có trạng thái khoá); lý do ở tooltip nút đầu trang.
  get rowActions() {
    return [
      { ...editRow((el: PartnerDTO) => this.openEditDialogLocal(el), this.roleKey.Edit), show: () => !this.readOnly },
      { ...this.historyRowAction, out: true },
    ];
  }

  // Menu «Hành động (N)» (R-03-02-35): quyền theo hành động đơn; mục phá huỷ đặt CUỐI. Chế độ chỉ đọc: MỌI mục `disabled`.
  get bulkActions() {
    const disabled = this.readOnly;
    return [
      { ...exportSelectedBulk(() => this.exportChecked(), this.roleKey.Export), disabled },
      { ...bulkBtn('toggle_on', this.translate.instant('partner.bulkActivate'), () => this.bulkActivate(), { role: this.roleKey.Edit }), disabled },
      { ...bulkBtn('toggle_off', this.translate.instant('partner.bulkDeactivate'), () => this.bulkDeactivate(), { role: this.roleKey.Edit }), disabled },
      { ...deleteBulk(() => this.bulkDeleteChecked(), this.roleKey.Delete), label: this.translate.instant('partner.bulkDelete'), disabled },
    ];
  }

  /** Tên hiển thị của một dòng trong hộp xoá hàng loạt và bảng kết quả từng dòng: «Mã – Tên». */
  protected override bulkItemName(item: any): string {
    return item?.code && item?.name ? `${item.code} – ${item.name}` : (item?.name ?? item?.code ?? item?.id);
  }

  /** Mở hộp Thêm / Sửa (M2, `dialog-lg`): `data` null ⇒ Thêm mới. Chế độ chỉ đọc ⇒ KHÔNG mở (bấm đúp dòng cũng đi qua đây). */
  openEditDialogLocal(data: PartnerDTO | null) {
    if (this.readOnly) return;
    super.openEditDialog(PartnerEditComponent, data, 'dialog-lg', undefined, { hotelHasDefault: this.defaultStatus?.hasDefault ?? null });
  }

  /** Xuất Excel theo bộ lọc (R-03-02-33) — chỉ khách sạn đang làm việc. */
  exportList() {
    if (this.readOnly) return;
    this.exportExcel();
  }

  /** Nhập Excel bằng hộp chung của lõi (R-03-02-34): cảnh báo mềm nằm trong cột «Thông báo» của dòng hợp lệ. */
  openImport() {
    if (this.readOnly) return;
    this.openImportDialog();
  }

  // ── HÀNG LOẠT (R-03-02-35) ──────────────────────────────────────────────────

  /** Xuất các dòng đã chọn. */
  exportChecked() {
    if (this.readOnly) return;
    this.exportSelected();
  }

  /** Đặt Sử dụng hàng loạt: không cần xác nhận ⇒ BatchActivate qua `runBulk`. */
  bulkActivate() {
    const ids = this.selectedIds();
    if (!ids.length || this.readOnly) return;
    const turn = this.hotelTurn;
    this.runBulk(this.translate.instant('partner.bulkActivate'), ids, (rows) => this.sameTurn(turn, () => this.service.batchActivate(rows)));
  }

  /** «Đếm trước rồi xác nhận» của Ngừng sử dụng hàng loạt (lõi `createGuardedBulkConfirm`, §B24). */
  private readonly deactivateGuard = createGuardedBulkConfirm();

  /**
   * Đặt Ngừng sử dụng hàng loạt (R-03-02-38, A-241): MỘT hộp xác nhận luôn mở — câu xác nhận thường, và khi còn đơn ĐANG MỞ thì thêm tổng số + số của từng đối tác. Đồng ý ⇒ BatchDeactivate.
   * Từ chối / không đếm được / đổi khách sạn giữa chừng ⇒ không ghi. Tác dụng phụ: POST /CountReferencesBatch (Index), POST /BatchDeactivate (Edit).
   */
  async bulkDeactivate() {
    const ids = this.selectedIds();
    if (!ids.length || this.readOnly) return;
    const label = this.translate.instant('partner.bulkDeactivate');
    const turn = this.hotelTurn;
    await this.deactivateGuard.run({
      ids,
      countApi: (rows) => this.service.countReferencesBatch(rows).pipe(takeWhile(() => turn === this.hotelTurn), map(onlyOpenUsage)),
      i18nPrefix: 'partner.confirm.deactivateBulk',
      extraLines: [this.translate.instant('partner.bulkDeactivateConfirm', { n: ids.length })],
      proceed: (track) => { this.runBulk(label, ids, (rows) => this.sameTurn(turn, () => track(this.service.batchDeactivate(rows)))); },   // đổi khách sạn lúc hộp đang mở ⇒ sameTurn báo và không ghi
    });
  }

  /** «Đếm trước rồi xác nhận» của XOÁ HÀNG LOẠT (lõi `createGuardedBulkConfirm`, §B24); helper lọc dòng đếm 0 ⇒ hộp không hiện khi không dòng nào còn tham chiếu. */
  private readonly deleteGuard = createGuardedBulkConfirm();

  /** Xoá hàng loạt (R-03-02-20/35): đếm CountReferencesBatch → hộp cảnh báo nếu còn tham chiếu → hộp «Tôi hiểu…» của lõi (`bulkDelete`). Không đếm được ⇒ không xoá. */
  async bulkDeleteChecked() {
    const ids = this.selectedIds();
    if (!ids.length || this.readOnly) return;
    const turn = this.hotelTurn;
    await this.deleteGuard.run({
      ids,
      countApi: (rows) => this.service.countReferencesBatch(rows).pipe(takeWhile(() => turn === this.hotelTurn)),
      i18nPrefix: 'partner.confirm.deleteBulk',
      lineParams: (row) => bulkLineParams(row),
      proceed: () => { if (turn === this.hotelTurn) this.bulkDelete(); },   // đổi khách sạn trong lúc đếm / hộp cảnh báo mở ⇒ không mở hộp xoá (confirmBulk còn chặn lần nữa)
    });
  }

  /** Id các dòng đang được chọn trong trang hiện tại. */
  private selectedIds(): number[] {
    return this.selection.selected.map((x: PartnerDTO) => x.id);
  }
}
