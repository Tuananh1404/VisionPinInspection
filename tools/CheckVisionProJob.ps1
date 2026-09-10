param(
    [Parameter(Mandatory = $true)]
    [string]$JobPath
)

$ErrorActionPreference = "Stop"

Add-Type -Path "C:\Program Files\Cognex\VisionPro\ReferencedAssemblies\Cognex.VisionPro.dll"
Add-Type -Path "C:\Program Files\Cognex\VisionPro\ReferencedAssemblies\Cognex.VisionPro.Core.dll"
Add-Type -Path "C:\Program Files\Cognex\VisionPro\ReferencedAssemblies\Cognex.VisionPro.ToolGroup.dll"

$loadedObject = [Cognex.VisionPro.CogSerializer]::LoadObjectFromFile($JobPath)

Write-Host "Loaded type: $($loadedObject.GetType().FullName)"

$toolBlock = $loadedObject -as [Cognex.VisionPro.ToolBlock.CogToolBlock]
if ($null -eq $toolBlock) {
    Write-Host "NOT_TOOLBLOCK"
    exit 0
}

Write-Host "ToolBlock name: $($toolBlock.Name)"

Write-Host "Inputs count: $($toolBlock.Inputs.Count)"
for ($i = 0; $i -lt $toolBlock.Inputs.Count; $i++) {
    $inputTerminal = $toolBlock.Inputs[$i]
    Write-Host "INPUT[$i] Name=$($inputTerminal.Name) Type=$($inputTerminal.ValueType) Value=$($inputTerminal.Value)"
}

Write-Host "Outputs count: $($toolBlock.Outputs.Count)"
for ($i = 0; $i -lt $toolBlock.Outputs.Count; $i++) {
    $outputTerminal = $toolBlock.Outputs[$i]
    Write-Host "OUTPUT[$i] Name=$($outputTerminal.Name) Type=$($outputTerminal.ValueType) Value=$($outputTerminal.Value)"
}

Write-Host "Tools count: $($toolBlock.Tools.Count)"
for ($i = 0; $i -lt $toolBlock.Tools.Count; $i++) {
    $tool = $toolBlock.Tools[$i]
    Write-Host "TOOL[$i] Name=$($tool.Name) Type=$($tool.GetType().FullName)"
}
