# Thu: 10 nguoi cung dat PHONG CUOI CUNG mot luc. Dung: chi 1 don duoc tao (201), 9 don bi 409.
# Chay: powershell -ExecutionPolicy Bypass -File .\cong_cu\thu_dat_dong_thoi.ps1
param([string]$Url = "http://localhost:5000", [string]$Email = "admin@hotel.local")
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Net.Http

$mk = Read-Host "Mat khau $Email" -AsSecureString
$mk = [System.Net.NetworkCredential]::new("", $mk).Password

function Goi($duong, $body) {
    Invoke-RestMethod -Method Post -Uri "$Url$duong" -Headers $script:dau -ContentType "application/json; charset=utf-8" `
        -Body ([System.Text.Encoding]::UTF8.GetBytes(($body | ConvertTo-Json -Depth 5)))
}

$script:dau = @{}
$token = (Goi "/api/auth/dang-nhap" @{ email = $Email; matKhau = $mk }).accessToken
$script:dau = @{ Authorization = "Bearer $token" }

# Tao mot loai phong chi co dung 1 phong
$so = Get-Date -Format "HHmmss"
$loai = Goi "/api/loai-phong" @{ ten = "Thu dong thoi $so"; soNguoiLonToiDa = 2; giaCoBan = 500000 }
$phong = Goi "/api/phong" @{ soPhong = "X$so"; tang = 7; loaiPhongId = $loai.id }

$nhan = (Get-Date).AddDays(45).ToString("yyyy-MM-dd")
$tra = (Get-Date).AddDays(46).ToString("yyyy-MM-dd")

$http = New-Object System.Net.Http.HttpClient
$http.DefaultRequestHeaders.Add("Authorization", "Bearer $token")
[System.Net.ServicePointManager]::DefaultConnectionLimit = 20

$dangChay = foreach ($i in 1..10) {
    $json = @{
        khachHang = @{ hoTen = "Khach dong thoi $i"; soDienThoai = "09000000$i" }
        kenhId = 1; kieuDat = "TheoDem"; soNguoiLon = 1
        ngayNhanPhong = "${nhan}T14:00:00+07:00"; ngayTraPhong = "${tra}T12:00:00+07:00"
        cacPhong = @(@{ loaiPhongId = $loai.id })
    } | ConvertTo-Json -Depth 5
    $noiDung = New-Object System.Net.Http.StringContent($json, [System.Text.Encoding]::UTF8, "application/json")
    $http.PostAsync("$Url/api/dat-phong", $noiDung)   # gui ngay, chua cho ket qua
}

$ma = foreach ($t in $dangChay) { [int]$t.Result.StatusCode }
$ma | Group-Object | ForEach-Object { "HTTP $($_.Name): $($_.Count) request" }

if (@($ma | Where-Object { $_ -eq 201 }).Count -eq 1 -and @($ma | Where-Object { $_ -eq 409 }).Count -eq 9) {
    Write-Host "DAT: chi mot nguoi giu duoc phong cuoi cung." -ForegroundColor Green
} else {
    Write-Host "CHUA DAT: gui ket qua tren va log cua api de kiem tra." -ForegroundColor Red
}
Write-Host "Don thu nam trong loai phong '$($loai.ten)' (huy/xoa sau neu muon)."
