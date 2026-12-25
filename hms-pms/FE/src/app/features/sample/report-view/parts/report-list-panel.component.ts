// report-list-panel.component.ts — khối HIỂN THỊ: cây loại → báo cáo (ct-tree-view của lõi), ô tìm (không dấu), mục đang chọn. Quyền / «Ngừng dùng» đã lọc ở nguồn.
import { afterRenderEffect, ChangeDetectionStrategy, Component, computed, inject, input, output, signal, untracked, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { UI_STATES } from '@ui/states';
import { CtTreeViewComponent } from '@ui/forms/ct-tree-view/ct-tree-view.component';
import type { ITreeViewItem } from '@ui/forms/ct-tree-view/interfaces/ITreeViewItem';
import type { ReportCategory, ReportItem } from './report.model';

const fold = (text: string): string => text.normalize('NFD').replace(/\p{M}/gu, '').replace(/đ/gi, 'd').toLowerCase();

/** Nút loại không có `code`: bấm vào chỉ mở / gập. */
interface ReportNode {
  code: string | null;
}

@Component({
  selector: 'app-report-list-panel',
  standalone: true,
  imports: [SharedModule, ...UI_STATES, CtTreeViewComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './report-list-panel.component.html',
  styleUrl: './report-list-panel.component.scss',
  host: { class: 'g-card g-split__aside', role: 'navigation' },
})
export class ReportListPanelComponent {
  readonly categories = input.required<readonly ReportCategory[]>();
  readonly reports = input.required<readonly ReportItem[]>();
  readonly selected = input<string | null>(null);
  readonly loading = input(false);

  readonly pick = output<string>();

  readonly keyword = signal('');

  private readonly tree = viewChild<CtTreeViewComponent<ReportNode>>(CtTreeViewComponent);
  private readonly translate = inject(TranslateService);
  private readonly language = toSignal(this.translate.onLangChange);

  readonly activeId = computed(() => (this.selected() ? `r:${this.selected()}` : null));

  readonly groups = computed(() => {
    const term = fold(this.keyword().trim());
    const hits = this.reports().filter((r) => !term || [r.name, r.code].some((text) => fold(text).includes(term)));
    return [...this.categories()]
      .sort((a, b) => a.order - b.order)
      .map((category) => ({ category, items: hits.filter((r) => r.categoryId === category.id).sort((a, b) => a.order - b.order) }))
      .filter((group) => group.items.length > 0);
  });

  constructor() {
    afterRenderEffect(() => {
      const tree = this.tree();
      const groups = this.groups();
      const searching = this.keyword().trim() !== '';
      this.language();
      if (!tree) return;
      // Đang tìm thì mở hết; không tìm thì giữ nguyên loại người dùng đã gập.
      untracked(() => tree.setData(this.toNodes(groups), { openNew: true, keepState: !searching }));
    });
  }

  onSelected(node: ITreeViewItem<ReportNode>): void {
    if (node.tag?.code) {
      this.pick.emit(node.tag.code);
      return;
    }
    const control = this.tree()?.treeControl;
    const category = control?.dataNodes.find((n) => n.item.id === node.id);
    if (category) control?.toggle(category);
  }

  private toNodes(groups: ReturnType<ReportListPanelComponent['groups']>): ITreeViewItem<ReportNode>[] {
    const copy = this.translate.instant('report-view.source.copy') as string;
    return groups.flatMap(({ category, items }) => [
      { id: `c:${category.id}`, parentId: '#', name: category.name, icon: 'folder', hint: String(items.length), tag: { code: null } },
      ...items.map((report) => ({
        id: `r:${report.code}`,
        parentId: `c:${category.id}`,
        name: report.name,
        icon: report.source === 'copy' ? 'file_copy' : 'description',
        tooltip: report.source === 'copy' ? copy : '',
        tag: { code: report.code },
      })),
    ]);
  }
}
