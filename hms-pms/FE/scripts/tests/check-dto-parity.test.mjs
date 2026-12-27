// Test của gate `check-dto-parity.mjs` (đề bài đợt A, K3-7): đọc C# / TypeScript trên mã giả, gồm các ca PHÁ (trường máy chủ không gửi phải đỏ).
import assert from 'node:assert/strict';
import { test } from 'node:test';
import { camel, compare } from '../check-dto-parity.mjs';

const ts = (text) => [{ path: 'a.model.ts', text }];
const cs = (text) => [{ path: 'A.cs', text }];
const fields = (result) => result.violations.map((v) => v.split(' ')[1]);

test('ca phá: trường giao diện mà lớp C# không có ⇒ đỏ, nêu đúng tên; trường có thì xanh', () => {
  const appCs = cs(`public class RowDTO { public int Id { get; set; } public DateTime CreatedDate { get; set; } }`);
  const bad = compare({ tsFiles: ts(`export interface RowDTO { id: number; createdDate: string; businessDate?: string | null; }`), appCs });
  assert.deepEqual(fields(bad), ['RowDTO.businessDate']);
  const good = compare({ tsFiles: ts(`export interface RowDTO { id: number; createdDate: string; }`), appCs });
  assert.deepEqual(good.violations, []);
  assert.equal(good.matched, 1);
});

test('gộp partial, kế thừa (cả lớp lõi), tham số vị trí của record, đổi tên JSON', () => {
  const result = compare({
    tsFiles: ts(`export interface PageCommand { pageIndex: number; keyword: string; extra: string; }
      export interface LineDTO { id: number; name: string; vat_no: string; isOk: boolean; }`),
    appCs: cs(`public partial class PageCommand : BasePaged, IValidatableObject { public string? Keyword { get; set; } }
      public partial class PageCommand { public string Extra => "{x}"; }
      public sealed record LineDTO(int Id, [property: JsonProperty("vat_no")] string VatNo)
      { public string Name { get; init; } = ""; public bool IsOk => Id > 0; }`),
    coreCs: cs(`public class BasePaged { public int PageIndex { get; set; } }`),
  });
  assert.deepEqual(result.violations, []);
  assert.equal(result.matched, 2);
});

test('ca phá: chú thích, JsonIgnore, thuộc tính của lớp lồng, private, static, phương thức KHÔNG tính là trường được gửi', () => {
  const result = compare({
    tsFiles: ts(`export interface XDTO { commented: number; ignored: number; inner: number; hidden: number; shared: number; call: number; }`),
    appCs: cs(`public class XDTO {
      // public int Commented { get; set; }
      /* public int Commented { get; set; } */
      [JsonIgnore] public int Ignored { get; set; }
      public class Nested { public int Inner { get; set; } }
      private int Hidden { get; set; }
      public static int Shared { get; set; }
      public int Call() { return 1; }
    }`),
  });
  assert.deepEqual(fields(result).sort(), ['XDTO.call', 'XDTO.commented', 'XDTO.hidden', 'XDTO.ignored', 'XDTO.inner', 'XDTO.shared']);
});

test('interface không có lớp cùng tên ⇒ liệt kê, không đỏ; trường thừa hưởng từ nó vẫn được so ở interface con', () => {
  const result = compare({
    tsFiles: ts(`export interface OnlyUiDTO { a: number; local: string; }
      export interface YDTO extends Omit<OnlyUiDTO, 'local'> { b: number; }`),
    appCs: cs(`public class YDTO { public int B { get; set; } }`),
  });
  assert.deepEqual(result.unmatched.map((u) => u.name), ['OnlyUiDTO']);
  assert.deepEqual(fields(result), ['YDTO.a']);
});

test('miễn theo từng trường; dòng miễn thừa ⇒ đỏ', () => {
  const input = { tsFiles: ts(`export interface ZDTO { a: number; ui: number; }`), appCs: cs(`public class ZDTO { public int A { get; set; } }`) };
  assert.deepEqual(compare({ ...input, exempt: { 'ZDTO.ui': 'giao diện tự gắn' } }).violations, []);
  const stale = compare({ ...input, exempt: { 'ZDTO.ui': 'giao diện tự gắn', 'ZDTO.a': 'thừa' } });
  assert.equal(stale.violations.length, 1);
  assert.match(stale.violations[0], /^DP-02 .*ZDTO\.a/);
});

test('camelCase theo bộ tuần tự JSON', () => {
  assert.deepEqual(['Id', 'ID', 'URLValue', 'IsMine'].map(camel), ['id', 'id', 'urlValue', 'isMine']);
});

test('ca phá: JsonIgnore đứng sau thuộc tính khác trong cùng khối vẫn là KHÔNG gửi; có Condition khác Always thì vẫn gửi', () => {
  const result = compare({
    tsFiles: ts(`export interface JDTO { second: number; whenNull: number; always: number; }`),
    appCs: cs(`public class JDTO {
      [Required, JsonIgnore] public int Second { get; set; }
      [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int WhenNull { get; set; }
      [JsonIgnore(Condition = JsonIgnoreCondition.Always)] public int Always { get; set; }
    }`),
  });
  assert.deepEqual(fields(result).sort(), ['JDTO.always', 'JDTO.second']);
});

test('ca phá: [property: JsonIgnore] trên tham số record là KHÔNG gửi', () => {
  const result = compare({
    tsFiles: ts(`export interface KDTO { id: number; secret: string; }`),
    appCs: cs(`public sealed record KDTO(int Id, [property: JsonIgnore] string Secret);`),
  });
  assert.deepEqual(fields(result), ['KDTO.secret']);
});

test('hậu tố Query / Input cũng được so; danh sách không ghép được bị khoá hai chiều', () => {
  const input = {
    tsFiles: ts(`export interface AQuery { page: number; gone: string; }
      export interface BInput { x: number; }
      export interface NewDTO { y: number; }`),
    appCs: cs(`public class AQuery { public int Page { get; set; } }`),
  };
  const locked = compare({ ...input, knownUnmatched: ['BInput', 'AQuery'] });
  assert.deepEqual(locked.violations.map((v) => v.split(' ')[0]), ['DP-01', 'DP-03', 'DP-04']);
  assert.match(locked.violations[1], /NewDTO/);
  assert.match(locked.violations[2], /AQuery/);
});
