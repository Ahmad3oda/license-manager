#!/bin/bash
PORT=5166
# Kill LicenseManager.exe to prevent file lock issues
taskkill //F //IM LicenseManager.exe //T 2>/dev/null
echo "Killed LicenseManager.exe processes (if any)."

# Use netstat to find the process ID listening on the port
PID=$(netstat -ano | grep LISTENING | grep ":$PORT" | awk '{print $5}')

if [ -z "$PID" ]; then
    echo "No process is running on port $PORT."
else
    echo "Killing process(es) on port $PORT: $PID"
    taskkill //PID $PID //F
    echo "Port $PORT cleared."
fi
