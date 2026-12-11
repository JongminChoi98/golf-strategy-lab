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
        if ($line -notmatch 'GSL_(STATE|RESULT|LABEL|PROP|VECTOR)\|[^\r\n]+') { continue }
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
# The tests independently validate record counts from the physics events. Keep archived v0.2 logs readable.
$reference = $sets.NET
$presets = @('Baseline','HighArc','Putt')
$extended = $reference.ContainsKey('Baseline/Summary/0/surfaces')
if ($extended) {
    foreach ($lie in 'Fairway','Rough','BareGround') {
        foreach ($shot in 'Putting','BumpAndRun','Pitch','Lob') { $presets += "$lie.$shot" }
    }
    $presets += 'Zero','Outside.BumpAndRun','Outside.Pitch','Outside.Lob','MixedImpacts','SlideReverse','GreenPutt','RollCross','NeutralCross','UniformCross'
    foreach ($source in @($netOutput,$unityOutput,(Get-Content -LiteralPath $DeviceLog -Raw -Encoding UTF8))) {
        if ($source -notmatch 'GSL_GRID inside=297 outside=3 total=300\b') { throw 'Missing or failed 300-case grid' }
    }
}
$observed = @($reference.Keys | ForEach-Object { $_.Split('/')[0] } | Sort-Object -Unique)
if (Compare-Object $presets $observed) { throw 'Unexpected set of reference cases' }
foreach ($preset in $presets) {
    foreach ($mode in 'Summary','Trajectory') {
        foreach ($repeat in 0,1) {
            $prefix = "$preset/$mode/$repeat/"
            $result = $reference[$prefix+'result']
            if (!$result) { throw "Missing reference $prefix" }
            $names = @('initial','ground','rolling','translationStop','final')
            for ($i=0; $i -lt [int]$result[5]; $i++) {
                $names += "impact$i.before","impact$i.after"
                if ($extended) { $names += "hit$i" }
            }
            if ([int]$result[5] -gt 0) { $names += 'first' }
            if ($extended) {
                $names += 'displacement','surfaces'
                $label = $reference[$prefix+'surfaces']
                if (!$label) { throw "Missing surface labels $prefix" }
                for ($i=0; $i -lt [int]$label[-1]; $i++) {
                    $pieces = @($reference.Keys | Where-Object { $_ -like "$($prefix)piece$i.*" -and $reference[$_][0] -eq 'GSL_PROP' })
                    if ($pieces.Count -ne 1) { throw "Missing or ambiguous section $prefix $i" }
                    $piece = $pieces[0].Substring($prefix.Length)
                    $names += $piece,($piece+'.start'),($piece+'.end')
                }
            }
            foreach ($name in $names) {
                if (!$reference.ContainsKey($prefix+$name)) { throw "Missing reference $prefix$name" }
            }
            if ($mode -eq 'Trajectory' -and !($reference.Keys -like "$($prefix)mid*.Rest")) { throw "Missing playback end $prefix" }
        }
    }
}
foreach ($platform in $sets.Keys) {
    $set = $sets[$platform]
    if ($set.Count -ne $reference.Count) { throw "$platform has $($set.Count) records" }
    if ($extended) {
        foreach ($event in 'initial','ground','rolling','translationStop','final','displacement') {
            $a = $set["UniformCross/Summary/0/$event"]
            $b = $set["NeutralCross/Summary/0/$event"]
            if (!$a -or !$b) { throw "Missing uniform control on $platform" }
            if ($event -eq 'displacement') {
                foreach ($i in 5,8,11) { if ((Norm $a $b $i) -gt 1e-4) { throw "$platform neutral displacement" } }
            } elseif ([Math]::Abs((Number $a[5])-(Number $b[5])) -gt 1e-4 -or
                (Norm $a $b 6) -gt 1e-4 -or (Norm $a $b 9) -gt 1e-4 -or (Norm $a $b 12) -gt 1e-3) {
                throw "$platform neutral boundary changed $event"
            }
        }
    }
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
    foreach ($preset in $presets) {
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
            if ($a.Length -ne $b.Length -or $a[0] -ne $b[0]) { throw "Schema mismatch $key" }
            if ($a[0] -eq 'GSL_LABEL') {
                if (($a[5..($a.Length-1)] -join '|') -cne ($b[5..($b.Length-1)] -join '|')) { throw "Surface labels differ $pair/$key" }
                continue
            }
            if ($a[0] -eq 'GSL_PROP') {
                if ($a[5] -cne $b[5]) { throw "Applied surface differs $pair/$key" }
                for ($i=6; $i -lt $a.Length; $i++) {
                    if ((Number $a[$i]) -ne (Number $b[$i])) { throw "Applied coefficient differs $pair/$key" }
                }
                continue
            }
            if ($a[0] -eq 'GSL_VECTOR') {
                foreach ($i in 5,8,11) { $p = [Math]::Max($p,(Norm $a $b $i)) }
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
