# Test dosyasının yolunu al
param(
    [string]$FilePath = "test1_chatgpt.py"
)

# Dosya içeriğini oku
$codeContent = Get-Content -Path $FilePath -Raw

# JSON body oluştur - Sadece string içeriği gönderdiğimizden emin oluyoruz
$body = @{
    code = [string]$codeContent
} | ConvertTo-Json

# API'ye gönder
Write-Host "==================================================" -ForegroundColor Cyan
Write-Host "Test Dosyası: $FilePath" -ForegroundColor Yellow
Write-Host "Kod Uzunluğu: $($codeContent.Length) karakter" -ForegroundColor Yellow
Write-Host "==================================================" -ForegroundColor Cyan

$response = Invoke-RestMethod -Uri "http://localhost:8001/analyze" -Method Post -Body $body -ContentType "application/json"

# Sonucu göster
Write-Host ""
Write-Host "Final Score: $($response.final_score)%" -ForegroundColor Green
Write-Host "Label: $($response.label)" -ForegroundColor Green
Write-Host "Method: $($response.method)" -ForegroundColor Gray
Write-Host ""
Write-Host "CodeBERT:" -ForegroundColor Magenta
Write-Host "  Perplexity: $($response.codebert.perplexity)"
Write-Host "  AI Score: $($response.codebert.ai_score)%"
Write-Host "  Tokens: $($response.codebert.tokens)"
Write-Host "  Türkçe: $($response.codebert.is_turkish)"
Write-Host ""
Write-Host "HF Detector:" -ForegroundColor Magenta
Write-Host "  AI Score: $($response.detector.ai_score)%"
Write-Host "  Label: $($response.detector.detected_label)"
Write-Host "  Raw: $($response.detector.raw_score)"
Write-Host ""

# Tam JSON
Write-Host "==================================================" -ForegroundColor Cyan
Write-Host "TAM JSON:" -ForegroundColor Yellow
Write-Host "==================================================" -ForegroundColor Cyan
$response | ConvertTo-Json -Depth 5