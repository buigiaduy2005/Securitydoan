try {
    $response = Invoke-WebRequest -Uri "http://localhost:5000/api/chat/users" -Method Get
    Write-Host "Success: $($response.Content)"
}
catch {
    Write-Host "Error Code: $($_.Exception.Response.StatusCode)"
    $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
    $errorBody = $reader.ReadToEnd()
    Write-Host "Error Body: $errorBody"
}
