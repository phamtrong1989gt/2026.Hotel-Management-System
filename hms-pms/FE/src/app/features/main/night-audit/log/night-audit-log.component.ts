// log/night-audit-log.component.ts — F-11-04 M1 «Danh sách nhật ký đóng ngày» (screens.yaml NightAuditLogList, list chỉ đọc). HỘP `dialog-2xl` mở từ trang Ngày hệ thống và màn Đóng ngày (fe-patterns §B17 list-in-dialog; cùng controller NightAudit, quyền Index; xem một dòng quyền Detail).
// Hàng chip Loại (CountByAction — cùng lọc ngày, bỏ actionFilter) · lưới 8 cột hiện mặc định (UI-11-04-3) + 7 cột ẩn (bật trong cấu hình cột) · lọc ở tiêu đề cột: Ngày (từ–đến, một đầu được; khoá BE fromDate / toDate)
// và Loại (chọn một, khoá BE actionFilter — đồng bộ chip) · sắp mặc định Id giảm dần (máy chủ) · 50 / tối đa 100. Từ ngày > Đến ngày ⇒ KHÔNG gọi (R-11-04-9; ô khoảng của lõi không cho chọn,
// chỉ lọt qua URL ⇒ không vẽ chữ lỗi dưới ô lọc — kinds/list.md «Lỗi của ô lọc», UL34).
// KHÔNG Thêm / Sửa / Xoá / Xuất / Lịch sử (UI-11-04-4, 5). Bấm đúp / nút «Xem» ⇒ M2 (dialog-xl, nạp lại theo Id).

import { ChangeDetectionStrategy, Component, Inject, Injector, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import {
  BaseMainModuleComponent, TableColumnConfig, cellDate, cellDateTime, cellText, col, colAction, colStt, rowBtn,
} from '@ui/base/base-main-module.component';
import type { StatusOption } from '@ui/status-chips/status-chips.state';
import { formatMoneyVi } from '@core/utils/money.util';
import { NIGHT_AUDIT_ACTION, NightAuditLogDTO, NightAuditPopupData } from '../night-audit.model';
import { NightAuditService } from '../night-audit.service';
import { NIGHT_AUDIT_PAGE_MAX, NIGHT_AUDIT_PAGE_SIZE, failClosedRoleKeys, logActionView, logCountText, logRangeInvalid } from '../night-audit.util';
import { NightAuditLogDetailComponent } from './night-audit-log-detail.component';

@Component({
  selector: 'app-night-audit-log',
  templateUrl: './night-audit-log.component.html',
  imports: [SharedModule, GEmptyStateComponent],
  providers: [NightAuditService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class NightAuditLogComponent extends BaseMainModuleComponent<NightAuditLogDTO, NightAuditService> implements OnInit {
  override moduleName = 'NightAudit';
  override modulePrefix = 'night-audit';
  override tableColumnSettingKey = 'NightAuditLog';
  override pageSizeOptions = [NIGHT_AUDIT_PAGE_SIZE, NIGHT_AUDIT_PAGE_MAX];
  override isChangeUrl = false;              // không đọc / ghi URL của trang đứng sau hộp
  override isPathToParrams = false;
  override isAutoHeightTable = false;        // §B17 chế độ (B) cao cố định — bảng cuộn trong khung, không CSS riêng
  override heightTable = 360;

  /** Danh mục Loại (chip + ô lọc cột): 0 Đóng ngày · 1 Mở lại ngày · 2 Sửa ngày hệ thống. */
  actionOptions: StatusOption[] = [];
  /** Từ ngày > Đến ngày (chỉ lọt qua URL — ô khoảng của lõi không cho chọn) ⇒ không gọi máy chủ; không vẽ chữ lỗi dưới ô lọc (UL34). */
  rangeError = false;

  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('date', { width: '210px', cell: cellDate(), find: { type: 'daterange', param: 'fromDate' } }),
    col('actionText', {   // khoá cấu trúc `action` của lõi ⇒ cột dữ liệu đặt tên khác, đọc trường `action` (check-cells)
      field: 'action',
      width: '180px',
      sortable: false,
      find: { type: 'select', items: () => this.actionOptions, param: 'actionFilter', isNumber: true },
    }),
    col('userName', { width: '130px', sortable: false }),
    col('createdDate', { width: '140px', cell: cellDateTime() }),
    col('note', { width: '160px', sortable: false, cell: cellText() }),   // S9 (dev 2026-12-24): cắt «…» + chú giải khi rê chuột (g-cell tự gắn title), không bọc dòng làm hàng cao lên

    col('warningCount', { hidden: true, width: '90px', sortable: false }),
    col('highWarningCount', { width: '110px', sortable: false }),
    col('previousDate', { width: '140px', sortable: false, hidden: true, cell: cellDate() }),
    col('checkCount', { width: '100px', sortable: false, hidden: true }),
    col('sealTransactionCount', { width: '120px', sortable: false, hidden: true }),
    col('sealRevenue', { width: '150px', sortable: false, hidden: true }),
    col('sealPayment', { width: '150px', sortable: false, hidden: true }),
    col('sealCash', { width: '150px', sortable: false, hidden: true }),
    colAction(),
  ];

  /** Dựng hộp: gắn service, bật hàng chip Loại (khoá lọc actionFilter, chọn một; số đếm từ CountByAction). */
  constructor(
    injector: Injector,
    private readonly dialogRef: MatDialogRef<NightAuditLogComponent>,
    @Inject(MAT_DIALOG_DATA) public data: NightAuditPopupData,
  ) {
    super(injector, NightAuditService);
    this.initStatusChips({ param: 'actionFilter', multi: false }, () => this.actionOptions, (p) => this.service.countByAction(p));
  }

  /** Đóng hộp (nút «Đóng», nút × và Esc). */
  close(): void { this.dialogRef.close(); }

  /** Cỡ trang mặc định 50 (máy chủ kẹp tối đa 100). */
  protected override get defaultPageSize(): number { return NIGHT_AUDIT_PAGE_SIZE; }

  /** FAIL-CLOSED quyền (RD-75) cho Index · Detail · CloseDay · ReopenDay. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared);
  }

  /** Dựng danh mục Loại (đã dịch) rồi khởi tạo danh sách của lớp nền. */
  override ngOnInit() {
    this.actionOptions = [
      { id: NIGHT_AUDIT_ACTION.Close, name: this.translate.instant('night-audit.log.actionClose') },
      { id: NIGHT_AUDIT_ACTION.Reopen, name: this.translate.instant('night-audit.log.actionReopen') },
      { id: NIGHT_AUDIT_ACTION.SetDate, name: this.translate.instant('night-audit.log.actionSetDate') },
    ];
    super.ngOnInit();
  }

  /** Đường tải DUY NHẤT của lưới: Từ ngày > Đến ngày ⇒ KHÔNG gọi máy chủ (RANGE_INVALID); hợp lệ ⇒ tải như lớp nền. */
  override searchPage(): void {
    this.rangeError = logRangeInvalid(this.params['fromDate'], this.params['toDate']);
    if (this.rangeError) {
      this.loadingIndicator = false;
      this.cdr.markForCheck();
      return;
    }
    super.searchPage();
  }

  readonly runSearch = (): void => this.search();

  /** Ghi một đầu của ô lọc Ngày (`fromDate` / `toDate`, chuỗi yyyy-MM-dd; rỗng ⇒ bỏ khoá). */
  setDate(key: 'fromDate' | 'toDate', value: string | null): void {
    if (value) this.params[key] = value; else delete this.params[key];
  }

  /** Khoá tham số của ô lọc cột (ưu tiên `find.param`). */
  findKey(column: any): string { return column?.find?.param || this.getParamKey(column); }

  /** Ghi giá trị ô lọc cột vào tham số tìm kiếm. */
  setFindValue(column: any, value: unknown): void { this.params[this.findKey(column)] = value; }

  /** Nhãn xám (icon + chữ) của Loại một dòng — vẽ ở #cellTpl vì pill lõi không dịch khoá i18n (check-cells PILL-01). */
  actionView(row: NightAuditLogDTO): { key: string; icon: string } { return logActionView(row.action); }

  /** Ô số cảnh báo: dòng không có dữ liệu kiểm ⇒ «—» (UI-11-04-9). */
  countText(row: NightAuditLogDTO, n: number | null): string { return logCountText(row, n); }

  /** Tiền niêm phong đúng dấu lưu, không tô đỏ số âm (UI-11-04-8); trống ⇒ «—». */
  money(value: number | null | undefined): string { return value === null || value === undefined ? '—' : formatMoneyVi(value, { maxDecimals: 2 }); }

  /** Nút đầu hộp: chỉ Trợ giúp (chỉ đọc; KHÔNG Thêm / Xuất / Lịch sử). */
  get pageActions() {
    return [this.baseHelpAction];
  }

  /** Hành động dòng: «Xem» (quyền Detail). */
  get rowActions() {
    return [
      rowBtn('visibility', (el: NightAuditLogDTO) => this.openDetail(el), {
        label: this.translate.instant('night-audit.log.view'), tooltip: this.translate.instant('night-audit.log.view'), role: this.roleKey.Detail, out: true,
      }),
    ];
  }

  /** Mở M2 «Hộp xem một dòng» (`dialog-xl`, chỉ đọc; hộp nạp lại theo Id). */
  openDetail(row: NightAuditLogDTO | null): void {
    if (!row || !this.hasRole(this.roleKey.Detail)) return;
    this.dialog.open(NightAuditLogDetailComponent, {
      data: { dto: null, id: row.id, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey }, autoFocus: false, panelClass: ['dialog-xl'],
    });
  }
}
