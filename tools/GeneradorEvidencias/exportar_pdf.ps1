<#
.SYNOPSIS
    Abre el documento de evidencias en Word, actualiza el índice y los campos, lo guarda y lo
    exporta a PDF junto a él. Uso: .\exportar_pdf.ps1 -Docx <ruta del .docx>
#>
param([Parameter(Mandatory = $true)][string]$Docx)

$ruta = (Resolve-Path $Docx).Path
$pdf = [System.IO.Path]::ChangeExtension($ruta, '.pdf')
$word = New-Object -ComObject Word.Application
$word.Visible = $false
$word.DisplayAlerts = 0
try {
    $doc = $word.Documents.Open($ruta)
    $doc.Repaginate()
    foreach ($indice in $doc.TablesOfContents) { $indice.Update() }
    $doc.Fields.Update() | Out-Null
    foreach ($indice in $doc.TablesOfContents) { $indice.UpdatePageNumbers() }
    $doc.Save()
    # 17 = wdExportFormatPDF; 0 = optimizar para impresión; 1 = crear marcadores desde los títulos
    $doc.ExportAsFixedFormat($pdf, 17, $false, 0, 0, 1, 1, 0, $true, $true, 1)
    $doc.Close($false)
    Write-Output "PDF generado: $pdf"
}
finally {
    $word.Quit()
    [System.Runtime.InteropServices.Marshal]::ReleaseComObject($word) | Out-Null
}
