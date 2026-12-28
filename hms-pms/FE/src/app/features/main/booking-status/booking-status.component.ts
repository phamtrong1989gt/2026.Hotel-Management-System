// booking-status.component.ts — M1 «Danh sách nguồn đặt phòng» (screens.yaml BookingStatusList, type: list) — gen bởi fe-developer từ biến thể list-chips (cột trạng thái BOOL ⇒ hàng chip bản BOOL, OUTPUT RULE 18) + biến thể [B] có bulk.
// Khác GuestClass / MeasureUnit: module ĐẦU TIÊN của PMS có Xuất Excel + Nhập Excel + ô chọn dòng (colSelect, đầu tiên) + menu hàng loạt (listStandard KHÔNG exclude; bulkActions: [export, custom, delete]; R-01-04-18…22).
// Menu "Hành động (N)": Xuất đã chọn · Đặt Sử dụng · Đặt Ngừng sử dụng (M6 khi còn tham chiếu — recipe fe-patterns §B24, luồng «đếm trước rồi xác nhận» + cờ bận do helper lõi `@ui/dialogs/count-confirm` giữ) · Xoá hàng loạt (đặt CUỐI). KHÔNG nút xoá ở dòng (batch_gate: bulkActions có delete ⇒ rowActions chỉ [edit]; xoá MỘT bản ghi = nút Xóa ở footer hộp Sửa M2).
// Tìm ở TIÊU ĐỀ CỘT Mã / Tên / Trạng thái, không ô tìm nhanh riêng (UI-01-04-1, luật L4).
// Danh mục THEO KHÁCH SẠN (A-97): máy chủ lọc / gán khách sạn theo vai trò — màn KHÔNG gửi HotelId, không có ô chọn khách sạn. Đổi ngữ cảnh tài khoản thì tải lại; đổi khách sạn (đơn vị của vai trò — A-83) thì bỏ dòng, lựa chọn, số đếm,
// bộ lọc cũ và chặn mọi lệnh ghi hàng loạt còn treo của khách sạn cũ (số thứ tự lượt `hotelTurn`).

import { Component, Injector, ChangeDetectionStrategy } from '@angular/core';
import { EMPTY, Observable, takeWhile } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state — import riêng (thiếu ⇒ ngc NG8001, tsc KHÔNG bắt)
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colSelect, colStt, colAction,
  addBtn, exportBtn, importBtn, editRow, bulkBtn, deleteBulk, exportSelectedBulk,
  cellName, cellText, cellBoolPillPreset, cellCreatedDate, cellUpdatedDate, findText, findBool,
} from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import type { BatchConfirmData } from '@ui/dialogs/batch-confirm/batch-confirm.component';
import { createGuardedBulkConfirm } from '@ui/dialogs/count-confirm/count-confirm.factory';
import { StatusOption } from '@ui/status-chips';
import { BOOKING_STATUS_PAGE_SIZE, BookingStatusDTO } from './booking-status.model';
import { BookingStatusService } from './booking-status.service';
import { BookingStatusEditComponent } from './edit/booking-status-edit.component';
import { openNote } from '../../shared/open-usage.util';

@Component({
  selector: 'app-booking-status',
  templateUrl: './booking-status.component.html',
  imports: [SharedModule, GEmptyStateComponent],   // `g-status-chips` ĐÃ nằm trong SharedModule
  providers: [BookingStatusService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class BookingStatusComponent extends BaseMainModuleComponent<BookingStatusDTO, BookingStatusService> {
  override moduleName = 'BookingStatus';                 // = id adm.RoleController đăng ký ở SSO (script sso-060) — quyền + «Lịch sử»
  override tableColumnSettingKey = this.moduleName;  // khoá lưu cấu hình cột
  override modulePrefix = 'booking-status';          // kebab = khoá i18n gốc = tên thư mục

  // Cột theo screens.yaml BookingStatusList.columns (thứ tự + độ rộng): ô chọn dòng (đầu tiên, do bulkActions không rỗng) · STT · Mã (sticky, đậm) · Tên (nhấn) · Trạng thái (cờ bật/tắt + ô lọc Có/Không) · Ngày tạo · Ngày sửa.
  override columnConfigs: TableColumnConfig[] = [
    colSelect(),
    colStt(),
    // Cột Mã (kinds/list.md L8 / UL19): Mã NHẬP TAY chỉ có giới hạn kỹ thuật ≤ 50, dev CHƯA chốt độ dài thực tế N ⇒ KHÔNG khai CODE-LEN thấp để qua máy canh: dùng mặc định «chưa biết độ dài» = 190px (cùng GuestClass / MeasureUnit);
    // dev chốt N ⇒ khai `// CODE-LEN: N` và `width = N × 9 + 20` (không quickFilter).
    col('code', { width: '190px', sticky: true, cell: cellName(), find: findText() }),
    col('name', { cell: cellText('strong'), find: findText() }),   // emphasis [code, name] (ui.emphasis) ⇒ chữ nhấn ở cả Tên
    // dev 2026-12-24 (D13): chữ «Sử dụng / Ngừng sử dụng» (pill của lõi `base.pill.*` — cùng mẫu Hotel), tắt = xám; «Ngày tạo / Ngày sửa» ẨN mặc định (hiện ở «Cấu hình cột»).
    col('status', { cell: cellBoolPillPreset('inUse', 'success', 'muted'), find: findBool() }),   // UL27 / L10: cột trạng thái KHÔNG khai độ rộng — lõi tự tính
    col('createdDate', { width: '150px', hidden: true, cell: cellCreatedDate() }),
    col('updatedDate', { width: '150px', hidden: true, cell: cellUpdatedDate() }),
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
    super(injector, BookingStatusService);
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

  /**
   * Ngữ cảnh đổi tại chỗ (A-83, A-97). Chỉ xử lý `account` (danh mục đổi không liên quan: màn không nạp danh sách riêng nào). Cùng đơn vị (làm mới tài khoản / quyền) ⇒ tải lại lưới, GIỮ bộ lọc.
   * Đổi đơn vị ⇒ khách sạn khác: tăng lượt, bỏ NGAY dòng + lựa chọn + tổng số + số đếm chip của khách sạn cũ (kể cả khi lượt tải mới lỗi), rồi xoá bộ lọc cũ và tải lại (`setDefaultFind` — lớp nền huỷ lượt tải đang bay nên phản hồi muộn không ghi đè).
   * Tham số: `change` sự kiện ngữ cảnh của lõi. Tác dụng phụ: đổi trạng thái lưới, gọi SearchPaged + Count.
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

  /** Lời gọi ghi của một thao tác hàng loạt bắt đầu ở lượt `turn`: đã đổi khách sạn ⇒ không gọi gì (nguồn rỗng — lớp nền không báo, không tải lại); còn đúng lượt ⇒ gọi như thường. Tham số: `turn` lượt lúc bắt đầu; `call` tạo lời gọi ghi. */
  private sameTurn<R>(turn: number, call: () => Observable<R>): Observable<R> {
    return turn === this.hotelTurn ? call() : EMPTY;
  }

  /** Mọi hộp xác nhận hàng loạt của lớp nền (ở màn này: Xoá hàng loạt): đồng ý hoặc «thử lại» sau khi đã đổi khách sạn thì KHÔNG gửi Id của khách sạn cũ. Tham số như lớp nền. */
  protected override confirmBulk(label: string, dialogData: BatchConfirmData, apiCall: (ids: any[], note?: string) => Observable<any>): void {
    const turn = this.hotelTurn;
    super.confirmBulk(label, dialogData, (ids, note) => this.sameTurn(turn, () => apiCall(ids, note)));
  }

  /** Dựng danh mục chip TĨNH của cột bool: id SỐ 1 = Sử dụng, 0 = Ngừng sử dụng (khớp dây `Count`), nhãn từ khoá RIÊNG của module `booking-status.chipOn` / `chipOff` (dev 2026-12-24, D13 — mẫu Hotel; không dùng `statusChips.flagOff` «Không sử dụng»). Trả về hai mục theo thứ tự «Sử dụng» rồi «Không sử dụng». */
  private flagOptions(): StatusOption[] {
    return [{ id: 1, name: this.translate.instant('booking-status.chipOn') }, { id: 0, name: this.translate.instant('booking-status.chipOff') }];
  }

  /**
   * Cỡ trang MẶC ĐỊNH của màn = 50 (R-01-04-16; spec `model.yaml` root.listStandard.pageSize.default): ghi đè accessor của lớp nền (`BaseMainModuleComponent.defaultPageSize`, platform ui/base 1.12.0) —
   * dùng cho `params` lúc dựng, «Xóa bộ lọc» và paginator. BE kẹp tối đa 100 (`ListStandard.ClampPageSize`).
   */
  protected override get defaultPageSize(): number { return BOOKING_STATUS_PAGE_SIZE; }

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

  // Nút dòng: Sửa (bấm đúp dòng cũng mở) + Lịch sử. KHÔNG deleteRow (batch_gate: bulkActions có delete ⇒ bỏ rowActions.delete; xoá một bản ghi ở footer hộp Sửa sau bước đếm tham chiếu M3).
  get rowActions() {
    return [
      editRow((el: BookingStatusDTO) => this.openEditDialogLocal(el), this.roleKey.Edit),
      { ...this.historyRowAction, out: true },   // dev 2026-12-24 (D13): menu «⋮» chỉ có «Lịch sử» ⇒ nút thẳng (mẫu einvoice-provider)
    ];
  }

  // Menu "Hành động (N)" (screens.yaml bulkActions: [export, custom, delete]): quyền theo hành động đơn (Xuất = Export · Đặt Sử dụng / Ngừng sử dụng = Edit · Xoá = Delete; R-01-04-20); mục phá huỷ đặt CUỐI.
  // Nhãn đọc từ i18n của module (lõi chỉ gắn nhãn cố định «Xóa» / «Xuất đã chọn»).
  get bulkActions() {
    return [
      exportSelectedBulk(() => this.exportSelected(), this.roleKey.Export),
      bulkBtn('toggle_on', this.translate.instant('booking-status.bulkActivate'), () => this.bulkActivate(), { role: this.roleKey.Edit }),
      bulkBtn('toggle_off', this.translate.instant('booking-status.bulkDeactivate'), () => this.bulkDeactivate(), { role: this.roleKey.Edit }),
      { ...deleteBulk(() => this.bulkDelete(), this.roleKey.Delete), label: this.translate.instant('booking-status.bulkDelete') },
    ];
  }

  /** Tên hiển thị của một dòng trong hộp xác nhận xoá hàng loạt và bảng kết quả từng dòng (BulkResultDialog): «Mã – Tên». Tham số: `item` dòng đã chọn. */
  protected override bulkItemName(item: any): string {
    return item?.code && item?.name ? `${item.code} – ${item.name}` : (item?.name ?? item?.code ?? item?.id);
  }

  /** Mở hộp Thêm / Sửa nguồn đặt phòng (M2, `dialog-md`): `data` null ⇒ Thêm mới; có dòng ⇒ Sửa (hộp tự nạp lại bản ghi mới nhất bằng GetById). Đóng xong lớp nền tải lại lưới và đếm lại chip. */
  openEditDialogLocal(data: BookingStatusDTO | null) {
    super.openEditDialog(BookingStatusEditComponent, data, 'dialog-md');
  }

  // ── HÀNG LOẠT (R-01-04-20…22) ───────────────────────────────────────────────

  /**
   * Đặt Sử dụng hàng loạt (R-01-04-22): KHÔNG cần xác nhận ⇒ gọi thẳng BatchActivate cho các dòng đã chọn qua `runBulk` của lớp nền (toàn OK ⇒ toast; có lỗi từng dòng ⇒ BulkResultDialog + «thử lại»; xong bỏ chọn + tải lại lưới + đếm lại chip).
   * Tác dụng phụ: POST /BatchActivate (quyền Edit). Không có dòng chọn ⇒ không làm gì.
   */
  bulkActivate() {
    const ids = this.selectedIds();
    if (!ids.length) return;
    const turn = this.hotelTurn;
    this.runBulk(this.translate.instant('booking-status.bulkActivate'), ids, (rows) => this.sameTurn(turn, () => this.service.batchActivate(rows)));
  }

  /**
   * «Đếm trước rồi xác nhận» hàng loạt ĐÃ GÓI SẴN cờ bận (lõi `createGuardedBulkConfirm`, recipe fe-patterns §B24): chặn bấm lần hai khi CountReferencesBatch / hộp M6 / BatchDeactivate chưa xong (tránh mở hai hộp hoặc gọi BatchDeactivate hai lần).
   * Dựng ở khởi tạo trường (trong ngữ cảnh inject) để lấy MatDialog · RESPONSE_ADAPTER · GSnackbarService · TranslateService.
   */
  private readonly deactivate = createGuardedBulkConfirm();

  /**
   * Đặt Ngừng sử dụng hàng loạt (R-01-04-22, R-01-04-8): `deactivate.run` gọi CountReferencesBatch cho các dòng đã chọn; tổng > 0 ⇒ MỘT hộp xác nhận chung M6 nêu TỔNG số bản ghi đang tham chiếu + số của TỪNG dòng
   * (khoá i18n `booking-status.confirm.deactivateBulk.*`), Xác nhận ⇒ BatchDeactivate cho mọi dòng đã chọn, Từ chối ⇒ không ghi gì (giữ nguyên lựa chọn); tổng = 0 ⇒ KHÔNG hiện hộp, gọi thẳng BatchDeactivate.
   * Không đếm được (lỗi mạng / BE báo lỗi / phản hồi lạ) ⇒ không ghi (fail-closed; lỗi chưa ai báo thì toast).
   * Đổi khách sạn giữa chừng: phản hồi đếm về muộn bị bỏ (không mở M6; coi như không đếm được), đồng ý M6 / «thử lại» của lượt cũ không gửi gì. Nguồn đặt phòng KHÔNG có con chặn (đơn đặt phòng chỉ cần xác nhận, máy chủ không chặn) ⇒ KHÔNG khai `blockedBy` / `lineParams`.
   * Tác dụng phụ: POST /CountReferencesBatch (Index) rồi POST /BatchDeactivate (Edit); có thể mở hộp M6. Không có dòng chọn hoặc đang bận ⇒ không làm gì.
   */
  async bulkDeactivate() {
    const ids = this.selectedIds();
    if (!ids.length) return;
    const label = this.translate.instant('booking-status.bulkDeactivate');
    const turn = this.hotelTurn;
    await this.deactivate.run({
      ids,
      countApi: (rows) => this.service.countReferencesBatch(rows).pipe(takeWhile(() => turn === this.hotelTurn)),
      i18nPrefix: 'booking-status.confirm.deactivateBulk',
      lineParams: (row) => ({ code: row.code, name: row.name, n: row.count, open: openNote((k, p) => this.translate.instant(k, p), 'booking-status.confirm.openNote', row) }),
      proceed: (track) => {
        if (turn !== this.hotelTurn) return;   // đã đổi khách sạn trong lúc hộp M6 mở ⇒ không ghi, không đụng lưới mới
        this.runBulk(label, ids, (rows) => this.sameTurn(turn, () => track(this.service.batchDeactivate(rows))));   // Từ chối M6 / không đếm được ⇒ không ghi gì (R-01-04-22)
      },
    });
  }

  /** Id các dòng đang được chọn trong trang hiện tại (chọn dòng chỉ trong trang; lớp nền tự bỏ chọn khi tải lại). Trả về: mảng Id (rỗng khi chưa chọn). */
  private selectedIds(): number[] {
    return this.selection.selected.map((x: BookingStatusDTO) => x.id);
  }
}
