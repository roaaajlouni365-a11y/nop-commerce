param(
    [string]$ConnectionString = $env:TICK_SQL_CONNECTION,
    [switch]$ConfirmFreshInstall
)
$ErrorActionPreference = 'Stop'
if (-not $ConfirmFreshInstall) {
    throw 'This replaces catalog and language data. Use only on a fresh nopCommerce installation with -ConfirmFreshInstall.'
}
if (-not $ConnectionString) {
    $settingsPath = Join-Path (Split-Path $PSScriptRoot -Parent) 'src/Presentation/Nop.Web/App_Data/appsettings.json'
    if (-not (Test-Path $settingsPath)) { throw 'Install nopCommerce first or set TICK_SQL_CONNECTION.' }
    $settings = Get-Content $settingsPath -Raw | ConvertFrom-Json
    $ConnectionString = $settings.ConnectionStrings.ConnectionString
}
if (-not $ConnectionString) { throw 'No SQL Server connection configured.' }
# System.Data.SqlClient uses the compact spelling on Windows PowerShell.
$ConnectionString = $ConnectionString -replace '(?i)trust\s*server\s*certificate\s*=', 'TrustServerCertificate='
Add-Type -AssemblyName System.Data
$connection = [System.Data.SqlClient.SqlConnection]::new($ConnectionString)
$transaction = $null
try {
    $connection.Open()
    $check = $connection.CreateCommand()
    $check.CommandText = 'SELECT (SELECT COUNT_BIG(*) FROM dbo.[Order]) + (SELECT COUNT_BIG(*) FROM dbo.Product);'
    $count = [long]$check.ExecuteScalar()
    $check.Dispose()
    if ($count -ne 0) { throw 'Seed requires a fresh installation with no products or orders. Do not run on a store in use.' }
    $transaction = $connection.BeginTransaction()
    $names = @(Get-ChildItem (Join-Path $PSScriptRoot 'tick-seed') -Filter '*.sql' |
        ForEach-Object { if ($_.Name -match '^\d+-([A-Za-z_]+)') { $Matches[1] } } |
        Where-Object { $_ -ne 'Settings' } | Sort-Object -Unique)
    $quotedNames = ($names | ForEach-Object { "N'$_'" }) -join ','
    $fk = $connection.CreateCommand()
    $fk.Transaction = $transaction
    $fk.CommandText = "SELECT 'ALTER TABLE '+QUOTENAME(SCHEMA_NAME(t.schema_id))+'.'+QUOTENAME(t.name)+' NOCHECK CONSTRAINT '+QUOTENAME(f.name)+';', " +
        " 'ALTER TABLE '+QUOTENAME(SCHEMA_NAME(t.schema_id))+'.'+QUOTENAME(t.name)+CASE WHEN f.is_not_trusted=0 THEN ' WITH CHECK CHECK' ELSE ' CHECK' END+' CONSTRAINT '+QUOTENAME(f.name)+';' " +
        "FROM sys.foreign_keys f JOIN sys.tables t ON t.object_id=f.parent_object_id " +
        "WHERE f.is_disabled=0 AND f.referenced_object_id IN (SELECT object_id FROM sys.tables WHERE name IN ($quotedNames));"
    $reader = $fk.ExecuteReader()
    $disable = @(); $restore = @()
    try { while ($reader.Read()) { $disable += $reader.GetString(0); $restore += $reader.GetString(1) } }
    finally { $reader.Dispose(); $fk.Dispose() }
    function Run-SeedCommand([string]$sql) {
        $cmd = $connection.CreateCommand()
        $cmd.Transaction = $transaction
        $cmd.CommandTimeout = 600
        try { $cmd.CommandText = $sql; [void]$cmd.ExecuteNonQuery() } finally { $cmd.Dispose() }
    }
    foreach ($sql in $disable) { Run-SeedCommand $sql }
    foreach ($file in (Get-ChildItem (Join-Path $PSScriptRoot 'tick-seed') -Filter '*.sql' | Sort-Object Name)) {
        $command = $connection.CreateCommand()
        $command.Transaction = $transaction
        $command.CommandTimeout = 600
        try {
            $command.CommandText = [IO.File]::ReadAllText($file.FullName)
            [void]$command.ExecuteNonQuery()
            Write-Host "Applied $($file.Name)"
        } finally { $command.Dispose() }
    }
    foreach ($sql in $restore) { Run-SeedCommand $sql }
    $transaction.Commit()
    Write-Host 'TICK catalog, language resources, offers and theme settings are ready. Restart the website.'
} catch {
    if ($transaction) { try { $transaction.Rollback() } catch {} }
    throw
} finally {
    if ($transaction) { $transaction.Dispose() }
    $connection.Dispose()
}
