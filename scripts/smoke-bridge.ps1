Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$appPath = Join-Path $repoRoot 'src\CopilotIsland.App\bin\Debug\net10.0-windows\CopilotIsland.App.exe'
$bridgePath = Join-Path $repoRoot 'src\CopilotIsland.Bridge\bin\Debug\net10.0\CopilotIsland.Bridge.exe'

if (-not (Test-Path -LiteralPath $appPath)) {
    throw "Missing app executable: $appPath. Run 'dotnet build CopilotIsland.slnx' first."
}

if (-not (Test-Path -LiteralPath $bridgePath)) {
    throw "Missing bridge executable: $bridgePath. Run 'dotnet build CopilotIsland.slnx' first."
}

$existingProcesses = Get-Process CopilotIsland.App, CopilotIsland.Bridge -ErrorAction SilentlyContinue
if ($null -ne $existingProcesses) {
    $processSummary = ($existingProcesses | ForEach-Object { "$($_.ProcessName):$($_.Id)" }) -join ', '
    throw "Bridge smoke requires exclusive access to the shared Named Pipe. Stop existing CopilotIsland processes first: $processSummary"
}

Add-Type @'
using System;
using System.Runtime.InteropServices;

public static class CopilotIslandBridgeSmokeWindowProbe
{
    public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll")]
    public static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    public static int CountVisibleWindows(int processId)
    {
        var count = 0;
        EnumWindows((hWnd, lParam) =>
        {
            if (IsWindowVisible(hWnd))
            {
                uint windowProcessId;
                GetWindowThreadProcessId(hWnd, out windowProcessId);
                if (windowProcessId == (uint)processId)
                {
                    count++;
                }
            }

            return true;
        }, IntPtr.Zero);

        return count;
    }
}
'@

function Read-TrimmedFile {
    param([Parameter(Mandatory = $true)][string]$Path)

    if (-not (Test-Path -LiteralPath $Path)) {
        return ''
    }

    $text = Get-Content -Raw -LiteralPath $Path
    if ($null -eq $text) {
        return ''
    }

    return $text.Trim()
}

function Start-BridgeProcess {
    param(
        [Parameter(Mandatory = $true)][string[]]$Arguments,
        [Parameter(Mandatory = $true)][string]$OutputPath,
        [Parameter(Mandatory = $true)][string]$ErrorPath
    )

    Remove-Item -LiteralPath $OutputPath, $ErrorPath -ErrorAction SilentlyContinue

    $startInfo = [System.Diagnostics.ProcessStartInfo]::new()
    $startInfo.FileName = $bridgePath
    $startInfo.UseShellExecute = $false
    $startInfo.RedirectStandardOutput = $true
    $startInfo.RedirectStandardError = $true
    $startInfo.Arguments = ($Arguments | ForEach-Object {
        if ($_ -match '[\s"]') {
            '"' + ($_ -replace '"', '\"') + '"'
        }
        else {
            $_
        }
    }) -join ' '

    $process = [System.Diagnostics.Process]::new()
    $process.StartInfo = $startInfo
    $process.Start() | Out-Null
    $process | Add-Member -NotePropertyName CopilotIslandStdOutPath -NotePropertyValue $OutputPath
    $process | Add-Member -NotePropertyName CopilotIslandStdErrPath -NotePropertyValue $ErrorPath
    return $process
}

function Assert-ExitCode {
    param(
        [Parameter(Mandatory = $true)]$Process,
        [Parameter(Mandatory = $true)][int]$Expected,
        [Parameter(Mandatory = $true)][string]$Name,
        [string]$StdErrPath = ''
    )

    $Process.Refresh()
    if ($Process.ExitCode -ne $Expected) {
        $stderr = if ([string]::IsNullOrWhiteSpace($StdErrPath)) { '' } else { Read-TrimmedFile $StdErrPath }
        throw "$Name expected exit code $Expected, got $($Process.ExitCode). stderr='$stderr'"
    }
}

function Wait-ProcessExitOrThrow {
    param(
        [Parameter(Mandatory = $true)]$Process,
        [Parameter(Mandatory = $true)][int]$TimeoutMilliseconds,
        [Parameter(Mandatory = $true)][string]$Name,
        [string]$StdErrPath = ''
    )

    if (-not $Process.WaitForExit($TimeoutMilliseconds)) {
        $stderr = if ([string]::IsNullOrWhiteSpace($StdErrPath)) { '' } else { Read-TrimmedFile $StdErrPath }
        throw "$Name did not exit within $TimeoutMilliseconds ms. stderr='$stderr'"
    }

    $Process.Refresh()
}

function Complete-BridgeProcessOutput {
    param([Parameter(Mandatory = $true)]$Process)

    $stdout = $Process.StandardOutput.ReadToEnd()
    $stderr = $Process.StandardError.ReadToEnd()
    Set-Content -LiteralPath $Process.CopilotIslandStdOutPath -Value $stdout -NoNewline
    Set-Content -LiteralPath $Process.CopilotIslandStdErrPath -Value $stderr -NoNewline
}

$oldSurface = $env:COPILOTISLAND_SURFACE
$app = $null
$ordinary = $null
$approval = $null
$question = $null

try {
    $env:COPILOTISLAND_SURFACE = 'idle'
    $app = Start-Process -FilePath $appPath -PassThru
    Start-Sleep -Milliseconds 1500

    $visibleBefore = [CopilotIslandBridgeSmokeWindowProbe]::CountVisibleWindows($app.Id)
    if ($visibleBefore -ne 1) {
        throw "Expected one visible app window before bridge smoke, got $visibleBefore."
    }

    $ordinaryOut = Join-Path $env:TEMP 'copilotisland-bridge-sample.out'
    $ordinaryErr = Join-Path $env:TEMP 'copilotisland-bridge-sample.err'
    $ordinary = Start-BridgeProcess -Arguments @('sample') -OutputPath $ordinaryOut -ErrorPath $ordinaryErr
    Wait-ProcessExitOrThrow -Process $ordinary -TimeoutMilliseconds 5000 -Name 'Bridge sample' -StdErrPath $ordinaryErr
    Complete-BridgeProcessOutput -Process $ordinary
    Assert-ExitCode -Process $ordinary -Expected 0 -Name 'Bridge sample' -StdErrPath $ordinaryErr

    $app.Refresh()
    $visibleAfter = [CopilotIslandBridgeSmokeWindowProbe]::CountVisibleWindows($app.Id)
    if ($app.HasExited -or -not $app.Responding -or $visibleAfter -ne 1) {
        throw "App did not remain visible and responsive after bridge sample. HasExited=$($app.HasExited), Responding=$($app.Responding), VisibleWindows=$visibleAfter."
    }

    $approvalOut = Join-Path $env:TEMP 'copilotisland-approval-smoke.out'
    $approvalErr = Join-Path $env:TEMP 'copilotisland-approval-smoke.err'
    $approval = Start-BridgeProcess -Arguments @('approval-sample') -OutputPath $approvalOut -ErrorPath $approvalErr
    Start-Sleep -Milliseconds 800
    $approvalWasBlocking = -not $approval.HasExited
    if (-not $approvalWasBlocking) {
        throw "approval-sample exited before a responder command was sent."
    }

    $approvalResponderOut = Join-Path $env:TEMP 'copilotisland-approval-responder.out'
    $approvalResponderErr = Join-Path $env:TEMP 'copilotisland-approval-responder.err'
    $approvalResponder = Start-BridgeProcess `
        -Arguments @('respond-approval', 'bridge-approval', 'allow') `
        -OutputPath $approvalResponderOut `
        -ErrorPath $approvalResponderErr
    Wait-ProcessExitOrThrow -Process $approvalResponder -TimeoutMilliseconds 5000 -Name 'Approval responder' -StdErrPath $approvalResponderErr
    Complete-BridgeProcessOutput -Process $approvalResponder
    Assert-ExitCode -Process $approvalResponder -Expected 0 -Name 'Approval responder' -StdErrPath $approvalResponderErr

    Wait-ProcessExitOrThrow -Process $approval -TimeoutMilliseconds 5000 -Name 'Approval sample' -StdErrPath $approvalErr
    Complete-BridgeProcessOutput -Process $approval
    Assert-ExitCode -Process $approval -Expected 0 -Name 'Approval sample' -StdErrPath $approvalErr
    $approvalOutput = Read-TrimmedFile $approvalOut
    if ($approvalOutput -ne '{"decision":"allow"}') {
        throw "Approval sample output mismatch: '$approvalOutput'"
    }

    $questionOut = Join-Path $env:TEMP 'copilotisland-question-smoke.out'
    $questionErr = Join-Path $env:TEMP 'copilotisland-question-smoke.err'
    $question = Start-BridgeProcess -Arguments @('question-sample') -OutputPath $questionOut -ErrorPath $questionErr
    Start-Sleep -Milliseconds 800
    $questionWasBlocking = -not $question.HasExited
    if (-not $questionWasBlocking) {
        throw "question-sample exited before a responder command was sent."
    }

    $questionResponderOut = Join-Path $env:TEMP 'copilotisland-question-responder.out'
    $questionResponderErr = Join-Path $env:TEMP 'copilotisland-question-responder.err'
    $questionResponder = Start-BridgeProcess `
        -Arguments @('respond-question', 'bridge-question', '--select', 'Fire and forget', '--text', 'manual smoke') `
        -OutputPath $questionResponderOut `
        -ErrorPath $questionResponderErr
    Wait-ProcessExitOrThrow -Process $questionResponder -TimeoutMilliseconds 5000 -Name 'Question responder' -StdErrPath $questionResponderErr
    Complete-BridgeProcessOutput -Process $questionResponder
    Assert-ExitCode -Process $questionResponder -Expected 0 -Name 'Question responder' -StdErrPath $questionResponderErr

    Wait-ProcessExitOrThrow -Process $question -TimeoutMilliseconds 5000 -Name 'Question sample' -StdErrPath $questionErr
    Complete-BridgeProcessOutput -Process $question
    Assert-ExitCode -Process $question -Expected 0 -Name 'Question sample' -StdErrPath $questionErr
    $questionOutput = Read-TrimmedFile $questionOut
    $expectedQuestionOutput = '{"skipped":false,"selectedOptions":["Fire and forget"],"freeText":"manual smoke"}'
    if ($questionOutput -ne $expectedQuestionOutput) {
        throw "Question sample output mismatch: '$questionOutput'"
    }

    [pscustomobject]@{
        AppStarted = -not $app.HasExited
        BridgeSampleExitCode = $ordinary.ExitCode
        AppVisibleBefore = $visibleBefore
        AppVisibleAfter = $visibleAfter
        AppResponding = $app.Responding
        ApprovalWasBlocking = $approvalWasBlocking
        ApprovalOutput = $approvalOutput
        QuestionWasBlocking = $questionWasBlocking
        QuestionOutput = $questionOutput
    } | Format-List

    Write-Host 'Bridge smoke passed.'
}
finally {
    foreach ($process in @($ordinary, $approval, $question, $app)) {
        if ($null -ne $process -and -not $process.HasExited) {
            Stop-Process -Id $process.Id -Force
            $process.WaitForExit(5000) | Out-Null
        }
    }

    $env:COPILOTISLAND_SURFACE = $oldSurface
}
