param([Parameter(Mandatory=$true)][string]$GameDir)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
Add-Type -Path @((Join-Path $root 'src/PreviewLine.cs'), (Join-Path $root 'src/PreviewGesture.cs'), (Join-Path $PSScriptRoot 'LineTests.cs'))
Write-Output ("Path and axis checks passed: " + [LineTests]::Run())
$managed = Join-Path $GameDir 'OxygenNotIncluded_Data/Managed'
foreach ($name in 'UnityEngine.CoreModule','UnityEngine.UIModule','UnityEngine.UI','Assembly-CSharp-firstpass','Assembly-CSharp','0Harmony') {
    $null = [Reflection.Assembly]::LoadFrom((Join-Path $managed ($name + '.dll')))
}
$assembly = [Reflection.Assembly]::LoadFrom((Join-Path $root 'dist/PreviewBuild/PreviewBuild.dll'))
[Runtime.CompilerServices.RuntimeHelpers]::RunClassConstructor($assembly.GetType('PreviewBuild.Native', $true).TypeHandle)
$resolveTags = $assembly.GetType('PreviewBuild.ConstructionPreview', $true).GetMethod('ResolveConnectionTags', [Reflection.BindingFlags]'Static,NonPublic')
$tagArgs = [object[]]::new(2)
$ladder = [Tag]::new('LadderUnderConstruction')
$tagArgs[1] = $ladder
foreach ($configured in $null, [Tag[]]::new(0)) {
    $tagArgs[0] = $configured
    $result = $resolveTags.Invoke($null, $tagArgs)
    if ($null -eq $result -or $result.Length -ne 1 -or !$result[0].Equals($ladder)) {
        throw 'An uninitialized construction template did not resolve its prefab tag.'
    }
}
$configured = [Tag[]]@([Tag]::new('Ladder'))
$tagArgs[0] = $configured
if (![object]::ReferenceEquals($resolveTags.Invoke($null, $tagArgs), $configured)) {
    throw 'Explicit tile connection tags were not preserved.'
}
$tagArgs[0] = $null
$tagArgs[1] = [Tag]::Invalid
$result = $resolveTags.Invoke($null, $tagArgs)
if ($null -eq $result -or $result.Length -ne 0) {
    throw 'Tile connection tags could not be resolved safely without a prefab tag.'
}
Write-Output 'Construction template connection-tag checks passed.'
$neighbor = $assembly.GetType('PreviewBuild.ConstructionPreview', $true).GetMethod('NeighborCell', [Reflection.BindingFlags]'Static,NonPublic')
foreach ($case in @(
    @(4, -1, 0, -1), @(3, 1, 0, -1), @(2, 0, -1, -1), @(9, 0, 1, -1),
    @(5, 1, 0, 6), @(5, 0, -1, 1), @(5, 0, 1, 9), @(5, -1, 0, 4)
)) {
    $actual = $neighbor.Invoke($null, @($case[0], $case[1], $case[2], 4, 3))
    if ($actual -ne $case[3]) { throw "Neighbor lookup failed for $case" }
}
Write-Output 'Neighbor boundary checks passed.'
$patchCount = 0
foreach ($type in $assembly.GetTypes()) {
    $attr = $type.GetCustomAttributes($false) | Where-Object { $_.GetType().FullName -eq 'HarmonyLib.HarmonyPatch' }
    if (!$attr) { continue }
    $info = $attr.info
    $target = [HarmonyLib.AccessTools]::DeclaredMethod($info.declaringType, $info.methodName, $null, $null)
    if (!$target) { throw "Missing target for $type" }
    $hooks = $type.GetMethods([Reflection.BindingFlags]'Static,NonPublic,DeclaredOnly') | Where-Object { $_.Name -in 'Prefix','Postfix' }
    foreach ($hook in $hooks) {
        foreach ($param in $hook.GetParameters()) {
            $expected = if ($param.Name -eq '__instance') { $target.DeclaringType } else { $target.GetParameters()[[int]$param.Name.Substring(2)].ParameterType }
            $actual = $param.ParameterType
            if ($actual.IsByRef) { $actual = $actual.GetElementType() }
            if ($actual -ne $expected) { throw "Invalid hook parameter in $type" }
        }
    }
    $patchCount++
}
if ($patchCount -lt 1) { throw 'No patches found' }
Write-Output "All $patchCount Harmony targets, hook signatures and private game bindings resolved."
