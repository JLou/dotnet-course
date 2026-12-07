[CmdletBinding()]
param(
    [ValidateSet('win-x64', 'win-arm64')]
    [string] $Runtime = 'win-x64',
    [ValidateRange(1024, 65535)]
    [int] $Port = 5188
)

& "$PSScriptRoot\run-api.ps1" -Mode Jit -Runtime $Runtime -Port $Port
