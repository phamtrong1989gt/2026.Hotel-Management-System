// night-audit-count.pipe.ts — số đếm (số vướng, số kiểm, số ngày) viết kiểu Việt «1.234» trong câu báo của MOD-11 (dev 2026-12-24 S2); dùng bộ định dạng có sẵn của lõi, không tự viết.
import { Pipe, PipeTransform } from '@angular/core';
import { formatNumberCell } from '@core/utils/number-format.util';

@Pipe({ name: 'naCount', standalone: true })
export class NightAuditCountPipe implements PipeTransform {
  /** Số nguyên viết kiểu Việt; thiếu / không phải số ⇒ «0». */
  transform(value: number | null | undefined): string {
    return formatNumberCell(value ?? 0, 'vi', { decimals: 0 }) ?? '0';
  }
}
