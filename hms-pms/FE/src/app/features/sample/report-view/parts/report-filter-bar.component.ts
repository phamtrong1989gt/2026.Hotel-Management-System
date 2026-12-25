// report-filter-bar.component.ts — khối HIỂN THỊ: hàng điều kiện sinh từ tham số + «Xem» / «Đặt lại». Enter trong ô = Xem.
import { ChangeDetectionStrategy, Component, ElementRef, inject, input, output } from '@angular/core';
import { FormGroup } from '@angular/forms';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { SharedModule } from '@ui/shared.module';
import { ReportParamFieldsComponent } from './report-param-fields.component';
import type { ReportParam } from './report.model';

@Component({
  selector: 'app-report-filter-bar',
  standalone: true,
  imports: [SharedModule, ReportParamFieldsComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './report-filter-bar.component.html',
  styleUrl: './report-filter-bar.component.scss',
})
export class ReportFilterBarComponent {
  private readonly element = inject<ElementRef<HTMLElement>>(ElementRef);

  readonly params = input.required<readonly ReportParam[]>();
  readonly form = input.required<FormGroup>();
  readonly running = input(false);

  readonly run = output<void>();
  readonly reset = output<void>();

  submit(): void {
    const form = this.form();
    if (form.invalid) {
      form.markAllAsTouched();
      void focusFirstInvalid(this.element.nativeElement);
      return;
    }
    this.run.emit();
  }
}
