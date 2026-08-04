# Backend Process Termination Fixes

## Problem
The Eiphorus_Airlines.exe process was not terminating properly when stopping debugging in Visual Studio, causing "port already in use" errors on subsequent runs.

## Solutions Implemented

### 1. **Disabled Hot Reload** (`launchSettings.json`)
- Added `"hotReloadEnabled": false` to the http profile
- Hot Reload can sometimes prevent proper process termination

### 2. **Added Graceful Shutdown Handling** (`Program.cs`)
- Registered application lifetime events to ensure proper cleanup
- Logs shutdown events for debugging purposes

### 3. **Server Garbage Collection** (`Eiphorus_Airlines.csproj`)
- Enabled `ServerGarbageCollection` for better resource management
- Helps ensure faster cleanup of managed resources

### 4. **Pre-Build Cleanup** (`Eiphorus_Airlines.csproj`)
- Added a `KillOrphanedProcesses` MSBuild target that runs before each build
- Automatically kills any orphaned Eiphorus_Airlines.exe processes
- Uses `IgnoreExitCode="true"` to prevent build failures if no process exists

## How to Use

### Starting the Application
1. Press **F5** in Visual Studio
2. The pre-build event will automatically kill any orphaned processes
3. A fresh instance will start on port 5123

### Stopping the Application
1. Press **Shift+F5** or click "Stop Debugging" in Visual Studio
2. The application should terminate cleanly
3. If processes still remain, the next build will clean them up automatically

## Manual Cleanup (if needed)
If you need to manually kill orphaned processes:

```powershell
taskkill /F /IM Eiphorus_Airlines.exe /T
```

Or run the provided batch script:
```cmd
kill-orphaned-processes.bat
```

## Verification
To verify no orphaned processes remain:

```powershell
Get-Process | Where-Object {$_.ProcessName -eq "Eiphorus_Airlines"}
```

This should return empty after stopping debugging.

## Technical Details

### Why This Happens
- ASP.NET Core applications sometimes don't respond to SIGTERM signals properly
- Background services (like `SeatHoldCleanupService`) can delay shutdown
- Visual Studio's process termination may timeout before the app fully stops
- Hot Reload keeps additional processes alive

### How the Fix Works
1. **Hot Reload Disabled**: Eliminates extra process overhead
2. **Graceful Shutdown**: Ensures all hosted services receive cancellation tokens
3. **Pre-Build Cleanup**: Guarantees a clean slate before each run
4. **Server GC**: Faster memory cleanup during shutdown

## Files Modified
- `Properties/launchSettings.json` - Disabled hot reload
- `Program.cs` - Added shutdown event handlers  
- `Eiphorus_Airlines.csproj` - Added server GC and pre-build cleanup
- `kill-orphaned-processes.bat` - Manual cleanup script (new)
