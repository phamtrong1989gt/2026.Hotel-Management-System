<#
.SYNOPSIS
  Sao luu CSDL cua PMS / SSO va thu phuc hoi (A-237 muc 13). Huong dan: docs/deploy/len-may-that.md muc 6.

.DESCRIPTION
  -Mode Full         sao luu day du + kiem lai tep (RESTORE VERIFYONLY) + don tep qua han
  -Mode Log          sao luu nhat ky giao dich (CSDL phai o che do khoi phuc FULL)
  -Mode RestoreTest  phuc hoi ban moi nhat ra CSDL tam <ten>_thu_<gio>, chay DBCC CHECKDB, in thoi gian, roi XOA CSDL tam do

  Tep nam o <Path>\<CSDL>\<CSDL>_full_yyyyMMdd_HHmmss.bak va ..._log_....trn. Tai khoan chay SQL Server phai ghi duoc vao <Path>.
  Dang nhap SQL bang tai khoan Windows chay lenh nay (can quyen sao luu; RestoreTest can them quyen tao CSDL). Khong nhan mat khau tren dong lenh.
  Chi don tep dung mau ten o tren, qua KeepDays ngay, VA cu hon ban day du moi nhat con giu: khong bao gio xoa ban cuoi cung.
  Tep ASCII-only, Windows PowerShell 5.1. Ma thoat: 0 xong, 1 co loi (Task Scheduler dua vao ma nay).

.EXAMPLE
  powershell -NoProfile -ExecutionPolicy Bypass -File pms-backup.ps1 -Mode Full -Server . -Database "HMS.OPER,HMS.SSO" -Path D:\SaoLuu -CopyTo \\may2\SaoLuuPMS
#>
param(
    [Parameter(Mandatory)][ValidateSet('Full', 'Log', 'RestoreTest')][string]$Mode,
    [string]$Server = '.',
    [Parameter(Mandatory)][string]$Database,
    [Parameter(Mandatory)][string]$Path,
    [string]$CopyTo = '',
    [ValidateRange(7, 3650)][int]$KeepDays = 30
)
$ErrorActionPreference = 'Stop'
$failed = 0

function Write-Line([string]$text) { Write-Output ('{0:yyyy-MM-dd HH:mm:ss}  {1}' -f (Get-Date), $text) }

function Invoke-Sql([string]$sql, [hashtable]$params = @{}) {
    $cn = New-Object System.Data.SqlClient.SqlConnection("Server=$Server;Database=master;Integrated Security=SSPI;TrustServerCertificate=True;Application Name=pms-backup")
    try {
        $cn.Open()
        $cmd = $cn.CreateCommand(); $cmd.CommandText = $sql; $cmd.CommandTimeout = 0
        foreach ($k in $params.Keys) { [void]$cmd.Parameters.AddWithValue($k, $params[$k]) }
        $table = New-Object System.Data.DataTable
        [void](New-Object System.Data.SqlClient.SqlDataAdapter($cmd)).Fill($table)
        return , $table
    } finally { $cn.Dispose() }
}

function Get-BackupFile([string]$dir, [string]$db, [string]$kind) {
    if (-not (Test-Path -LiteralPath $dir)) { return @() }
    $rx = '^' + [regex]::Escape($db) + '_' + $kind + '_(\d{8}_\d{6})\.(bak|trn)$'
    return @(Get-ChildItem -LiteralPath $dir -File | Where-Object { $_.Name -match $rx } | Sort-Object Name)
}

function Get-FileStamp($file) { [void]($file.Name -match '_(\d{8}_\d{6})\.'); return [datetime]::ParseExact($Matches[1], 'yyyyMMdd_HHmmss', $null) }

# Don tep qua han: moc xoa = som hon giua (hom nay - KeepDays) va ban day du CU NHAT con phai giu de phuc hoi moc do.
function Remove-Expired([string]$dir, [string]$db) {
    $full = Get-BackupFile $dir $db 'full'
    if ($full.Count -lt 2) { return }
    $limit = (Get-Date).AddDays(-$KeepDays)
    $anchor = $full | Where-Object { (Get-FileStamp $_) -le $limit } | Select-Object -Last 1
    if (-not $anchor) { return }
    $cut = Get-FileStamp $anchor
    foreach ($f in @($full) + @(Get-BackupFile $dir $db 'log')) {
        if ((Get-FileStamp $f) -lt $cut) { Remove-Item -LiteralPath $f.FullName -Force; Write-Line "da don $($f.Name)" }
    }
}

function Backup-One([string]$db, [string]$kind) {
    $info = Invoke-Sql 'SELECT recovery_model_desc AS m, state_desc AS s FROM sys.databases WHERE name = @db' @{ '@db' = $db }
    if ($info.Rows.Count -eq 0) { throw "khong co CSDL [$db] tren may $Server" }
    if ($info.Rows[0].s -ne 'ONLINE') { throw "CSDL [$db] dang $($info.Rows[0].s)" }
    if ($info.Rows[0].m -ne 'FULL') {
        if ($kind -eq 'log') { throw "CSDL [$db] o che do $($info.Rows[0].m): phai doi sang FULL roi sao luu day du truoc" }
        Write-Line "CANH BAO: [$db] o che do $($info.Rows[0].m), khong sao luu duoc nhat ky giao dich"
    }
    $dir = Join-Path $Path $db
    if (-not (Test-Path -LiteralPath $dir)) { [void](New-Item -ItemType Directory -Path $dir) }
    $ext = if ($kind -eq 'full') { 'bak' } else { 'trn' }
    $file = Join-Path $dir ('{0}_{1}_{2:yyyyMMdd_HHmmss}.{3}' -f $db, $kind, (Get-Date), $ext)
    $what = if ($kind -eq 'full') { 'DATABASE' } else { 'LOG' }
    $name = '[' + $db.Replace(']', ']]') + ']'
    [void](Invoke-Sql "BACKUP $what $name TO DISK = @f WITH CHECKSUM, NOINIT" @{ '@f' = $file })
    # Tep kiem khong dat thi doi duoi .hong: khong duoc tinh la ban sao luu, ca khi don tep lan khi phuc hoi.
    try { [void](Invoke-Sql 'RESTORE VERIFYONLY FROM DISK = @f WITH CHECKSUM' @{ '@f' = $file }) }
    catch { Rename-Item -LiteralPath $file -NewName ((Split-Path $file -Leaf) + '.hong'); throw }
    Write-Line ('XONG {0} [{1}] {2:N1} MB  {3}' -f $kind, $db, ((Get-Item -LiteralPath $file).Length / 1MB), $file)
    if ($kind -eq 'full') { Remove-Expired $dir $db }   # truoc khi chep: may kia mat mang thi o cuc bo van duoc don
    if ($CopyTo) {
        $to = Join-Path $CopyTo $db
        if (-not (Test-Path -LiteralPath $to)) { [void](New-Item -ItemType Directory -Path $to) }
        $dest = Join-Path $to (Split-Path $file -Leaf)
        Copy-Item -LiteralPath $file -Destination "$dest.dang-chep"   # chep do dang khong mang ten hop le
        if ((Get-FileHash -LiteralPath "$dest.dang-chep").Hash -ne (Get-FileHash -LiteralPath $file).Hash) { throw "ban chep sang $dest khong khop ban goc" }
        Rename-Item -LiteralPath "$dest.dang-chep" -NewName (Split-Path $dest -Leaf)
        Write-Line "da chep sang $dest"
        if ($kind -eq 'full') { Remove-Expired $to $db }
    }
}

function Test-Restore([string]$db) {
    $dir = Join-Path $Path $db
    $full = Get-BackupFile $dir $db 'full' | Select-Object -Last 1
    if (-not $full) { throw "khong co ban day du nao cua [$db] o $dir" }
    $logs = @(Get-BackupFile $dir $db 'log' | Where-Object { (Get-FileStamp $_) -gt (Get-FileStamp $full) })
    $temp = '{0}_thu_{1:yyyyMMddHHmmss}' -f $db, (Get-Date)
    $name = '[' + $temp.Replace(']', ']]') + ']'
    if ((Invoke-Sql 'SELECT 1 AS x FROM sys.databases WHERE name = @n' @{ '@n' = $temp }).Rows.Count) { throw "da co CSDL [$temp]" }
    $root = (Invoke-Sql "SELECT CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(400)) AS p").Rows[0].p
    $p = @{ '@f' = $full.FullName }; $move = @(); $i = 0
    foreach ($r in (Invoke-Sql 'RESTORE FILELISTONLY FROM DISK = @f' @{ '@f' = $full.FullName }).Rows) {
        $ext = if ($r.Type -eq 'L') { 'ldf' } else { 'mdf' }
        $p["@l$i"] = $r.LogicalName; $p["@p$i"] = Join-Path $root "$temp`_$i.$ext"; $move += "MOVE @l$i TO @p$i"; $i++
    }
    $clock = [Diagnostics.Stopwatch]::StartNew()
    try {
        [void](Invoke-Sql "RESTORE DATABASE $name FROM DISK = @f WITH NORECOVERY, CHECKSUM, $($move -join ', ')" $p)
        $applied = 0
        foreach ($l in $logs) {
            try { [void](Invoke-Sql "RESTORE LOG $name FROM DISK = @f WITH NORECOVERY, CHECKSUM" @{ '@f' = $l.FullName }); $applied++ }
            catch { if ($_.Exception.InnerException.Number -ne 4326) { throw } }   # 4326 = nhat ky nay da nam tron trong ban day du
        }
        [void](Invoke-Sql "RESTORE DATABASE $name WITH RECOVERY")
        $restored = $clock.Elapsed
        [void](Invoke-Sql "DBCC CHECKDB ($name) WITH NO_INFOMSGS")
        $rows = (Invoke-Sql "SELECT SUM(p.rows) AS n, COUNT(DISTINCT p.object_id) AS t FROM $name.sys.partitions p JOIN $name.sys.tables o ON o.object_id = p.object_id WHERE p.index_id IN (0, 1)").Rows[0]
        if ($rows.t -eq 0) { throw 'CSDL phuc hoi khong co bang nao' }
        Write-Line ('PHUC HOI DUOC [{0}]: {1} + {2} ban nhat ky; {3} bang, {4} dong; phuc hoi {5:N0} giay, ca kiem {6:N0} giay' -f $db, $full.Name, $applied, $rows.t, $rows.n, $restored.TotalSeconds, $clock.Elapsed.TotalSeconds)
    } finally {
        # Chi xoa CSDL tam vua tao o tren (ten co _thu_<gio>), khong bao gio dung toi CSDL dang dung.
        if ($temp -match '_thu_\d{14}$' -and (Invoke-Sql 'SELECT 1 AS x FROM sys.databases WHERE name = @n' @{ '@n' = $temp }).Rows.Count) {
            [void](Invoke-Sql "DROP DATABASE $name"); Write-Line "da xoa CSDL tam [$temp]"
        }
    }
}

foreach ($db in ($Database -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ })) {
    try {
        if ($db -match '[\\/:*?"<>|]') { throw "ten CSDL khong hop le: $db" }
        switch ($Mode) { 'Full' { Backup-One $db 'full' } 'Log' { Backup-One $db 'log' } 'RestoreTest' { Test-Restore $db } }
    } catch { $failed++; Write-Line "LOI [$db]: $($_.Exception.Message)" }
}
exit [int]($failed -gt 0)
