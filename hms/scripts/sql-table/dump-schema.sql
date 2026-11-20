SET NOCOUNT ON;

-- Mọi cột chuỗi lấy từ catalog hệ thống đều gắn COLLATE DATABASE_DEFAULT (catalog dùng collation hệ thống, DB dự án thường dùng collation khác — nối trực tiếp báo lỗi 451).

-- ORD: thứ tự cột vật lý (so riêng vì ALTER ... ADD đẩy cột mới xuống cuối)
SELECT CAST('ORD|' + t.name COLLATE DATABASE_DEFAULT + '|' + CAST(c.column_id AS varchar(5)) + '|' + c.name COLLATE DATABASE_DEFAULT AS nvarchar(4000))
FROM sys.tables t JOIN sys.columns c ON c.object_id = t.object_id
WHERE SCHEMA_NAME(t.schema_id) = 'dbo' ORDER BY t.name, c.column_id;

-- COL: định nghĩa cột (không kèm thứ tự): tên, kiểu, độ dài, null, identity, computed, mặc định, collation
SELECT CAST('COL|' + t.name COLLATE DATABASE_DEFAULT + '|' + c.name COLLATE DATABASE_DEFAULT + '|' + ty.name COLLATE DATABASE_DEFAULT
  + '|' + CAST(c.max_length AS varchar(10)) + '|' + CAST(c.precision AS varchar(10)) + '|' + CAST(c.scale AS varchar(10))
  + '|null=' + CAST(c.is_nullable AS varchar(1)) + '|id=' + CAST(c.is_identity AS varchar(1)) + '|comp=' + CAST(c.is_computed AS varchar(1))
  + '|' + ISNULL(CAST(cc.is_persisted AS varchar(1)), '-') + '|' + ISNULL(CAST(cc.definition AS nvarchar(1000)) COLLATE DATABASE_DEFAULT, '')
  + '|df=' + ISNULL(dc.name COLLATE DATABASE_DEFAULT, '') + ':' + ISNULL(CAST(dc.definition AS nvarchar(1000)) COLLATE DATABASE_DEFAULT, '')
  + '|col=' + ISNULL(c.collation_name COLLATE DATABASE_DEFAULT, '') AS nvarchar(4000))
FROM sys.tables t
JOIN sys.columns c ON c.object_id = t.object_id
JOIN sys.types ty ON ty.user_type_id = c.user_type_id
LEFT JOIN sys.computed_columns cc ON cc.object_id = c.object_id AND cc.column_id = c.column_id
LEFT JOIN sys.default_constraints dc ON dc.parent_object_id = c.object_id AND dc.parent_column_id = c.column_id
WHERE SCHEMA_NAME(t.schema_id) = 'dbo' ORDER BY t.name, c.name;

-- CK: ràng buộc CHECK
SELECT CAST('CK|' + t.name COLLATE DATABASE_DEFAULT + '|' + k.name COLLATE DATABASE_DEFAULT + '|dis=' + CAST(k.is_disabled AS varchar(1)) + '|' + CAST(k.definition AS nvarchar(3000)) COLLATE DATABASE_DEFAULT AS nvarchar(4000))
FROM sys.check_constraints k JOIN sys.tables t ON t.object_id = k.parent_object_id
WHERE SCHEMA_NAME(t.schema_id) = 'dbo' ORDER BY t.name, k.name;

-- IX: mọi chỉ mục (kể cả PK / UNIQUE / spatial): khoá có thứ tự + hướng, cột INCLUDE (sắp theo tên), lọc, nén
SELECT CAST('IX|' + t.name COLLATE DATABASE_DEFAULT + '|' + i.name COLLATE DATABASE_DEFAULT + '|' + i.type_desc COLLATE DATABASE_DEFAULT
  + '|uq=' + CAST(i.is_unique AS varchar(1)) + '|pk=' + CAST(i.is_primary_key AS varchar(1)) + '|uc=' + CAST(i.is_unique_constraint AS varchar(1))
  + '|key=' + ISNULL((SELECT STRING_AGG(CAST(c.name AS nvarchar(200)) COLLATE DATABASE_DEFAULT + CASE WHEN ic.is_descending_key = 1 THEN N' DESC' ELSE N'' END, N',') WITHIN GROUP (ORDER BY ic.key_ordinal)
        FROM sys.index_columns ic JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
        WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.is_included_column = 0), N'')
  + '|inc=' + ISNULL((SELECT STRING_AGG(CAST(c.name AS nvarchar(200)) COLLATE DATABASE_DEFAULT, N',') WITHIN GROUP (ORDER BY c.name)
        FROM sys.index_columns ic JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
        WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.is_included_column = 1), N'')
  + '|flt=' + ISNULL(CAST(i.filter_definition AS nvarchar(1000)) COLLATE DATABASE_DEFAULT, '')
  + '|cmp=' + ISNULL((SELECT TOP 1 p.data_compression_desc COLLATE DATABASE_DEFAULT FROM sys.partitions p WHERE p.object_id = i.object_id AND p.index_id = i.index_id), '') AS nvarchar(4000))
FROM sys.indexes i JOIN sys.tables t ON t.object_id = i.object_id
WHERE SCHEMA_NAME(t.schema_id) = 'dbo' AND i.type > 0 ORDER BY t.name, i.name;

-- FK: không được có khoá ngoại vật lý nào
SELECT CAST('FK|' + OBJECT_NAME(parent_object_id) COLLATE DATABASE_DEFAULT + '|' + name COLLATE DATABASE_DEFAULT AS nvarchar(4000)) FROM sys.foreign_keys;

-- DATA: dữ liệu seed — KHÔNG nằm ở đây. Mỗi dự án khai báo cấu SELECT sinh dòng 'DATA|...' trong sql-table/_config.json (khoá seedChecks); verify.ps1 nối vào cuối tệp này khi chạy.
