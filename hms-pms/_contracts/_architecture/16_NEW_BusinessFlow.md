# 16 — Lưu đồ quy trình nghiệp vụ và danh sách key — Property Management System

> Dựng ngày 2026-11-20 bởi `/arch-init` từ khuôn — **CHƯA ĐIỀN**. Còn dấu ⟦…⟧ thì `node scripts/features/check-flow-keys.mjs --app <Mã>` (chạy ở thư mục DỰ ÁN, không phải ở repo phần mềm — xem [README](README.md)) báo đúng MỘT lỗi "khuôn chưa điền"; điền hết rồi nó mới kiểm thật (lưu đồ ↔ bảng key ↔ `features/` ↔ mã).
> Luật: [`_session/rules.md` mục E](_session/rules.md). Công cụ đọc cấu hình ở khối `"flow"` của [`sql-table/_config.json`](sql-table/_config.json) (tác nhân, mã trạng thái, enum nhật ký, thư mục mã) — **điền khối đó cùng lúc với tệp này**.
> Tên tệp mặc định `16_NEW_BusinessFlow.md`; đổi số / tên thì sửa `flow.file` trong `_config.json`.
>
> Tệp này là **nguồn duy nhất của LUỒNG và của DANH SÁCH KEY**: tên key, tác nhân, từ → sang, chức năng, quyền. Số key đếm từ [§3](#3-bảng-key); tài liệu thiết kế khác (yêu cầu, đặc tả API) chỉ **trỏ** về đây, không chép lại bảng key.

**Key là gì.** Một *key* = một bước trong lưu đồ do một tác nhân (hoặc hệ thống) thực hiện trên hồ sơ — một **thao tác quy trình**. Mỗi key có: mã `K01…` · tên thao tác · tác nhân · từ → sang trạng thái · hành động ghi nhật ký · chức năng `F-NN-NN` · quyền `Controller/Action` · tình trạng (`chot` = có chức năng, nằm trong luồng · `hoan` = chức năng hoãn, chưa dựng · `he-thong` = hệ thống tự làm, không có quyền). Thao tác CHỈ XEM (danh sách, chi tiết, xuất) **không** là key.

## 1. Tác nhân

| Tác nhân | Mã ở cột "Tác nhân" của §3 | Giữ hồ sơ ở trạng thái | Việc của họ |
|---|---|---|---|
| **⟦Tác nhân 1⟧** | ⟦MA_TAC_NHAN_1⟧ | ⟦trạng thái⟧ | ⟦việc⟧ |
| **⟦Tác nhân 2⟧** | ⟦MA_TAC_NHAN_2⟧ | ⟦trạng thái⟧ | ⟦việc⟧ |
| *Hệ thống* | Hệ thống | ⟦trạng thái⟧ | ⟦việc hệ thống tự làm, nếu có⟧ |

⟦Ghi chú: ai ngoài luồng (quản trị…), cặp (đơn vị, vai trò) có kiêm nhiệm không — dẫn nguồn.⟧

## 2. Lưu đồ quy trình — mỗi nhóm chức năng một lưu đồ

Một sơ đồ cho cả hệ thống thì quá rối, nên tách **theo nhóm chức năng**, mỗi nhóm một lưu đồ (điểm bắt đầu → bước → rẽ nhánh → kết thúc). Cột `Luồng` ở [§3](#3-bảng-key) cho biết key nằm ở lưu đồ nào; một key có thể nằm ở nhiều luồng.

**Cách đọc:** hình chữ nhật = một bước (key `K01` + trạng thái hồ sơ từ → sang) · hình thoi = nơi một tác nhân quyết định · hình thuốc = bắt đầu / kết thúc. **Màu theo tác nhân** (Mermaid không có làn bơi; tên tác nhân ở dòng đầu mỗi ô). Mỗi mục con `### 2.n Luồng k — …` PHẢI có ít nhất một khối `mermaid` (máy kiểm đọc mã key `K..` trong khối).

| Luồng | Nhóm chức năng | Bắt đầu khi | Kết thúc khi | Key |
|---|---|---|---|---|
| **1** | ⟦Tên nhóm 1⟧ | ⟦…⟧ | ⟦…⟧ | ⟦K01 K02 …⟧ |
| **2** | ⟦Tên nhóm 2⟧ | ⟦…⟧ | ⟦…⟧ | ⟦…⟧ |
| **3** | Xem dữ liệu (không có key quy trình) | — | — | — |

### 2.1 Luồng 1 — ⟦Tên nhóm chức năng 1⟧

Chức năng: ⟦[F-01-01](features/F-01-01-….md) · …⟧

```mermaid
flowchart TB
    classDef a1 fill:#e3f2fd,stroke:#1565c0,color:#0d47a1
    classDef a2 fill:#fff3e0,stroke:#ef6c00,color:#bf360c
    classDef ht fill:#eceff1,stroke:#607d8b,color:#37474f
    classDef batdau fill:#ffffff,stroke:#1565c0,color:#0d47a1,stroke-width:2px
    classDef xong fill:#e8f5e9,stroke:#2e7d32,color:#1b5e20,stroke-width:2px

    S0(["BẮT ĐẦU"]):::batdau
    S1["<b>⟦TÁC NHÂN 1⟧</b><br/>K01 ⟦Tên thao tác⟧<br/>⟦— → 0⟧"]:::a1
    S2{"<b>⟦TÁC NHÂN 2⟧</b><br/>⟦Quyết định gì?⟧"}:::a2
    S3["<b>⟦TÁC NHÂN 2⟧</b><br/>K02 ⟦Tên thao tác⟧<br/>⟦0 → 1⟧"]:::a2
    S4(["KẾT THÚC<br/>⟦trạng thái cuối⟧"]):::xong

    S0 --> S1 --> S2
    S2 -- "⟦nhánh 1⟧" --> S3 --> S4
    S2 -- "⟦nhánh 2⟧" --> S1
```

### 2.2 Luồng 2 — ⟦Tên nhóm chức năng 2⟧

Chức năng: ⟦…⟧

```mermaid
flowchart TB
    T0(["BẮT ĐẦU"]):::batdau
    T1["<b>⟦TÁC NHÂN⟧</b><br/>K03 ⟦Tên thao tác⟧<br/>⟦từ → sang⟧"]:::a1
    T0 --> T1
```

### 2.3 Luồng 3 — Xem dữ liệu (không có key quy trình)

Chỉ đọc: danh sách → chi tiết → xuất. Không đổi trạng thái hồ sơ nên không có key; các chức năng này nằm ở [§4](#4-chức-năng-không-đổi-trạng-thái-không-phải-key-quy-trình).

```mermaid
flowchart TB
    V0["<b>⟦TÁC NHÂN⟧</b><br/>Xem danh sách → chi tiết"]:::ht
```

### 2.4 Bảng trạng thái — người giữ hồ sơ và key đi ra

Nhìn từ **trạng thái** (để kiểm không sót mũi tên): hồ sơ đang ở trạng thái nào, ai giữ, thì key nào làm tiếp được. Đích của từng key ở cột `Từ → Sang` của [§3](#3-bảng-key). Máy kiểm tự suy bảng này từ §3 và báo lệch (cần khai `flow.states` + `flow.noRecordRow` ở `_config.json`; dự án không có trạng thái hồ sơ thì bỏ mục này và để `flow.states` rỗng).

| Trạng thái | Người giữ hồ sơ | Key đi ra |
|---|---|---|
| ⟦Chưa có hồ sơ⟧ | — | ⟦K01⟧ |
| ⟦0 Nháp⟧ | ⟦tác nhân⟧ | ⟦K02⟧ |
| ⟦… một hàng cho MỖI trạng thái đã khai ở flow.states⟧ | | |

### 2.5 Điểm cần nhớ

- ⟦Những điều dễ hiểu sai của luồng (ai trả về cho ai, bước nào tự động, khoá / mở khoá…) — mỗi điều một dòng, dẫn quyết định `A-nn`.⟧

## 3. Bảng key

`Luồng`: ⟦**1** Tên nhóm 1 · **2** Tên nhóm 2⟧ — key có ở lưu đồ nào (§2) thì ghi luồng đó; máy kiểm đối chiếu hai chiều. `Tình trạng`: **chot** = có chức năng, nằm trong luồng · **hoan** = chức năng hoãn, chưa dựng (quyền "—") · **he-thong** = hệ thống tự làm (quyền "—"). Cột `Hành động nhật ký` = tên giá trị enum ghi vào nhật ký quy trình (`—` nếu không ghi); nhiều giá trị ngăn bằng ` · `. Cột `Từ → Sang`: `0, 4 → 1` (nhiều trạng thái nguồn ngăn bằng dấu phẩy) · `— → 0` (tạo mới) · `0 → giữ` (không đổi trạng thái) · `—` (không đổi trạng thái hồ sơ).

| Key | Luồng | Tác nhân | Thao tác | Từ → Sang | Hành động nhật ký | Chức năng | Quyền | Tình trạng |
|---|---|---|---|---|---|---|---|---|
| K01 | ⟦1⟧ | ⟦MA_TAC_NHAN_1⟧ | ⟦Tên thao tác⟧ | ⟦— → 0⟧ | ⟦Create⟧ | ⟦F-01-01⟧ | ⟦Controller/Action⟧ | chot |

## 4. Chức năng không đổi trạng thái (không phải key quy trình)

Mọi chức năng trong `features/` phải nằm **hoặc ở §3 hoặc ở đây** (máy kiểm đối chiếu — `§3 ∪ §4 = features/`; một chức năng chỉ ở MỘT bảng).

| Chức năng | Tác nhân | Là gì | Vì sao không phải key |
|---|---|---|---|
| ⟦F-01-NN⟧ | ⟦tác nhân⟧ | ⟦Danh sách / chi tiết / xuất …⟧ | ⟦Đọc (`Index`, `Detail`, `Export`) / thao tác con của K.. / hoãn⟧ |

## 5. Đếm key

Mỗi dòng dưới đây được máy kiểm tính lại từ §3–§4 và báo lệch; **giữ nguyên nhãn cột 1** (công cụ tìm dòng theo nhãn). Dòng "— ⟦Tác nhân⟧ (K..)" phải có đúng nhãn đã khai ở `flow.actors[].label`.

| Chỉ số | Số |
|---|---|
| **Tổng key quy trình** | **⟦N⟧** |
| — ⟦Nhãn tác nhân 1⟧ (⟦K01–K..⟧) | ⟦n⟧ |
| — ⟦Nhãn tác nhân 2⟧ (⟦K..–K..⟧) | ⟦n⟧ |
| — Hệ thống (⟦K..⟧) | ⟦n⟧ |
| Key theo luồng: ⟦1 Tên nhóm 1 / 2 Tên nhóm 2⟧ (một key có thể ở hai luồng) | ⟦a / b⟧ |
| Tình trạng `chot` / `hoan` / `he-thong` | ⟦a / b / c⟧ |
| Quyền riêng trong mã (đếm `Controller/Action` khác nhau) | ⟦n⟧ |
| Chức năng ở §3 / ở §4 / tổng `features/` | ⟦a / b / c⟧ |

Kiểm: `node scripts/features/check-flow-keys.mjs --app <Mã>` (ở thư mục dự án) — in lại các con số trên từ bảng và báo lệch.

## 6. Đối chiếu với tài liệu cũ: lệch ở đâu

Tài liệu thiết kế cũ (yêu cầu, đặc tả API, sơ đồ trạng thái) lệch tệp này thì **không sửa** (giữ làm lịch sử yêu cầu); bảng này là **danh sách việc đồng bộ** nếu sau này muốn sửa. Khi lệch: theo tệp này (luật E7). Chưa có tài liệu cũ thì ghi "không có".

| Chỗ | Tài liệu cũ ghi | Thực tế (tệp này, mã) | Căn cứ |
|---|---|---|---|
| ⟦…⟧ | ⟦…⟧ | ⟦…⟧ | ⟦quyết định A-nn⟧ |

## 7. Dùng tệp này khi xử lý tài liệu đặc tả

1. **Trước khi liệt kê chức năng** (`/arch-features`) hoặc chia module (`/plan-modules`): đọc §2–§3, đếm key, dựng danh sách chức năng **từ key** — mỗi key quy trình ít nhất một chức năng, mỗi chức năng đổi trạng thái đúng một key.
2. **Đổi luồng** (thêm / bỏ / đổi đích một mũi tên): sửa tệp này **trước** (lưu đồ + bảng + §5), rồi mới sửa chức năng, đặc tả API, `enums.md`, mã; ghi quyết định `A-nn`. Chạy `check-flow-keys.mjs` tới khi sạch.
3. **Trước khi sinh module** (`/gen-module`): key của module phải khớp bảng này (tên quyền, từ → sang, chức năng); lệch thì dừng và hỏi.
4. Luật đầy đủ: [`_session/rules.md` mục E](_session/rules.md).
