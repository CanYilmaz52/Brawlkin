# Paints the battle effect flipbooks into Assets/_Game/Art/Fx/<Effect>/.
# Windows only (uses WPF), no installs needed.
#   powershell -NoProfile -File Tools\FxGen\Build-Fx.ps1
#   powershell -NoProfile -File Tools\FxGen\Build-Fx.ps1 -SheetDir <folder>   # also writes one strip per effect
# Then in Unity: Brawlkin > Build Effects (or Build Arena Mockup, which builds them when missing).
param([string]$SheetDir = '')
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\Assets\_Game\Art\Fx'))
Add-Type -AssemblyName PresentationCore, PresentationFramework, WindowsBase
Add-Type -TypeDefinition (Get-Content (Join-Path $PSScriptRoot 'FxGen.cs') -Raw) -ReferencedAssemblies PresentationCore, WindowsBase, PresentationFramework, System.Xaml
[FxGen]::Run($root)
"wrote effects to $root"
if ($SheetDir) {
  New-Item -ItemType Directory -Force $SheetDir | Out-Null
  foreach ($fx in Get-ChildItem $root -Directory) { [FxGen]::Sheet($root, $fx.Name, (Join-Path $SheetDir "$($fx.Name)_sheet.png")) }
  "wrote sheets to $SheetDir"
}
