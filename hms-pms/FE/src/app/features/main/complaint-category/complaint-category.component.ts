// complaint-category.component.ts — M1 «Danh sách loại khiếu nại» (screens.yaml ComplaintCategoryList, type: list) — gen bởi fe-developer từ biến thể list-chips (cột trạng thái BOOL ⇒ hàng chip bản BOOL, OUTPUT RULE 18) + biến thể [B] có bulk.
// Cùng khuôn BookingStatus (#3): Xuất Excel + Nhập Excel + ô chọn dòng (colSelect, đầu tiên) + menu hàng loạt (listStandard KHÔNG exclude; bulkActions: [export, custom, delete]; R-01-06-16…20). KHÁC #3: danh mục KHÔNG có dữ liệu khởi tạo ⇒ trạng thái rỗng có thêm dòng nhắc (BR-M01-041).
// Menu "Hành động (N)": Xuất đã chọn · Đặt Sử dụng · Đặt Ngừng sử dụng (M6 khi còn tham chiếu) · Xoá hàng loạt (đặt CUỐI). KHÔNG nút xoá ở dòng (batch_gate: bulkActions có delete ⇒ rowActions chỉ [edit]; xoá MỘT bản ghi = nút Xóa ở footer hộp Sửa M2).
// Tìm ở TIÊU ĐỀ CỘT Mã / Tên / Trạng thái, không ô tìm nhanh riêng (UI-01-06-1, luật L4).

import { Component, Injector, ChangeDetectionStrategy } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state — import riêng (thiếu ⇒ ngc NG8001, tsc KHÔNG bắt)
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colSelect, colStt, colAction,
  addBtn, exportBtn, importBtn, editRow, bulkBtn, deleteBulk, exportSelectedBulk,
  cellName, cellText, cellStatus, cellCreatedDate, cellUpdatedDate, findText, findBool,
} from '@ui/base/base-main-module.component';
import { createBusyGuard } from '@ui/dialogs/count-confirm/count-confirm';
import { createCountConfirm, trackBusy } from '@ui/dialogs/count-confirm/count-confirm.factory';
import { StatusOption } from '@ui/status-chips';
import { COMPLAINT_CATEGORY_PAGE_SIZE, ComplaintCategoryDTO } from './complaint-category.model';
import { ComplaintCategoryService } from './complaint-category.service';
import { ComplaintCategoryEditComponent } from './edit/complaint-category-edit.component';

@Component({
  selector: 'app-complaint-category',
  templateUrl: './complaint-category.component.html',
  imports: [SharedModule, GEmptyStateComponent],   // `g-status-chips` ĐÃ nằm trong SharedModule
  providers: [ComplaintCategoryService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ComplaintCategoryComponent extends BaseMainModuleComponent<ComplaintCategoryDTO, ComplaintCategoryService> {
  override moduleName = 'ComplaintCategory';             // = id adm.RoleController đăng ký ở SSO (script sso-062) — quyền + «Lịch sử»
  override tableColumnSettingKey = this.moduleName;  // khoá lưu cấu hình cột
  override modulePrefix = 'complaint-category';      // kebab = khoá i18n gốc = tên thư mục

  // Cột theo screens.yaml ComplaintCategoryList.columns (thứ tự + độ rộng): ô chọn dòng (đầu tiên, do bulkActions không rỗng) · STT · Mã (sticky, đậm) · Tên (nhấn) · Trạng thái (cờ bật/tắt + ô lọc Có/Không) · Ngày tạo · Ngày sửa.
  override columnConfigs: TableColumnConfig[] = [
    colSelect(),
    colStt(),
    // Cột Mã (kinds/list.md L8 / UL19): Mã NHẬP TAY chỉ có giới hạn kỹ thuật ≤ 50, dev CHƯA chốt độ dài thực tế N ⇒ KHÔNG khai CODE-LEN thấp để qua máy canh: dùng mặc định «chưa biết độ dài» = 190px (cùng GuestClass / MeasureUnit / BookingStatus);
    // dev chốt N ⇒ khai `codeLength: N` (bảng tự tính N × 9 + 20) và bỏ `width`.
    col('code', { width: '190px', sticky: true, cell: cellName(), find: findText() }),
    col('name', { cell: cellText('strong'), find: findText() }),   // emphasis [code, name] (ui.emphasis) ⇒ chữ nhấn ở cả Tên
    col('status', { width: '150px', cell: cellStatus('active'), find: findBool() }),
    col('createdDate', { width: '150px', cell: cellCreatedDate() }),
    col('updatedDate', { width: '150px', cell: cellUpdatedDate() }),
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
    super(injector, ComplaintCategoryService);
    this.initStatusChips({ param: 'status', boolParam: true, multi: false }, () => this.flagOptions(), (p) => this.service.count(p));
  }

  /** Dựng danh mục chip TĨNH của cột bool: id SỐ 1 = Sử dụng, 0 = Không sử dụng (khớp dây `Count`), nhãn từ khoá chung `statusChips.flagOn` / `flagOff` của platform. Trả về hai mục theo thứ tự «Sử dụng» rồi «Không sử dụng». */
  private flagOptions(): StatusOption[] {
    return [{ id: 1, name: this.translate.instant('statusChips.flagOn') }, { id: 0, name: this.translate.instant('statusChips.flagOff') }];
  }

  /**
   * Cỡ trang MẶC ĐỊNH của màn = 50 (R-01-06-15; spec `model.yaml` root.listStandard.pageSize.default): ghi đè accessor của lớp nền (`BaseMainModuleComponent.defaultPageSize`, platform ui/base 1.12.0) —
   * dùng cho `params` lúc dựng, «Xóa bộ lọc» và paginator. BE kẹp tối đa 100 (`NormalizePageSize`).
   */
  protected override get defaultPageSize(): number { return COMPLAINT_CATEGORY_PAGE_SIZE; }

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
      editRow((el: ComplaintCategoryDTO) => this.openEditDialogLocal(el), this.roleKey.Edit),
      this.historyRowAction,
    ];
  }

  // Menu "Hành động (N)" (screens.yaml bulkActions: [export, custom, delete]): quyền theo hành động đơn (Xuất = Export · Đặt Sử dụng / Ngừng sử dụng = Edit · Xoá = Delete; R-01-06-20); mục phá huỷ đặt CUỐI.
  // Nhãn đọc từ i18n của module (lõi chỉ gắn nhãn cố định «Xóa» / «Xuất đã chọn»).
  get bulkActions() {
    return [
      exportSelectedBulk(() => this.exportSelected(), this.roleKey.Export),
      bulkBtn('toggle_on', this.translate.instant('complaint-category.bulkActivate'), () => this.bulkActivate(), { role: this.roleKey.Edit }),
      bulkBtn('toggle_off', this.translate.instant('complaint-category.bulkDeactivate'), () => this.bulkDeactivate(), { role: this.roleKey.Edit }),
      { ...deleteBulk(() => this.bulkDelete(), this.roleKey.Delete), label: this.translate.instant('complaint-category.bulkDelete') },
    ];
  }

  /** Tên hiển thị của một dòng trong hộp xác nhận xoá hàng loạt và bảng kết quả từng dòng (BulkResultDialog): «Mã – Tên». Tham số: `item` dòng đã chọn. */
  protected override bulkItemName(item: any): string {
    return item?.code && item?.name ? `${item.code} – ${item.name}` : (item?.name ?? item?.code ?? item?.id);
  }

  /** Mở hộp Thêm / Sửa loại khiếu nại (M2, `dialog-md`): `data` null ⇒ Thêm mới; có dòng ⇒ Sửa (hộp tự nạp lại bản ghi mới nhất bằng GetById). Đóng xong lớp nền tải lại lưới và đếm lại chip. */
  openEditDialogLocal(data: ComplaintCategoryDTO | null) {
    super.openEditDialog(ComplaintCategoryEditComponent, data, 'dialog-md');
  }

  // ── HÀNG LOẠT (R-01-06-18…20) ───────────────────────────────────────────────

  /**
   * Đặt Sử dụng hàng loạt (R-01-06-20): KHÔNG cần xác nhận ⇒ gọi thẳng BatchActivate cho các dòng đã chọn qua `runBulk` của lớp nền (toàn OK ⇒ toast; có lỗi từng dòng ⇒ BulkResultDialog + «thử lại»; xong bỏ chọn + tải lại lưới + đếm lại chip).
   * Tác dụng phụ: POST /BatchActivate (quyền Edit). Không có dòng chọn ⇒ không làm gì.
   */
  bulkActivate() {
    const ids = this.selectedIds();
    if (!ids.length) return;
    this.runBulk(this.translate.instant('complaint-category.bulkActivate'), ids, (rows) => this.service.batchActivate(rows));
  }

  /** Cờ bận của «Đặt Ngừng sử dụng» (lõi `createBusyGuard`): chặn bấm lần hai khi CountReferencesBatch / hộp M6 / BatchDeactivate chưa xong (tránh mở hai hộp hoặc gọi BatchDeactivate hai lần). */
  private readonly busy = createBusyGuard();

  /** Bộ «đếm trước rồi xác nhận» dùng chung của lõi (recipe fe-patterns §B24): dựng ở khởi tạo trường (trong ngữ cảnh inject) để lấy MatDialog · RESPONSE_ADAPTER · GSnackbarService · TranslateService. */
  private readonly refConfirm = createCountConfirm();

  /**
   * Đặt Ngừng sử dụng hàng loạt (R-01-06-20, R-01-06-8): `refConfirm.bulk` gọi CountReferencesBatch cho các dòng đã chọn; tổng > 0 ⇒ MỘT hộp xác nhận chung M6 nêu TỔNG số bản ghi đang tham chiếu + số của TỪNG dòng
   * (khoá i18n `complaint-category.confirm.deactivateBulk.*`), Xác nhận ⇒ BatchDeactivate cho mọi dòng đã chọn, Từ chối ⇒ không ghi gì; tổng = 0 ⇒ KHÔNG hiện hộp, gọi thẳng BatchDeactivate. Không đếm được
   * (lỗi mạng / BE báo lỗi / phản hồi không phải mảng) ⇒ không ghi (fail-closed; phong bì lỗi được toast). Tác dụng phụ: POST /CountReferencesBatch (Index) rồi POST /BatchDeactivate (Edit); có thể mở hộp M6.
   * Cờ bận giữ suốt đếm + hộp + lúc BatchDeactivate đang bay (`trackBusy`).
   */
  async bulkDeactivate() {
    const ids = this.selectedIds();
    if (!ids.length) return;
    const label = this.translate.instant('complaint-category.bulkDeactivate');
    await this.busy.run(async () => {
      const outcome = await this.refConfirm.bulk({ ids, countApi: (rows) => this.service.countReferencesBatch(rows), i18nPrefix: 'complaint-category.confirm.deactivateBulk' });
      if (outcome === 'proceed') this.runBulk(label, ids, (rows) => trackBusy(this.busy, this.service.batchDeactivate(rows)));   // Từ chối M6 / không đếm được ⇒ không ghi gì (R-01-06-20)
    });
  }

  /** Id các dòng đang được chọn trong trang hiện tại (chọn dòng chỉ trong trang; lớp nền tự bỏ chọn khi tải lại). Trả về: mảng Id (rỗng khi chưa chọn). */
  private selectedIds(): number[] {
    return this.selection.selected.map((x: ComplaintCategoryDTO) => x.id);
  }
}
