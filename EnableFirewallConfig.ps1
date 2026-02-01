Write-Host "Adding Firewall Rules..."
netsh advfirewall firewall add rule name="Allow_React_Frontend" dir=in action=allow protocol=TCP localport=5173
netsh advfirewall firewall add rule name="Allow_Dotnet_Backend" dir=in action=allow protocol=TCP localport=5000, 5001
Write-Host "Success! Rules added."
Start-Sleep -Seconds 5
