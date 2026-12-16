// parts/ops-dash-attention.component.ts — KHỐI «Cần chú ý» (TẠI THỜI ĐIỂM XEM): danh sách việc cần quản lý biết / xử lý hôm nay (doc-v3 `lists/lists-meta-list` --wrap + mức, `screens/screens-workspace`).
// VÒNG 4 (dev 2026-12-16, S6): làm lại theo nghiệp vụ lưu trú — THỨ TỰ theo độ gấp: việc phải xử lý TRONG NGÀY (đặt vượt đêm mai · đơn đến chưa xếp phòng · quá hạn trả phòng · cần dọn gấp · đóng ngày chậm / bị ca chặn ·
// ca · giữ chỗ quá hạn · chưa ghi tiền phòng) → tuân thủ (khai báo lưu trú) → kho → khiếu nại. MÀU THEO NGHĨA: ĐỎ = chặn / quá hạn trong ngày · CAM = cần xử lý (kể cả tồn đọng mãn tính) · XÁM = thông tin; icon + chữ cho người không phân biệt màu.
// Chỉ hiện hàng CÓ việc; phần còn lại gom một dòng «Không có việc ở: …». «Đi tới» dẫn sang màn đích thật (Sơ đồ phòng · Đóng ngày · Ca · Giữ chỗ · Folio · Khai báo · Kho · Khiếu nại) CHỈ khi vai trò mở được.
// Không còn việc: tích xanh «Không có việc cần xử lý» CHỈ khi khách sạn đã có số liệu; khách sạn mới ⇒ trạng thái trống trung tính «Chưa có số liệu». Nguồn thiếu quyền ⇒ máy chủ bỏ hẳn, hàng không hiện.
// GÓI A (chưa có bộ đếm của Gói B): chỉ kiểm khai báo quá hạn · đặt vượt đêm mai · tiền phòng (tiền phòng CHỈ khi Ngày xem = ngày hệ thống và đã cấu hình ROOM_DAY — thẻ gắn «Hiện tại») ⇒ KHÔNG tích xanh «Không có việc cần xử lý», KHÔNG kể nhóm chưa kiểm; sạch thì nói đúng phạm vi «Không có: …».
// Khối nằm ở RAY PHẢI, cao tối đa = khu trái; danh sách dài thì CUỘN TRONG KHUNG (`scroll`) — thanh tiêu đề và dòng «Không có việc ở: …» đứng yên; ít việc thì thẻ ngắn lại theo nội dung.
// VÒNG 5 (dev 2026-12-16): «N ca đang mở» chỉ là THÔNG TIN (ca mở trong ngày là bình thường; lý do ca mở chặn Đóng ngày đã nằm ở chi tiết hàng «Đóng ngày chậm … còn N ca mở nên chưa đóng được») ⇒ KHÔNG nút «Đi tới» ở MỌI ca,
// biểu tượng trung tính (không tô mức), chữ thường, đứng SAU các hàng việc (trước «Không có việc ở: …»); và không ngăn tích xanh «Không có việc cần xử lý». Các hàng việc thật giữ «Đi tới».
import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import type { AttentionGoto, AttentionResult, AttentionSummary, DashPermissions, DashPhase, OperationsReportDashboardDTO, OverviewAttentionDTO } from './operations-dashboard.model';
import { attentionSummary, buildAttention } from './operations-dashboard.util';
import { OpsDashCardComponent } from './ops-dash-card.component';
import { injectDashFmt } from './ops-dash-fmt';

@Component({
  selector: 'ops-dash-attention',
  standalone: true,
  imports: [SharedModule, OpsDashCardComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: [':host { display: contents; }'],
  template: `
    <ops-dash-card title="operations-report.dashboard.attention.title" icon="notification_important" basis="operations-report.dashboard.basis.current" [phase]="phase()"
      [empty]="phase() === 'ready' && summary().noData" emptyIcon="hourglass_empty" emptyKey="operations-report.dashboard.attention.noData" [skeletonRows]="6" [scroll]="true" (retry)="retry.emit()">
      <!-- Vòng 5: tích xanh «Không có việc cần xử lý» đứng TRƯỚC danh sách — khi chỉ còn dòng CHỈ THÔNG TIN (vd «2 ca đang mở») thì đó là câu trả lời đầu tiên, dòng thông tin theo sau. -->
      @if (phase() === 'ready' && summary().allClear) {
        <p class="g-cluster g-text--success g-m-0"><mat-icon class="g-icon-baseline">check_circle</mat-icon>{{ 'operations-report.dashboard.attention.none' | translate }}</p>
      }
      <!-- Mới kiểm một phần nguồn (Gói A) và không có việc ở phần đã kiểm: nói ĐÚNG phạm vi, không tích xanh, không câu «hết việc». -->
      @if (phase() === 'ready' && summary().partial && !result().items.length && clearText()) {
        <p class="g-cluster g-text--muted g-m-0"><mat-icon class="g-icon-baseline">info</mat-icon>{{ clearText() }}</p>
      }
      @if (phase() === 'ready' && result().items.length) {
        <div class="g-meta-list g-meta-list--wrap" role="list">
          @for (it of result().items; track it.key) {
            <!-- Dòng CHỈ THÔNG TIN (infoOnly): không tô mức (biểu tượng trung tính của lõi), chữ thường, KHÔNG «Đi tới». -->
            <div class="g-meta-list__row" role="listitem" [ngClass]="it.infoOnly ? null : 'g-meta-list__row--' + (it.failed ? 'warn' : it.level)">
              <mat-icon [matTooltip]="('operations-report.dashboard.attention.level.' + (it.failed ? 'warn' : it.level)) | translate">{{ it.failed ? 'sync_problem' : it.icon }}</mat-icon>
              <span class="g-flex-1 g-stack g-stack--xs">
                <span class="g-sr-only">{{ ('operations-report.dashboard.attention.level.' + (it.failed ? 'warn' : it.level)) | translate }}:</span>
                @if (it.failed) {
                  <span class="g-meta-list__value">{{ 'operations-report.dashboard.attention.failed' | translate: { name: ('operations-report.dashboard.attention.group.' + it.key | translate) } }}</span>
                } @else {
                  <span class="g-meta-list__value" [class.g-text--strong]="!it.infoOnly">{{ it.textKey | translate: it.params }}</span>
                  @if (it.detailKey) { <span class="g-text--xs g-text--muted">{{ it.detailKey | translate: it.detailParams }}</span> }
                }
              </span>
              @if (it.failed) {
                <g-button size="sm" type="text" icon="refresh" iconOnly [ariaLabel]="'operations-report.retry' | translate" [attr.title]="'operations-report.retry' | translate" (click)="retry.emit()" />
              } @else if (it.goto && !it.infoOnly) {
                <g-button size="sm" type="text" (click)="goto.emit(it.goto)">{{ 'operations-report.dashboard.attention.goto' | translate }}</g-button>
              }
            </div>
          }
        </div>
      }
      @if (phase() === 'ready' && result().items.length && !summary().allClear && clearText()) {
        <p card-footer class="g-text--xs g-text--muted g-m-0 g-cluster"><mat-icon class="g-icon-baseline">{{ summary().partial ? 'info' : 'check_circle' }}</mat-icon>{{ clearText() }}</p>
      }
    </ops-dash-card>
  `,
})
export class OpsDashAttentionComponent {
  /** GetDashboard — khai báo quá hạn + đặt vượt đêm mai + chưa ghi tiền phòng. */
  readonly dashboard = input<OperationsReportDashboardDTO | null>(null);
  readonly dashboardFailed = input(false);
  /** Bộ đếm «cần chú ý» của Gói B (thiếu thuộc tính = thiếu quyền nguồn đó); null = chưa có ⇒ mới kiểm một phần. */
  readonly attention = input<OverviewAttentionDTO | null>(null);
  readonly can = input.required<DashPermissions>();
  readonly phase = input<DashPhase>('ready');
  /** Ngày hệ thống D. */
  readonly systemDate = input<string | null>(null);
  /** Vai trò CÓ quyền Doanh thu (D3). */
  readonly showMoney = input(true);
  /** Khách sạn đã có số liệu (false ⇒ không tích xanh khi trống). */
  readonly hasData = input(true);
  readonly goto = output<AttentionGoto>();
  readonly retry = output<void>();

  private readonly fmt = injectDashFmt();
  private readonly translate = inject(TranslateService);

  protected readonly result = computed<AttentionResult>(() => buildAttention({
    dashboard: this.dashboard(), dashboardFailed: this.dashboardFailed(), attention: this.attention(), can: this.can(), fmt: this.fmt(), systemDate: this.systemDate(), showMoney: this.showMoney(),
  }));

  /** Tích xanh / khách sạn mới / mới kiểm một phần (luật ở `attentionSummary`). */
  protected readonly summary = computed<AttentionSummary>(() => attentionSummary(this.result(), this.attention() !== null, this.hasData()));

  /** Nhóm đã kiểm mà không có việc — đủ nguồn: «Không có việc ở: …»; mới kiểm một phần: «Không có: khai báo quá hạn · …»; rỗng khi mọi nhóm đã kiểm đều có việc. */
  protected readonly clearText = computed(() => {
    this.fmt();
    const partial = this.summary().partial;
    const groups = this.result().clear.map((k) => this.translate.instant(`operations-report.dashboard.attention.${partial ? 'scope' : 'group'}.${k}`));
    return groups.length ? this.translate.instant(`operations-report.dashboard.attention.${partial ? 'scopeClear' : 'clear'}`, { list: groups.join(' · ') }) : '';
  });
}
