// night-audit-name.pipe.ts — đổi mã kỹ thuật sang tên đọc được trên các bảng của MOD-11 (module, kiểm, dòng vướng). Không thuần để đổi ngôn ngữ là đổi chữ.
import { Pipe, PipeTransform, inject } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { codeName, issueName } from './night-audit.util';

@Pipe({ name: 'naName', standalone: true, pure: false })
export class NightAuditNamePipe implements PipeTransform {
  private readonly translate = inject(TranslateService);

  /** `value` là một mã (kèm `kind`) hoặc một dòng vướng (lấy tên theo mã vướng rồi mã kiểm). */
  transform(value: string | { issueCode: string; checkCode: string } | null | undefined, kind: 'module' | 'checkName' = 'checkName'): string {
    const t = (key: string): string => this.translate.instant(key);
    return value && typeof value === 'object' ? issueName(t, value) : codeName(t, kind, value);
  }
}
