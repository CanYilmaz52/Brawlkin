# Paints the damage-number glyphs from Assets/_Game/Art/Fonts/LilitaOne-Regular.ttf
# into Assets/_Game/Art/Fonts/DamageDigits/. Windows only (uses WPF).
#   powershell -NoProfile -File Tools\FxGen\Build-Digits.ps1
$ErrorActionPreference = 'Stop'
$fonts = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\Assets\_Game\Art\Fonts'))
Add-Type -AssemblyName PresentationCore, PresentationFramework, WindowsBase
Add-Type -TypeDefinition (Get-Content (Join-Path $PSScriptRoot 'DigitGen.cs') -Raw) -ReferencedAssemblies PresentationCore, WindowsBase, PresentationFramework, System.Xaml
[DigitGen]::Run((Join-Path $fonts 'LilitaOne-Regular.ttf'), (Join-Path $fonts 'DamageDigits'))
"wrote digits to $fonts\DamageDigits"
