"""Exercise Windows Ctrl+C in a dedicated console and verify the installed tool's evidence."""
import ctypes
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import time

if sys.argv[1:] == ["signal"]:
    kernel = ctypes.WinDLL("kernel32", use_last_error=True)
    target = int(os.environ["PREFLIGHT_TEST_CONSOLE_PID"])
    kernel.FreeConsole()
    if not kernel.AttachConsole(target):
        raise ctypes.WinError(ctypes.get_last_error())
    if not kernel.SetConsoleCtrlHandler(None, True) or not kernel.GenerateConsoleCtrlEvent(0, 0):
        raise ctypes.WinError(ctypes.get_last_error())
    time.sleep(0.5)
    sys.exit(0)

worktree = Path(sys.argv[1]).resolve(strict=True)
folder = Path(tempfile.mkdtemp(prefix="Preflight console "))
pid_file = folder / "worker.pid"
config = folder / "pipeline.json"
worker = "$child=Start-Process pwsh -NoNewWindow -PassThru -ArgumentList '-NoProfile -Command Start-Sleep 120'; [IO.File]::WriteAllText($args[0],[string]$child.Id); [Console]::WriteLine('Child started'); Wait-Process $child.Id"
def step(name, executable, arguments):
    return dict(id=name, name=name, type="deterministic", executable=executable, arguments=arguments, timeoutSeconds=150)

config.write_text(json.dumps(dict(version=1, name="Marked console cancellation", steps=[
    step("patch", "git", ["diff", "--check", "HEAD~1"]),
    step("worker", "pwsh", ["-NoProfile", "-CommandWithArgs", worker, str(pid_file)]),
    step("later", "git", ["rev-parse", "HEAD"])
])), encoding="utf-8")
startup = subprocess.STARTUPINFO()
startup.dwFlags |= subprocess.STARTF_USESHOWWINDOW
startup.wShowWindow = 0
launcher = ["dotnet", str(Path(sys.argv[2]).resolve(strict=True))] if len(sys.argv) > 2 else ["preflight"]
args = [*launcher, "run", "--config", str(config), "--base", "HEAD~1", "--non-interactive"]
watch = time.monotonic()
log = folder / "terminal.txt"
with log.open("w", encoding="utf-8") as out:
    proc = subprocess.Popen(args, cwd=worktree, stdout=out, stderr=subprocess.STDOUT,
                            creationflags=subprocess.CREATE_NEW_CONSOLE, startupinfo=startup)
    while not pid_file.exists() or not pid_file.stat().st_size:
        if proc.poll() is not None or time.monotonic() - watch > 150:
            raise RuntimeError(f"Child did not start. Read {log}")
        time.sleep(0.1)
    child = int(pid_file.read_text())
    subprocess.run([sys.executable, __file__, "signal"], check=True,
                   env={**os.environ, "PREFLIGHT_TEST_CONSOLE_PID": str(proc.pid)})
    code = proc.wait(timeout=100)
output = log.read_text(encoding="utf-8-sig")
print("Command:", subprocess.list2cmdline(args))
print(f"CTRL_C_EVENT delivered to dedicated console PID {proc.pid}. Child PID {child}. Exit {code}, elapsed {time.monotonic()-watch:.2f}s.")
print(output)
if code != 130:
    raise RuntimeError(f"Expected cancellation exit 130. Transcript: {log}")
result_file = next(Path(line[6:]) for line in output.splitlines() if line.startswith("JSON: "))
result = json.loads(result_file.read_text(encoding="utf-8-sig"))
if (result["outcome"] != "cancelled" or result["steps"][1]["execution"] != "cancelled"
        or result["steps"][2]["execution"] != "notRun" or not result_file.with_name("report.html").exists()):
    raise RuntimeError(f"Incomplete cancellation evidence in {result_file}")
kernel = ctypes.WinDLL("kernel32", use_last_error=True)
handle = kernel.OpenProcess(0x00100000, False, child)
if handle:
    try:
        if kernel.WaitForSingleObject(handle, 2000) != 0:
            raise RuntimeError(f"Child {child} is still alive")
    finally:
        kernel.CloseHandle(handle)
elif ctypes.get_last_error() != 87:
    raise ctypes.WinError(ctypes.get_last_error())
print("Child cleanup, partial step JSON, final JSON and report confirmed.")
