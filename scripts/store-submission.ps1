param(
	[Parameter(Mandatory = $true)]
	[string]$PackagePath
)

$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"

$tenantId = $env:STORE_TENANT_ID
$clientId = $env:STORE_CLIENT_ID
$clientSecret = $env:STORE_CLIENT_SECRET
$applicationId = $env:STORE_APPLICATION_ID

if ([string]::IsNullOrWhiteSpace($tenantId) -or [string]::IsNullOrWhiteSpace($clientId) -or [string]::IsNullOrWhiteSpace($clientSecret) -or [string]::IsNullOrWhiteSpace($applicationId)) {
	throw "Store submission の環境変数が不足しています (STORE_TENANT_ID / STORE_CLIENT_ID / STORE_CLIENT_SECRET / STORE_APPLICATION_ID)"
}

if (-not (Test-Path $PackagePath)) {
	throw ".msixupload が見つかりません: $PackagePath"
}

$package = Get-Item $PackagePath
$packageName = $package.Name
$apiBase = "https://manage.devcenter.microsoft.com/v1.0/my/applications/$applicationId"
$submissionId = $null
$tempDir = Join-Path ([System.IO.Path]::GetTempPath()) ("naget-store-" + [System.Guid]::NewGuid().ToString("N"))

function Get-AccessToken {
	$body = @{
		grant_type = "client_credentials"
		client_id = $clientId
		client_secret = $clientSecret
		resource = "https://manage.devcenter.microsoft.com"
	}
	$response = Invoke-RestMethod -Method Post -Uri "https://login.microsoftonline.com/$tenantId/oauth2/token" -Body $body -ContentType "application/x-www-form-urlencoded"
	return $response.access_token
}

function Invoke-StoreApi {
	param(
		[Parameter(Mandatory = $true)][string]$Method,
		[Parameter(Mandatory = $true)][string]$Uri,
		[Parameter(Mandatory = $false)][object]$Body
	)
	$headers = @{ Authorization = "Bearer $token" }
	if ($null -eq $Body) {
		return Invoke-RestMethod -Method $Method -Uri $Uri -Headers $headers
	}
	return Invoke-RestMethod -Method $Method -Uri $Uri -Headers $headers -Body ($Body | ConvertTo-Json -Depth 20 -Compress) -ContentType "application/json"
}

try {
	New-Item -ItemType Directory -Force $tempDir | Out-Null

	$token = Get-AccessToken
	$app = Invoke-StoreApi -Method Get -Uri $apiBase

	if ($null -ne $app.pendingApplicationSubmission -and $null -ne $app.pendingApplicationSubmission.id) {
		throw "進行中の Store 申請があります (submission: $($app.pendingApplicationSubmission.id))。Partner Center で削除してから再実行してください。"
	}

	if ($null -eq $app.lastPublishedApplicationSubmission -or $null -eq $app.lastPublishedApplicationSubmission.id) {
		Write-Host "初回の Store 提出は手動で行ってください。API は 1 回以上公開済みの申請が必要です。" -ForegroundColor Yellow
		return
	}

	$submission = Invoke-StoreApi -Method Post -Uri "$apiBase/submissions"
	$submissionId = $submission.id
	$fileUploadUrl = $submission.fileUploadUrl
	$submission.PSObject.Properties.Remove("fileUploadUrl")

	$packages = @()
	foreach ($existing in @($submission.applicationPackages)) {
		if ($null -eq $existing) { continue }
		$packages += [pscustomobject]@{
			fileName = $existing.fileName
			fileStatus = "PendingDelete"
			minimumDirectXVersion = "None"
			minimumSystemRam = "None"
		}
	}
	$packages += [pscustomobject]@{
		fileName = $packageName
		fileStatus = "PendingUpload"
		minimumDirectXVersion = "None"
		minimumSystemRam = "None"
	}
	$submission.applicationPackages = $packages

	$null = Invoke-StoreApi -Method Put -Uri "$apiBase/submissions/$submissionId" -Body $submission
	Write-Host "申請ドラフトを作成しました: $submissionId" -ForegroundColor Cyan

	$uploadZip = Join-Path $tempDir "upload.zip"
	Compress-Archive -Path $package.FullName -DestinationPath $uploadZip -CompressionLevel NoCompression -Force
	Write-Host "パッケージをアップロードしています..." -ForegroundColor Cyan
	try {
		Invoke-WebRequest -Method Put -Uri $fileUploadUrl -InFile $uploadZip -TimeoutSec 1800 -Headers @{
			"x-ms-blob-type" = "BlockBlob"
			"x-ms-version" = "2023-11-03"
		} | Out-Null
	}
	catch {
		$pattern = [regex]::Escape($fileUploadUrl)
		$message = $_.Exception.Message -replace $pattern, "[upload-url]"
		throw "パッケージのアップロードに失敗しました: $message"
	}

	Write-Host "完了: https://partner.microsoft.com/dashboard/products/$applicationId/submissions/$submissionId" -ForegroundColor Green
	Write-Host "Partner Center で内容を確認して手動で提出してください。" -ForegroundColor Green
}
catch {
	if ($null -ne $submissionId) {
		try {
			$null = Invoke-StoreApi -Method Delete -Uri "$apiBase/submissions/$submissionId"
			Write-Host "作成した申請ドラフトを削除しました: $submissionId" -ForegroundColor Yellow
		}
		catch {
			Write-Host "申請ドラフトの削除に失敗しました: $submissionId" -ForegroundColor Yellow
		}
	}
	throw
}
finally {
	if (Test-Path $tempDir) {
		Remove-Item -Recurse -Force $tempDir
	}
}
