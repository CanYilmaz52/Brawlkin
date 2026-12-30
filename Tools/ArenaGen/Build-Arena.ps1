# Paints the arena background (1440x2560, 256 px per world unit) into
# Assets/_Game/Art/Arena/Arena_Main.png. Windows only (uses WPF), no installs needed.
#   powershell -NoProfile -File Tools\ArenaGen\Build-Arena.ps1
# Tweak colours, sizes and decoration spots in ArenaGen.cs, then run again.
# In Unity, run Brawlkin > Build Arena Mockup to see it with the units.
$ErrorActionPreference = 'Stop'
$out = Join-Path $PSScriptRoot '..\..\Assets\_Game\Art\Arena\Arena_Main.png'
Add-Type -AssemblyName PresentationCore, PresentationFramework, WindowsBase
Add-Type -TypeDefinition (Get-Content (Join-Path $PSScriptRoot 'ArenaGen.cs') -Raw) -ReferencedAssemblies PresentationCore, WindowsBase, PresentationFramework, System.Xaml
[ArenaGen]::Run([IO.Path]::GetFullPath($out))
"wrote $([IO.Path]::GetFullPath($out))"
