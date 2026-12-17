$carpeta = ".\bin\Debug\net10.0\evidencias\Videos"

Get-ChildItem $carpeta -Filter "*.webm" -Recurse |
    Sort-Object Name |
    ForEach-Object {
        Write-Host "Reproduciendo $($.Name)"
        Start-Process $.FullName -Wait
    }