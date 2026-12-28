// partner-group.component.ts — G1 «Danh sách nhóm đối tác» (screens.yaml PartnerGroupList, type: list) — gen bởi fe-developer từ biến thể list-chips (cột trạng thái BOOL ⇒ hàng chip bản BOOL, OUTPUT RULE 18) + biến thể [B] có bulk.
// MÀN RIÊNG trong menu (route FE `partner-group` = RouterLink của adm.RoleController PartnerGroup, script sso-076). Cùng khuôn Zone (#8): Xuất Excel + Nhập Excel + ô chọn dòng (colSelect, đầu tiên) + menu hàng loạt
// (listStandard KHÔNG exclude; bulkActions: [export, custom, delete]; R-03-01-20). KHÁC Zone: KHÔNG cột Loại; có cờ «Nhóm OTA»; Ngừng sử dụng KHÔNG đếm / KHÔNG cảnh báo (R-03-01-12 — chỉ xác nhận thường); sắp mặc định Id giảm dần (BE).
// Menu "Hành động (N)": Xuất đã chọn · Đặt Sử dụng · Đặt Ngừng sử dụng (xác nhận thường) · Xoá hàng loạt (đếm trước bằng createGuardedBulkConfirm, đặt CUỐI). KHÔNG nút xoá ở dòng (batch_gate: bulkActions có delete ⇒ rowActions chỉ [edit];
// xoá MỘT bản ghi = nút Xóa ở footer hộp Sửa sau bước đếm tham chiếu G3).
// Tìm ở TIÊU ĐỀ CỘT Mã / Tên / Nhóm OTA / Trạng thái, không ô tìm nhanh riêng (luật L4).
//
// MỘT VAI TRÒ = MỘT KHÁCH SẠN (dev 2026-12-11): không cột / ô lọc Khách sạn, không xem khách sạn khác. `readOnly` (fail-closed) chỉ khoá lúc chưa chắc dòng đang hiện thuộc khách sạn của vai trò:
// đang hỏi lại khách sạn sau khi ngữ cảnh đổi · chưa tải xong lượt nào. Khi khoá: Thêm mới · Sửa · hàng loạt · Nhập Excel không bấm được; SearchHotels vẫn hỏi để hộp ghi gửi khách sạn đối chiếu (A-145).
//
// LỖI MÃ KHÁCH SẠN (A-83): vai trò thuộc đơn vị CHƯA gắn khách sạn ⇒ SearchPaged 400 `HOTEL_NOT_ASSIGNED` (400 KHÔNG bị đá sang trang lỗi: interceptor chung toast câu của máy chủ + lưới hiện trạng thái lỗi «Thử lại»);
// 403 `HOTEL_ACCESS_DENIED` là nhánh INLINE của lõi (fe-patterns §B26 / `INLINE_FORBIDDEN_CODES`) — màn không phải xử lý riêng.

import { Component, Injector, ChangeDetectionStrategy, DestroyRef } from '@angular/core';
import { map, Observable, Subscription, tap } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state — import riêng (thiếu ⇒ ngc NG8001, tsc KHÔNG bắt)
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colSelect, colStt, colAction,
  addBtn, exportBtn, importBtn, editRow, bulkBtn, deleteBulk, exportSelectedBulk,
  cellBoolPillPreset, cellName, cellText, cellBool, cellCreatedDate, cellUpdatedDate, findText, findBool,
} from '@ui/base/base-main-module.component';
import { createGuardedBulkConfirm } from '@ui/dialogs/count-confirm/count-confirm.factory';
import { StatusOption } from '@ui/status-chips';
import { PARTNER_GROUP_HOTEL_PARAM, PARTNER_GROUP_PAGE_SIZE, PartnerGroupDTO } from './partner-group.model';
import { PartnerGroupService } from './partner-group.service';
import {
  ReadOnlyReason, bulkLineParams, listFailureMessage, currentHotelIdOf, needsGridReload, readOnlyHintKey, readOnlyReasonOf,
} from './partner-group.util';
import { PartnerGroupEditComponent } from './edit/partner-group-edit.component';
import { onlyOpenUsage } from '../../shared/open-usage.util';

@Component({
  selector: 'app-partner-group',
  templateUrl: './partner-group.component.html',
  imports: [SharedModule, GEmptyStateComponent],   // `g-status-chips` ĐÃ nằm trong SharedModule
  providers: [PartnerGroupService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class PartnerGroupComponent extends BaseMainModuleComponent<PartnerGroupDTO, PartnerGroupService> {
  override moduleName = 'PartnerGroup';                     // = id adm.RoleController đăng ký ở SSO (script sso-076) — quyền + «Lịch sử»
  override tableColumnSettingKey = this.moduleName;     // khoá lưu cấu hình cột
  override modulePrefix = 'partner-group';              // kebab = khoá i18n gốc = tên thư mục

  // Cột theo screens.yaml PartnerGroupList.columns (thứ tự + độ rộng): ô chọn dòng (đầu tiên, do bulkActions không rỗng) · STT · Mã (sticky, đậm) · Tên (nhấn)
  // · Nhóm OTA (cờ ✓ / ✗ + ô lọc Có/Không) · Trạng thái (pill «Sử dụng / Ngừng sử dụng» + ô lọc) · Ngày tạo · Ngày sửa.
  override columnConfigs: TableColumnConfig[] = [
    colSelect(),
    colStt(),
    // Cột Mã (kinds/list.md L8 / UL19): Mã NHẬP TAY chỉ có giới hạn kỹ thuật ≤ 50, dev CHƯA chốt độ dài thực tế N ⇒ dùng mặc định «chưa biết độ dài» = 190px (cùng Zone / GuestClass).
    col('code', { width: '190px', sticky: true, cell: cellName(), find: findText() }),
    col('name', { cell: cellText('strong'), find: findText() }),   // emphasis [code, name] (ui.emphasis) ⇒ chữ nhấn ở cả Tên
    // WIDTH-OK: cột bool tự tính độ rộng thì ô lọc «Tất cả» thiếu ~6px (ui-snap 20261210-1135, chữ bị cắt) — đặt 120px cho vừa ô lọc.
    col('isOta', { width: '120px', cell: cellBool(), find: findBool() }),   // độ rộng do lõi tính (UL27)   // DEVIATION D7 (screens.yaml): icon ✓ / ✗ như GuestClass, không pill chữ «OTA»
    col('status', { cell: cellBoolPillPreset('inUse', 'success', 'muted'), find: findBool() }),   // pill «Sử dụng / Ngừng sử dụng» của lõi (dev 2026-12-24 chốt review UX D13 — thay cột icon ✓ / ✗ của DEVIATION cũ); độ rộng do lõi tính (UL27)
    col('createdDate', { width: '150px', hidden: true, cell: cellCreatedDate() }),
    col('updatedDate', { width: '150px', hidden: true, cell: cellUpdatedDate() }),
    colAction(),
  ];

  /** Id khách sạn CỦA VAI TRÒ (phần tử `isCurrent` của SearchHotels) — hộp Thêm / Sửa gửi kèm để máy chủ đối chiếu; null khi chưa nạp / lỗi. */
  currentHotelId: number | null = null;

  /** Đang hỏi lại khách sạn của vai trò sau khi ngữ cảnh đổi ⇒ khoá ghi tới khi có câu trả lời (A-140 C7, lessons #25). */
  private checkingRoleHotel = false;

  /** Khách sạn của vai trò đã biết TRƯỚC lần hỏi lại — để biết khách sạn có ĐỔI không (đổi ⇒ dòng đang hiện không còn tin được ⇒ tải lại lưới). */
  private knownRoleHotelId: number | null = null;

  /** Lượt gọi SearchHotels đang bay — huỷ khi có lượt mới để câu trả lời cũ không đè câu mới. */
  private hotelsSub?: Subscription;

  /** Đã tải xong ít nhất một lượt lưới cho khách sạn hiện tại; chưa ⇒ chỉ đọc. */
  private gridLoaded = false;

  /**
   * FAIL-CLOSED quyền (RD-75): `hasRole(undefined)` của lõi trả TRUE, nên quyền spec khai mà DB chưa có RoleAction phải nhận khoá giả — nếu không nút hiện cho MỌI người rồi bấm ra 403.
   * Quyền của màn (api.yaml permission:): Index (SearchPaged · Count · GetById · SearchHotels · CountReferences · CountReferencesBatch — Index cũng là quyền đọc chéo) · Edit (Create · Edit · ImportTemplate · Import · BatchActivate · BatchDeactivate) · Delete (Delete · BatchDelete) · Export.
   */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Edit', 'Delete', 'Export']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /**
   * Dựng màn danh sách: gắn service vào lớp nền, bật hàng chip trạng thái bằng MỘT dòng `initStatusChips` (SAU `super(...)`) và nạp khách sạn của vai trò. Cột `status` là bool (`find: findBool()`) ⇒ bản BOOL:
   * `boolParam: true` (tham số lọc «true» / «false», danh mục chip tĩnh id 1 / 0), chọn đơn. Lớp nền tự nối cả vòng đời chip (đếm lại sau mỗi lần tải lưới trừ đổi trang / sắp xếp; dấu chờ khi đổi lọc).
   */
  constructor(injector: Injector) {
    super(injector, PartnerGroupService);
    this.initStatusChips({ param: 'status', boolParam: true, multi: false }, () => this.flagOptions(), (p) => this.service.count(p));
    this.loadHotels();
  }

  /** Dựng danh mục chip TĨNH của cột bool: id SỐ 1 = Sử dụng, 0 = Không sử dụng (khớp dây `Count`), nhãn từ khoá chung `statusChips.flagOn` / `flagOff` của platform. Trả về hai mục theo thứ tự «Sử dụng» rồi «Không sử dụng». */
  private flagOptions(): StatusOption[] {
    return [{ id: 1, name: this.translate.instant('base.pill.inUse') }, { id: 0, name: this.translate.instant('base.pill.notInUse') }];
  }

  /**
   * Nạp danh sách khách sạn (GET /SearchHotels, key trống; quyền Index) để biết khách sạn CỦA VAI TRÒ (`isCurrent`) — nền của chế độ chỉ đọc. Lỗi / phản hồi lạ ⇒ `currentHotelId` = null (fail-closed).
   * Tham số: `recheck` = đang hỏi lại sau khi ngữ cảnh đổi (được phép tải lại lưới). Tác dụng phụ: một lời gọi đọc; huỷ lượt cũ; huỷ khi màn đóng.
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

  /** Nhận khách sạn của vai trò; khi hỏi lại mà nó ĐỔI (hoặc trước đó chưa biết) thì dòng đang hiện không còn tin được ⇒ quên lượt tải rồi tải lại lưới (lessons #25). */
  private applyRoleHotel(hotelId: number | null, recheck: boolean): void {
    const reload = recheck && needsGridReload(this.knownRoleHotelId, hotelId);
    this.currentHotelId = hotelId;
    this.knownRoleHotelId = hotelId;
    this.checkingRoleHotel = false;
    if (reload) {
      this.gridLoaded = false;
      this.search();
    }
    this.cdr.markForCheck();
  }

  /**
   * Ngữ cảnh đổi: lõi phát cả khi làm mới danh mục lẫn mọi lần làm mới tài khoản ⇒ không suy từ loại sự kiện mà hỏi lại khách sạn của vai trò (CHỈ ĐỌC trong lúc hỏi);
   * chỉ khi khách sạn đó đổi mới tải lại lưới (`applyRoleHotel`).
   */
  protected override onContextChanged(): void {
    this.checkingRoleHotel = true;
    this.loadHotels(true);
  }

  /** Máy chủ từ chối lượt tải mà vẫn trả HTTP 200 + `status: false` ⇒ BÁO câu của máy chủ (hàm thuần `listFailureMessage`), không để lưới rỗng im lặng (review A-140). */
  override searchPageApi(): Observable<any> {
    return super.searchPageApi().pipe(tap((res) => {
      const message = listFailureMessage(this.responseAdapter.mutation(res));
      if (message) this.gSnack.warn({ title: message });
    }));
  }

  /** Sau mỗi lượt tải lưới thành công (kể cả sau khi ghi / nhập / hàng loạt): mở lại đường ghi. */
  override afterLoadData(): void {
    this.gridLoaded = true;
  }

  // ── KHOÁ GHI KHI CHƯA CHẮC KHÁCH SẠN ─────────────────────────────────────────

  /** Lý do đang khoá (null = ghi được) — nguồn duy nhất của `readOnly` và câu nhắc ở tooltip. */
  get readOnlyReason(): ReadOnlyReason | null {
    return readOnlyReasonOf(this.checkingRoleHotel, this.gridLoaded);
  }

  /** TRUE ⇒ khoá Thêm mới · Sửa · hàng loạt · Nhập Excel (Xuất theo bộ lọc vẫn dùng được — UI-03-01-7). */
  get readOnly(): boolean {
    return this.readOnlyReason !== null;
  }

  /** Lớp nền đọc mọi tham số trên địa chỉ và giữ nguyên cột đã lưu mà mã không còn khai ⇒ bỏ `hotelId` của liên kết cũ và cột Khách sạn cũ. */
  override initSettings() {
    super.initSettings();
    delete (this.params as unknown as Record<string, unknown>)[PARTNER_GROUP_HOTEL_PARAM];
    this.columnConfigs = this.columnConfigs.filter((c) => c.key !== 'hotelName');
  }

  /**
   * Cỡ trang MẶC ĐỊNH của màn = 50 (R-03-01-20; spec `model.yaml` root.listStandard.pageSize.default): ghi đè accessor của lớp nền (`BaseMainModuleComponent.defaultPageSize`, platform ui/base 1.12.0) —
   * dùng cho `params` lúc dựng, «Xóa bộ lọc» và paginator. BE kẹp tối đa 100 (`ListStandard.ClampPageSize`).
   */
  protected override get defaultPageSize(): number { return PARTNER_GROUP_PAGE_SIZE; }

  // historyPageAction + historyRowAction BẮT BUỘC (gate check:history HIS-01/02); baseHelpAction tự ẩn khi i18n chưa có {prefix}.helpBody.
  // Nút trang theo screens.yaml: Thêm mới (form-dialog) · Xuất Excel (POST /Export, quyền Export, gửi bộ lọc đang áp — base R47; dùng được cả ở chế độ chỉ đọc) · Nhập Excel (hộp GImportDialog của lõi, quyền Edit) · Lịch sử (lõi).
  // Đang khoá: Thêm mới + Nhập Excel `disabled` (hiện nhưng không bấm được) kèm tooltip lý do.
  get pageActions() {
    const readOnly = this.readOnly;
    const why = readOnly ? this.translate.instant(readOnlyHintKey(this.readOnlyReason)) : undefined;
    return [
      { ...addBtn(() => this.openEditDialogLocal(null), this.roleKey.Edit), disabled: readOnly, tooltip: why },
      exportBtn(() => this.exportExcel(), this.roleKey.Export),
      { ...importBtn(() => this.openImportDialog(), this.roleKey.Edit), disabled: readOnly, tooltip: why },
      this.historyPageAction,
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  // Nút dòng: Sửa (bấm đúp dòng cũng mở) + Lịch sử. KHÔNG deleteRow (batch_gate: bulkActions có delete ⇒ bỏ rowActions.delete; xoá một bản ghi ở footer hộp Sửa sau bước đếm tham chiếu G3).
  // Đang khoá: ẩn nút Sửa (`show`); lý do ở tooltip nút đầu trang; Lịch sử vẫn xem được.
  get rowActions() {
    return [
      { ...editRow((el: PartnerGroupDTO) => this.openEditDialogLocal(el), this.roleKey.Edit), show: () => !this.readOnly },
      { ...this.historyRowAction, out: true },
    ];
  }

  // Menu "Hành động (N)" (screens.yaml bulkActions: [export, custom, delete]): quyền theo hành động đơn (Xuất = Export · Đặt Sử dụng / Ngừng sử dụng = Edit · Xoá = Delete); mục phá huỷ đặt CUỐI.
  // Nhãn đọc từ i18n của module (lõi chỉ gắn nhãn cố định «Xóa» / «Xuất đã chọn»). Đang khoá: MỌI mục `disabled`.
  get bulkActions() {
    const disabled = this.readOnly;
    return [
      { ...exportSelectedBulk(() => this.exportSelected(), this.roleKey.Export), disabled },
      { ...bulkBtn('toggle_on', this.translate.instant('partner-group.bulkActivate'), () => this.bulkActivate(), { role: this.roleKey.Edit }), disabled },
      { ...bulkBtn('toggle_off', this.translate.instant('partner-group.bulkDeactivate'), () => this.bulkDeactivate(), { role: this.roleKey.Edit }), disabled },
      { ...deleteBulk(() => this.bulkDeleteChecked(), this.roleKey.Delete), label: this.translate.instant('partner-group.bulkDelete'), disabled },
    ];
  }

  /** Tên hiển thị của một dòng trong hộp xác nhận xoá hàng loạt và bảng kết quả từng dòng (BulkResultDialog): «Mã – Tên». Tham số: `item` dòng đã chọn. */
  protected override bulkItemName(item: any): string {
    return item?.code && item?.name ? `${item.code} – ${item.name}` : (item?.name ?? item?.code ?? item?.id);
  }

  /**
   * Mở hộp Thêm / Sửa nhóm đối tác (G2, `dialog-md`): `data` null ⇒ Thêm mới; có dòng ⇒ Sửa (hộp tự nạp lại bản ghi mới nhất bằng GetById). Đóng xong lớp nền tải lại lưới và đếm lại chip.
   * Chế độ chỉ đọc ⇒ KHÔNG mở (bấm đúp dòng cũng đi qua đây) — máy chủ vẫn từ chối (403) nếu lọt.
   */
  openEditDialogLocal(data: PartnerGroupDTO | null) {
    if (this.readOnly) return;
    super.openEditDialog(PartnerGroupEditComponent, data, 'dialog-md', undefined, { writeHotelId: this.currentHotelId });   // khách sạn của vai trò ĐÃ BIẾT lúc mở (khác null) ⇒ máy chủ 403 khi vai trò đổi giữa chừng (A-145)
  }

  // ── HÀNG LOẠT (R-03-01-10, 12, 13) ──────────────────────────────────────────

  /**
   * Đặt Sử dụng hàng loạt (R-03-01-10): KHÔNG cần xác nhận ⇒ gọi thẳng BatchActivate cho các dòng đã chọn qua `runBulk` của lớp nền (toàn OK ⇒ toast; có lỗi từng dòng ⇒ BulkResultDialog + «thử lại»; xong bỏ chọn + tải lại lưới + đếm lại chip).
   * Tác dụng phụ: POST /BatchActivate (quyền Edit). Không có dòng chọn hoặc đang chỉ đọc ⇒ không làm gì.
   */
  bulkActivate() {
    const ids = this.selectedIds();
    if (!ids.length || this.readOnly) return;
    this.runBulk(this.translate.instant('partner-group.bulkActivate'), ids, (rows) => this.service.batchActivate(rows));
  }

  /**
   * Đặt Ngừng sử dụng hàng loạt (R-03-01-12, R-03-01-24 / A-241): MỘT hộp xác nhận luôn mở — câu xác nhận thường, và khi còn đơn ĐANG MỞ thì thêm tổng số + số của từng nhóm (hộp «Đặt Ngừng sử dụng N nhóm đã chọn?» rồi `runBulk`).
   * Tác dụng phụ: POST /BatchDeactivate (quyền Edit). Không có dòng chọn hoặc đang chỉ đọc ⇒ không làm gì.
   */
  async bulkDeactivate() {
    const ids = this.selectedIds();
    if (!ids.length || this.readOnly) return;
    const label = this.translate.instant('partner-group.bulkDeactivate');
    const opened = this.writeStamp();
    await this.deactivateGuard.run({
      ids,
      countApi: (rows) => this.service.countReferencesBatch(rows).pipe(map(onlyOpenUsage)),
      i18nPrefix: 'partner-group.confirm.deactivateBulk',
      extraLines: [this.translate.instant('partner-group.bulkDeactivateConfirm', { n: ids.length })],
      proceed: (track) => { if (!this.refuseWrite(opened)) this.runBulk(label, ids, (rows) => track(this.service.batchDeactivate(rows))); },   // đổi khách sạn / sang chỉ đọc trong lúc hỏi ⇒ không ghi
    });
  }

  /** «Đếm trước rồi xác nhận» của Ngừng sử dụng hàng loạt (lõi `createGuardedBulkConfirm`, §B24). */
  private readonly deactivateGuard = createGuardedBulkConfirm();

  /**
   * «Đếm trước rồi xác nhận» của XOÁ HÀNG LOẠT đã gói sẵn cờ bận (lõi `createGuardedBulkConfirm`, recipe fe-patterns §B24): chặn bấm lần hai khi CountReferencesBatch / hộp đếm-trước chưa xong.
   * Dựng ở khởi tạo trường (trong ngữ cảnh inject) để lấy MatDialog · RESPONSE_ADAPTER · GSnackbarService · TranslateService. Lưu ý (lessons #5): helper LỌC dòng đếm 0 ⇒ hộp KHÔNG hiện khi mọi dòng đã chọn không còn tham chiếu.
   */
  private readonly deleteGuard = createGuardedBulkConfirm();

  /**
   * Xoá hàng loạt (R-03-01-13): `deleteGuard.run` gọi CountReferencesBatch cho các dòng đã chọn; còn dòng có tham chiếu ⇒ MỘT hộp cảnh báo chung nêu TỔNG số bản ghi + số của TỪNG dòng (khoá i18n `partner-group.confirm.deleteBulk.*`;
   * các dòng đó sẽ bị máy chủ chặn IN_USE ở bảng kết quả, dòng khác vẫn xoá) — Xác nhận ⇒ hộp «Tôi hiểu…» của lõi (`bulkDelete`), Từ chối ⇒ không xoá gì; không còn dòng nào có tham chiếu ⇒ KHÔNG hộp đếm-trước, đi thẳng hộp của lõi.
   * Không đếm được (lỗi mạng / BE báo lỗi / phản hồi lạ) ⇒ không xoá (fail-closed; phong bì lỗi được toast). Tác dụng phụ: POST /CountReferencesBatch (Index) rồi (sau xác nhận) POST /BatchDelete (Delete).
   */
  async bulkDeleteChecked() {
    const ids = this.selectedIds();
    if (!ids.length || this.readOnly) return;
    await this.deleteGuard.run({
      ids,
      countApi: (rows) => this.service.countReferencesBatch(rows),
      i18nPrefix: 'partner-group.confirm.deleteBulk',
      lineParams: (row) => bulkLineParams(row),
      proceed: () => this.bulkDelete(),   // Từ chối hộp đếm-trước / không đếm được ⇒ không vào đây
    });
  }

  /** Id các dòng đang được chọn trong trang hiện tại (chọn dòng chỉ trong trang; lớp nền tự bỏ chọn khi tải lại). Trả về: mảng Id (rỗng khi chưa chọn). */
  private selectedIds(): number[] {
    return this.selection.selected.map((x: PartnerGroupDTO) => x.id);
  }
}
