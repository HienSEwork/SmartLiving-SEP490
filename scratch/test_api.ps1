$loginRes = Invoke-RestMethod -Uri 'http://localhost:8089/api/v1/auth/login' -Method POST -InFile 'scratch/test_login_resident.json' -ContentType 'application/json'
$token = $loginRes.data.accessToken
$headers = @{ Authorization = "Bearer $token" }
$me = Invoke-RestMethod -Uri 'http://localhost:8089/api/v1/profile' -Method GET -Headers $headers
Write-Host "User ID:" $me.data.id
Write-Host "Display Name:" $me.data.displayName
Write-Host "Email:" $me.data.email
Write-Host "Phone:" $me.data.phone
Write-Host "Address:" $me.data.address
Write-Host "Gender:" $me.data.gender
Write-Host "Date of Birth:" $me.data.dateOfBirth
