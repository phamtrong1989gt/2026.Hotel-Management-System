// parts/folio-sample-bar.component.ts — THANH DEV MỎNG của bản mẫu: nhãn «Bản mẫu» + chọn khung nhìn + chọn ca + «Đặt lại ca» + «Ghi chú ca» (đóng sẵn). CHỈ bản mẫu có thanh này (xoá khi dev «chốt UI»).
// Không khung giả, không ô mô phỏng: màn / hộp phía trên là màn thật vẽ lại. Nằm TRONG từng hộp vì hộp toàn màn hình phủ kín trang.
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import { SAMPLE_LAYOUTS, SAMPLE_PAGES, SAMPLE_TYPES, SAMPLE_VIEWS, statesOf } from '../folio-sample.nav';
import type { SampleNav, SampleView } from '../folio-sample.nav';

@Component({
  selector: 'app-folio-sample-bar',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './folio-sample-bar.component.html',
  styleUrl: './folio-sample-bar.component.scss',
})
export class FolioSampleBarComponent {
  readonly nav = input.required<SampleNav>();
  readonly views = SAMPLE_VIEWS;
  readonly layouts = SAMPLE_LAYOUTS;
  readonly pageModes = SAMPLE_PAGES;
  /** Bộ loại dịch vụ trên thanh nút ghi (v2.8): 4 loại như CSDL dev · nhiều loại. */
  readonly typeSets = SAMPLE_TYPES;

  /** Các ca của khung nhìn đang xem. */
  get states(): readonly string[] { return statesOf(this.nav().view); }

  /** Ca đầu của một khung nhìn (chọn khung nhìn mở ca này). */
  first(view: SampleView): string { return statesOf(view)[0]; }
}
