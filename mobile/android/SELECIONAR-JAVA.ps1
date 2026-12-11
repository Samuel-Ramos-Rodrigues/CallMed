param([Parameter(Mandatory=$true)][string]$OutputFile)
$ErrorActionPreference = 'Stop'
try {
    $candidates = @($env:CALLMED_JAVA_HOME, $env:JAVA_HOME, "$env:ProgramFiles\Android\Android Studio\jbr", "$env:LOCALAPPDATA\Programs\Android Studio\jbr")
    $roots = @("$env:ProgramFiles\Eclipse Adoptium", "$env:ProgramFiles\Java", "$env:ProgramFiles\Microsoft", "$env:USERPROFILE\.jdks", "$env:ProgramFiles\Amazon Corretto", "$env:ProgramFiles\BellSoft", "$env:ProgramFiles\Zulu", "$env:LOCALAPPDATA\Programs\Eclipse Adoptium")
    foreach ($root in $roots) {
        if (Test-Path -LiteralPath $root -PathType Container) {
            $candidates += @(Get-ChildItem -LiteralPath $root -Directory -ErrorAction SilentlyContinue | ForEach-Object { $_.FullName })
        }
    }
    $candidates += @(Get-Command java.exe -All -ErrorAction SilentlyContinue | ForEach-Object { Split-Path (Split-Path $_.Source) })
    $valid = @()
    foreach ($raw in ($candidates | Where-Object { $_ } | Select-Object -Unique)) {
        $jdkHome = ([string]$raw).Trim().Trim('"').TrimEnd([char[]]@([char]92, [char]47))
        if ([string]::IsNullOrWhiteSpace($jdkHome)) { continue }
        if (!(Test-Path -LiteralPath (Join-Path $jdkHome 'bin\java.exe') -PathType Leaf) -or !(Test-Path -LiteralPath (Join-Path $jdkHome 'bin\javac.exe') -PathType Leaf)) { continue }
        $release = Join-Path $jdkHome 'release'
        if (!(Test-Path -LiteralPath $release -PathType Leaf)) { continue }
        $line = Get-Content -LiteralPath $release | Where-Object { $_ -match '^JAVA_VERSION="(\d+)' } | Select-Object -First 1
        if ($line -match '^JAVA_VERSION="(\d+)') {
            $major = [int]$Matches[1]
            if ($major -ge 17 -and $major -le 23) { $valid += [pscustomobject]@{ Home=$jdkHome; Major=$major } }
        }
    }
    foreach ($major in @(17,21,23,22,20,19,18)) {
        $selected = $valid | Where-Object { $_.Major -eq $major } | Select-Object -First 1
        if ($null -ne $selected -and -not [string]::IsNullOrWhiteSpace($selected.Home)) {
            [IO.File]::WriteAllText($OutputFile, ($selected.Home + "`r`n"), [Console]::InputEncoding)
            exit 0
        }
    }
    [Console]::Error.WriteLine('Nenhum JDK compativel encontrado (17 a 23).')
    exit 1
} catch {
    [Console]::Error.WriteLine($_.Exception.Message)
    exit 1
}
