<#
.SYNOPSIS
  Doi chieu DDL tung bang ({app_contracts}/_architecture/sql-table/*.sql) voi CSDL that.

.DESCRIPTION
  Dung toi da 3 CSDL tam tren LocalDB:
    A = script goc (config.baselineScript) + cac script sua trong scripts/sql-table/migrations.txt   (BO QUA neu config.baselineScript rong - du an moi)
    B = ghep cac tep sql-table/*.sql
    C = script cai dat hien hanh sinh tu sql-table (build-install-script.mjs)
  Co A: so A voi B va A voi C. Khong co A: so B voi C (chi bat duoc lech giua tep bang va script sinh ra, khong bat duoc lech voi CSDL that).
  So: cot (kieu, do dai, null, identity, computed, mac dinh), CHECK, chi muc (khoa, INCLUDE, loc, nen), khoa ngoai, du lieu seed (config.seedChecks).
  Co kiem "du du lieu" (so cot / chi muc / CHECK toi thieu theo config.minCounts) va ca pha co y (them 1 cot vao B, phep so sanh PHAI bat duoc)
  de tranh ket qua xanh gia. Thu tu cot vat ly chi in thong tin (script sua dung ALTER ... ADD nen cot moi nam cuoi) - khong lam do.

  Cau hinh RIENG DU AN: {app_contracts}/_architecture/sql-table/_config.json
    baselineScript (duong dan trong _architecture, null = bo qua A); baselineExtraSql (mang lenh chay tren A sau script goc)
    installScriptName; collation; probeTable (bang dung de pha co y; mac dinh bang dau tien); minCounts {COL,IX,CK}
    seedChecks (mang cau SELECT sinh dong 'DATA|...' de so du lieu seed)

  AN TOAN: chi chay tren (localdb)\MSSQLLocalDB, tao roi XOA CSDL zz_sqltable_a/b/c. Server khac phai them -AllowServer (chi dung tren may dev, KHONG tren server that).
  Tep ASCII-only, Windows PowerShell 5.1. Ma thoat: 0 khop, 1 lech hoac loi.

.EXAMPLE
  powershell -NoProfile -ExecutionPolicy Bypass -File scripts/sql-table/verify.ps1
#>
param(
    [string]$Server = '(localdb)\MSSQLLocalDB',
    [switch]$AllowServer,
    [switch]$Keep,
    [string]$App = '',
    [string]$Contracts = ''
)
$ErrorActionPreference = 'Stop'
if ($Server -notlike '(localdb)*' -and -not $AllowServer) { throw "Chi chay tren LocalDB. Server '$Server' can them -AllowServer (chi may dev)." }

$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path

# Bo cuc TACH kho (du an co workspace.json, loi rieng, moi phan mem mot repo): neu ben canh co scripts\lib\Workspace.ps1 thi nap no de dich duong dan LOGIC cua kho gop cu
# (src\Apps\<Ma>\...) ra duong dan THAT; khong co tep do (du an moi, kho thu) thi moi ham noi thang nhu cu - tep van TU DU khi chep sang du an khac.
$wsLib = Join-Path $PSScriptRoot '..\lib\Workspace.ps1'
$hasWs = Test-Path $wsLib
if ($hasWs) { . $wsLib }

# Ham lam gi: duong dan THAT cua mot duong dan LOGIC tinh tu goc kho (thay cho Join-Path $Root '<logic>'). Co Workspace.ps1 va $Root la goc du an thi dich sang repo phan mem / loi;
#   con lai noi thang. Tham so: $Root goc kho; $Logical duong dan logic (dau / hoac \). Tra ve: duong dan (chua bao dam ton tai). Tac dung phu: khong (doc workspace.json neu co).
function Resolve-RepoPath([string]$Root, [string]$Logical) {
    if ($hasWs) { return (Resolve-LogicalPath $Logical $Root) }
    return (Join-Path $Root ($Logical -replace '/', '\'))
}

# Ho so hop dong cua phan mem dang kiem (P2, D-CORE-77 Q1: moi phan mem mot src\Apps\<Ma>\_contracts). Thu tu, dung o buoc dau co ket qua:
#   (1) -Contracts <thu muc> (tuyet doi hoac tuong doi goc kho); (2) -App <Ma> -> paths.contracts trong src\Apps\<Ma>\app.yaml;
#   (3) kho co src\Apps: dung MOT phan mem co app.yaml -> no; NHIEU phan mem -> BDS (mac dinh CHUYEN TIEP truoc "Buoc 0 - chon phan mem" cua P3; them -App de chon khac);
#   (4) kho chua co src\Apps (du an moi / kho thu) -> <goc>\_contracts.
# Bo cuc tach: src\Apps\<Ma> nam o repo rieng nen danh sach phan mem lay tu workspace.json (Get-WsApps), app.yaml va contracts dich qua Resolve-RepoPath.
# Giong scripts/features/contracts-dir.mjs (ban Node). Tham so: -Root goc kho, -AppCode, -Explicit. Tra ve duong dan tuyet doi; nem loi khi khong chon duoc phan mem.
function Get-ContractsDir {
    param([string]$Root, [string]$AppCode, [string]$Explicit)
    if ($Explicit) {
        if ([System.IO.Path]::IsPathRooted($Explicit)) { return [System.IO.Path]::GetFullPath($Explicit) }
        return [System.IO.Path]::GetFullPath((Resolve-RepoPath $Root $Explicit))
    }
    $split = $hasWs -and (Test-WsKnownRoot $Root)
    $appsDir = Join-Path $Root 'src\Apps'
    function Read-AppContracts([string]$Code) {
        $yaml = Resolve-RepoPath $Root "src/Apps/$Code/app.yaml"
        if (-not (Test-Path $yaml)) { throw "Khong co src/Apps/$Code/app.yaml (-App $Code)" }
        $m = [regex]::Match((Get-Content $yaml -Raw -Encoding UTF8), '(?m)^\s+contracts:\s*([^\s#]+)')
        if (-not $m.Success) { throw "src/Apps/$Code/app.yaml khong khai paths.contracts" }
        return [System.IO.Path]::GetFullPath((Resolve-RepoPath $Root $m.Groups[1].Value))
    }
    if ($AppCode) { return (Read-AppContracts $AppCode) }
    if (-not $split -and -not (Test-Path $appsDir)) { return (Join-Path $Root '_contracts') }
    if ($split) { $codes = @(Get-WsApps $Root | Where-Object { Test-Path (Resolve-RepoPath $Root "src/Apps/$($_.Code)/app.yaml") } | ForEach-Object { $_.Code }) }
    else { $codes = @(Get-ChildItem -Path $appsDir -Directory | Where-Object { Test-Path (Join-Path $_.FullName 'app.yaml') } | ForEach-Object { $_.Name }) }
    if ($codes.Count -eq 1) { return (Read-AppContracts $codes[0]) }
    if ($codes -contains 'BDS') { [Console]::Error.WriteLine("canh bao: app=BDS (mac dinh - du an co $($codes.Count) phan mem: $($codes -join ', '); truyen -App <Ma>)"); return (Read-AppContracts 'BDS') }
    throw "src/Apps co $($codes.Count) phan mem co app.yaml ($($codes -join ', ')) - them -App <Ma> hoac -Contracts <thu muc>"
}
$contractsDir = Get-ContractsDir -Root $root -AppCode $App -Explicit $Contracts
$arch = Join-Path $contractsDir '_architecture'
$tableDir = Join-Path $arch 'sql-table'
$work = Join-Path $env:TEMP 'sqltable-verify'
New-Item -ItemType Directory -Force -Path $work | Out-Null
$dbA = 'zz_sqltable_a'; $dbB = 'zz_sqltable_b'; $dbC = 'zz_sqltable_c'
$failed = $false

# --- cau hinh du an (tuy chon) ---
$cfg = $null
$cfgPath = Join-Path $tableDir '_config.json'
if (Test-Path $cfgPath) { $cfg = (Get-Content $cfgPath -Raw -Encoding UTF8) | ConvertFrom-Json }
$baseline = $null; $installName = 'schema.current.sql'; $collation = $null; $probeTable = $null
$minCol = 1; $minIx = 0; $minCk = 0
if ($cfg) {
    if ($cfg.baselineScript) { $baseline = [string]$cfg.baselineScript }
    if ($cfg.installScriptName) { $installName = [string]$cfg.installScriptName }
    if ($cfg.collation) { $collation = [string]$cfg.collation }
    if ($cfg.probeTable) { $probeTable = [string]$cfg.probeTable }
    if ($cfg.minCounts) {
        if ($cfg.minCounts.COL) { $minCol = [int]$cfg.minCounts.COL }
        if ($cfg.minCounts.IX) { $minIx = [int]$cfg.minCounts.IX }
        if ($cfg.minCounts.CK) { $minCk = [int]$cfg.minCounts.CK }
    }
}
$hasBaseline = [bool]$baseline

function Q([string]$db, [string]$sql) {
    & sqlcmd -S $Server -d $db -E -C -b -h -1 -W -Q $sql | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd loi ($LASTEXITCODE): $sql" }
}
function RunFile([string]$db, [string]$file) {
    & sqlcmd -S $Server -d $db -E -C -I -b -f 65001 -i $file | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd loi ($LASTEXITCODE) khi chay $file tren $db" }
}
# dump-schema.sql (chung) + cac cau seedChecks cua du an -> mot tep tam
$dumpSql = Join-Path $work 'dump-schema.full.sql'
$dumpText = [System.IO.File]::ReadAllText((Join-Path $PSScriptRoot 'dump-schema.sql'), [System.Text.Encoding]::UTF8)
if ($cfg -and $cfg.seedChecks) { foreach ($s in @($cfg.seedChecks)) { $dumpText += "`r`n" + ([string]$s).TrimEnd().TrimEnd(';') + ";`r`n" } }
[System.IO.File]::WriteAllText($dumpSql, $dumpText, (New-Object System.Text.UTF8Encoding($false)))

function Dump([string]$db, [string]$out) {
    & sqlcmd -S $Server -d $db -E -C -h -1 -W -f 65001 -i $dumpSql -o $out
    if ($LASTEXITCODE -ne 0) { throw "dump loi tren $db" }
    $lines = Get-Content $out -Encoding UTF8 | Where-Object { $_.Trim() -ne '' } | ForEach-Object { $_.Trim() }
    if (@($lines | Where-Object { $_ -like 'Msg *' }).Count -gt 0) { throw "dump bao loi SQL tren $db : $(($lines | Select-Object -First 2) -join ' / ')" }
    $lines | Set-Content $out -Encoding UTF8
}
function DropDb([string]$d) { Q 'master' "IF DB_ID('$d') IS NOT NULL BEGIN ALTER DATABASE [$d] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$d]; END" }
function Compare-Dumps([string]$label, $ref, $other) {
    $d = Compare-Object @($ref | Where-Object { $_ -notlike 'ORD|*' }) @($other | Where-Object { $_ -notlike 'ORD|*' })
    $tables = @{}
    foreach ($x in $d) { $tables[($x.InputObject -split '\|')[1]] = $true }
    if (@($d).Count -eq 0) { "$label : KHOP (0 khac biet)" }
    else {
        $script:failed = $true
        "$label : LECH $(@($d).Count) dong, bang: $(($tables.Keys | Sort-Object) -join ', ')"
        foreach ($x in $d | Select-Object -First 20) { "    $($x.SideIndicator) $($x.InputObject)" }
    }
}

try {
    if (-not (Get-ChildItem $tableDir -Filter '*.sql' -ErrorAction SilentlyContinue)) { 'sql-table/ chua co tep .sql nao - chua co gi de doi chieu.'; exit 0 }

    # 1) script cai dat hien hanh phai moi nhat
    & node (Join-Path $PSScriptRoot 'build-install-script.mjs')
    if ($LASTEXITCODE -ne 0) { throw 'build-install-script.mjs loi' }

    $dbs = @($dbB, $dbC); if ($hasBaseline) { $dbs = @($dbA, $dbB, $dbC) }
    foreach ($d in $dbs) {
        DropDb $d
        if ($collation) { Q 'master' "CREATE DATABASE [$d] COLLATE $collation" } else { Q 'master' "CREATE DATABASE [$d]" }
    }

    # 2) A = script goc + script sua (chi khi co baselineScript)
    if ($hasBaseline) {
        RunFile $dbA (Join-Path $arch $baseline)
        if ($cfg.baselineExtraSql) { foreach ($s in @($cfg.baselineExtraSql)) { Q $dbA ([string]$s) } }
        $migPath = Join-Path $PSScriptRoot 'migrations.txt'
        if (Test-Path $migPath) {
            $migs = Get-Content $migPath -Encoding UTF8 | Where-Object { $_.Trim() -ne '' -and -not $_.TrimStart().StartsWith('#') }
            foreach ($m in $migs) { RunFile $dbA (Resolve-RepoPath $root $m.Trim()); "A <- $($m.Trim()) : OK" }
        }
    }
    else { 'Khong co baselineScript: bo qua CSDL A, so B voi C.' }

    # 3) B = ghep cac tep sql-table
    $sb = New-Object System.Text.StringBuilder
    [void]$sb.AppendLine('SET QUOTED_IDENTIFIER ON; SET ANSI_NULLS ON; SET ANSI_PADDING ON; SET ANSI_WARNINGS ON; SET ARITHABORT ON; SET CONCAT_NULL_YIELDS_NULL ON; SET NUMERIC_ROUNDABORT OFF;')
    [void]$sb.AppendLine('GO')
    $files = Get-ChildItem $tableDir -Filter '*.sql' | Sort-Object Name
    foreach ($f in $files) { [void]$sb.AppendLine([System.IO.File]::ReadAllText($f.FullName, [System.Text.Encoding]::UTF8)); [void]$sb.AppendLine('GO') }
    $combined = Join-Path $work 'sql-table-combined.sql'
    [System.IO.File]::WriteAllText($combined, $sb.ToString(), (New-Object System.Text.UTF8Encoding($false)))
    RunFile $dbB $combined
    "B <- $($files.Count) tep sql-table : OK"

    # 4) C = script cai dat hien hanh
    RunFile $dbC (Join-Path $arch ('sql\' + $installName))
    "C <- $installName : OK"

    # 5) dump + so sanh
    $fb = Join-Path $work 'dump-B.txt'; $fc = Join-Path $work 'dump-C.txt'
    Dump $dbB $fb; Dump $dbC $fc
    $lb = Get-Content $fb -Encoding UTF8; $lc = Get-Content $fc -Encoding UTF8
    if ($hasBaseline) { $fa = Join-Path $work 'dump-A.txt'; Dump $dbA $fa; $la = Get-Content $fa -Encoding UTF8 } else { $la = $lb }
    foreach ($k in 'COL', 'CK', 'IX', 'FK', 'DATA') { "{0,-4} A={1,4} B={2,4} C={3,4}" -f $k, @($la | Where-Object { $_ -like "$k|*" }).Count, @($lb | Where-Object { $_ -like "$k|*" }).Count, @($lc | Where-Object { $_ -like "$k|*" }).Count }
    $nCol = @($la | Where-Object { $_ -like 'COL|*' }).Count; $nIx = @($la | Where-Object { $_ -like 'IX|*' }).Count; $nCk = @($la | Where-Object { $_ -like 'CK|*' }).Count
    if ($nCol -lt $minCol -or $nIx -lt $minIx -or $nCk -lt $minCk) { throw "Du lieu qua it de so sanh (COL=$nCol IX=$nIx CK=$nCk, toi thieu $minCol/$minIx/$minCk) - phep so sanh vo nghia" }

    if ($hasBaseline) {
        Compare-Dumps 'sql-table (B) vs script goc + script sua (A)' $la $lb
        Compare-Dumps 'script cai dat hien hanh (C) vs A' $la $lc
        $ordDiff = Compare-Object @($la | Where-Object { $_ -like 'ORD|*' }) @($lb | Where-Object { $_ -like 'ORD|*' })
        $ord = @{}; foreach ($x in $ordDiff) { $ord[($x.InputObject -split '\|')[1]] = $true }
        "Thu tu cot vat ly khac (chi thong tin): $(($ord.Keys | Sort-Object) -join ', ')"
    }
    else { Compare-Dumps 'script cai dat hien hanh (C) vs sql-table (B)' $lb $lc }

    # 6) ca pha co y
    if (-not $probeTable) { $probeTable = $files[0].BaseName }
    Q $dbB "ALTER TABLE dbo.$probeTable ADD zz_probe int NULL"
    $fb2 = Join-Path $work 'dump-B2.txt'; Dump $dbB $fb2
    $probe = Compare-Object @($la | Where-Object { $_ -notlike 'ORD|*' }) @((Get-Content $fb2 -Encoding UTF8) | Where-Object { $_ -notlike 'ORD|*' })
    if (@($probe).Count -eq 0) { throw 'CA PHA KHONG BI BAT: phep so sanh vo dung' }
    "Ca pha co y: phep so sanh bat duoc ($(@($probe).Count) dong khac)"
}
catch { $failed = $true; "LOI: $($_.Exception.Message)" }
finally {
    if (-not $Keep) { foreach ($d in @($dbA, $dbB, $dbC)) { try { DropDb $d } catch { "khong xoa duoc $d : $($_.Exception.Message)" } }; 'da xoa CSDL tam' }
}
if ($failed) { 'KET QUA: LECH / LOI'; exit 1 } else { 'KET QUA: KHOP'; exit 0 }
