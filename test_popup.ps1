# Define the pipe name
$pipeName = "UsbBlockingServicePipe"

# Function to send message as SERVER
function Send-Notification-Server {
    param (
        [string]$Title,
        [string]$Message,
        [int]$Type
    )
    
    $payload = @{
        Title      = $Title
        Message    = $Message
        Type       = $Type
        DurationMs = 5000
    } | ConvertTo-Json -Compress

    Write-Host "Creating NamedPipeServerStream '$pipeName'..."
    try {
        # Create Server Pipe
        # PipeDirection.Out means Server writes, Client reads
        $pipeServer = New-Object System.IO.Pipes.NamedPipeServerStream($pipeName, [System.IO.Pipes.PipeDirection]::Out)

        Write-Host "Waiting for connection (UsbTrayApp to connect)..."
        $pipeServer.WaitForConnection()
        Write-Host "Client connected!"

        $writer = New-Object System.IO.StreamWriter($pipeServer)
        $writer.AutoFlush = $true
        
        Write-Host "Sending payload: $payload"
        $writer.Write($payload)
        
        # Give client time to read
        Start-Sleep -Milliseconds 500
        
        $pipeServer.Close()
        $pipeServer.Dispose()
        Write-Host "Message sent and pipe closed."
    }
    catch {
        Write-Host "Error: $_"
    }
}

Write-Host "--- TEST 1: BLOCKED (WARNING) ---"
Send-Notification-Server -Title "❌ Cảnh báo Bảo mật" -Message "Phát hiện USB lạ!`nThiết bị đã bị CHẶN.`nVui lòng liên hệ Admin." -Type 1

Start-Sleep -Seconds 2

Write-Host "--- TEST 2: ALLOWED (SUCCESS) ---"
Send-Notification-Server -Title "✅ USB ĐÃ ĐƯỢC CẤP QUYỀN" -Message "Thiết bị USB đã được phê duyệt.`nSử dụng bình thường." -Type 3
