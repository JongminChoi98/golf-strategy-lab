param(
    [Parameter(Mandatory)] [string] $Trx,
    [Parameter(Mandatory)] [string] $EditorXml,
    [Parameter(Mandatory)] [string] $DeviceLog
)
$ErrorActionPreference = 'Stop'
$culture = [Globalization.CultureInfo]::InvariantCulture

function Rows([string[]]$lines) {
    $rows = @{}
    foreach ($line in $lines) {
        if ($line -notmatch 'GSL_(STATE|RESULT)\|[^\r\n]+') { continue }
        $v = $Matches[0].Trim().Split('|')
        $name = if ($v[0] -eq 'GSL_RESULT') { 'result' } else { $v[4] }
        $key = "$($v[1])/$($v[2])/$($v[3])/$name"
        if ($rows.ContainsKey($key)) { throw "Duplicate measurement $key" }
        $rows[$key] = $v
    }
    return $rows
}
function Number([string]$text) {
    $x = [double]::Parse($text, $culture)
    if ([double]::IsNaN($x) -or [double]::IsInfinity($x)) { throw "Nonfinite value $text" }
    return $x
}
function Norm($a,$b,[int]$k) {
    $sum = 0.0
    for ($i = $k; $i -lt $k + 3; $i++) {
        $d = (Number $a[$i]) - (Number $b[$i])
        $sum += $d * $d
    }
    return [Math]::Sqrt($sum)
}
[xml]$trxData = Get-Content -LiteralPath $Trx -Raw -Encoding UTF8
[xml]$xmlData = Get-Content -LiteralPath $EditorXml -Raw -Encoding UTF8
$test = 'EmitRepeatablePlatformReference'
$netOutput = ($trxData.TestRun.Results.UnitTestResult | Where-Object testName -eq $test).Output.StdOut
$unityOutput = $xmlData.SelectSingleNode("//test-case[@name='$test']/output").InnerText
$sets = [ordered]@{
    NET = Rows ($netOutput -split '\r?\n')
    Editor = Rows ($unityOutput -split '\r?\n')
    Android = Rows (Get-Content -LiteralPath $DeviceLog -Encoding UTF8)
}
# Three presets x two repeats, including trajectory-only midpoints. Reject missing or extra records.
$reference = $sets.NET
if ($reference.Count -ne 154) { throw "Incomplete reference: $($reference.Count) records" }
foreach ($platform in $sets.Keys) {
    $set = $sets[$platform]
    if ($set.Count -ne $reference.Count) { throw "$platform has $($set.Count) records" }
    foreach ($key in $reference.Keys) {
        if (!$set.ContainsKey($key)) { throw "Missing $platform/$key" }
        $a = $set[$key]
        $repeatKey = $key.Replace('/1/', '/0/')
        if (($a[4..($a.Length-1)] -join '|') -cne ($set[$repeatKey][4..($a.Length-1)] -join '|')) {
            throw "Repeat mismatch $platform/$key"
        }
        if ($key.Contains('/Summary/')) {
            $other = $set[$key.Replace('/Summary/', '/Trajectory/')]
            $last = if ($key.EndsWith('/result')) { 8 } else { $a.Length - 1 }
            if (($a[4..$last] -join '|') -cne ($other[4..$last] -join '|')) { throw "Mode mismatch $platform/$key" }
        }
    }
}
foreach ($pair in @('NET/Editor', 'NET/Android', 'Editor/Android')) {
    $left,$right = $pair.Split('/')
    foreach ($preset in 'Baseline','HighArc','Putt') {
        $p = $v = $w = $t = 0.0
        $count = 0
        foreach ($key in $reference.Keys) {
            if (!$key.StartsWith("$preset/")) { continue }
            $a = $sets[$left][$key]; $b = $sets[$right][$key]
            if ($key.EndsWith('/result')) {
                if ($a[4] -ne $b[4] -or $a[5] -ne $b[5]) { throw "Status/impact mismatch $pair/$key" }
                $t = [Math]::Max($t,[Math]::Abs((Number $a[7]) - (Number $b[7])))
                if ([Math]::Abs((Number $a[6]) - (Number $b[6])) -gt 1e-4) { throw "Carry mismatch $pair/$key" }
                continue
            }
            $count++
            $t = [Math]::Max($t,[Math]::Abs((Number $a[5]) - (Number $b[5])))
            $p = [Math]::Max($p,(Norm $a $b 6))
            $v = [Math]::Max($v,(Norm $a $b 9))
            $w = [Math]::Max($w,(Norm $a $b 12))
        }
        if ($p -gt 1e-4 -or $v -gt 1e-4 -or $w -gt 1e-3 -or $t -gt 1e-4) {throw "Tolerance exceeded $pair/$preset p=$p v=$v w=$w t=$t"}
        [pscustomobject]@{Pair=$pair;Preset=$preset;States=$count;MaxPosition=$p;MaxVelocity=$v;MaxSpin=$w;MaxTime=$t}
    }
}
