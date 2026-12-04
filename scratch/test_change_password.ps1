$loginRes = Invoke-RestMethod -Uri 'http://localhost:8089/api/v1/auth/login' -Method POST -InFile 'scratch/test_login_unverified.json' -ContentType 'application/json'
$token = $loginRes.data.accessToken
$headers = @{ Authorization = "Bearer $token" }

Write-Host "1. Testing Same Password (PASSWORD_UNCHANGED)..."
try {
    $body = @{ currentPassword = $env:SEED_PASSWORD; newPassword = $env:SEED_PASSWORD; confirmPassword = $env:SEED_PASSWORD } | ConvertTo-Json
    Invoke-RestMethod -Uri 'http://localhost:8089/api/v1/auth/password/change' -Method PUT -Headers $headers -Body $body -ContentType 'application/json'
    Write-Host "FAILED: Should have rejected same password."
} catch {
    Write-Host "PASSED: Rejected with error code:" $_.Exception.Response.StatusCode
}

Write-Host "2. Testing Wrong Current Password (INVALID_CURRENT_PASSWORD)..."
try {
    $body = @{ currentPassword = "WrongPassword999"; newPassword = "NewPassword@123"; confirmPassword = "NewPassword@123" } | ConvertTo-Json
    Invoke-RestMethod -Uri 'http://localhost:8089/api/v1/auth/password/change' -Method PUT -Headers $headers -Body $body -ContentType 'application/json'
    Write-Host "FAILED: Should have rejected wrong current password."
} catch {
    Write-Host "PASSED: Rejected with error code:" $_.Exception.Response.StatusCode
}

Write-Host "3. Testing Valid Password Change..."
$body = @{ currentPassword = $env:SEED_PASSWORD; newPassword = "NewPassword@456"; confirmPassword = "NewPassword@456" } | ConvertTo-Json
$changeRes = Invoke-RestMethod -Uri 'http://localhost:8089/api/v1/auth/password/change' -Method PUT -Headers $headers -Body $body -ContentType 'application/json'
Write-Host "PASSED: Password changed! New Token received:" ($changeRes.data.accessToken.Length -gt 20)

Write-Host "4. Testing Login with New Password..."
$newLoginBody = @{ email = "unverified@smartliving.local"; password = "NewPassword@456" } | ConvertTo-Json
$newLoginRes = Invoke-RestMethod -Uri 'http://localhost:8089/api/v1/auth/login' -Method POST -Body $newLoginBody -ContentType 'application/json'
Write-Host "PASSED: Login with new password succeeded! User:" $newLoginRes.data.user.email

# Revert password back to the seed password so demo remains standard
$revertToken = $newLoginRes.data.accessToken
$revertHeaders = @{ Authorization = "Bearer $revertToken" }
$revertBody = @{ currentPassword = "NewPassword@456"; newPassword = $env:SEED_PASSWORD; confirmPassword = $env:SEED_PASSWORD } | ConvertTo-Json
Invoke-RestMethod -Uri 'http://localhost:8089/api/v1/auth/password/change' -Method PUT -Headers $revertHeaders -Body $revertBody -ContentType 'application/json' | Out-Null
Write-Host "Restored password back to the seed password."
