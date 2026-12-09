from pathlib import Path
import json
import subprocess
import sys

root = Path(__file__).resolve().parent
schema = json.loads((root / "check.json").read_text(encoding="utf-8"))
command = [sys.executable if part == "{python}" else part for part in schema["command"]]

def run(fixture, *target):
    return subprocess.run([*command, fixture, *schema["arguments"], *target], cwd=root,
                          capture_output=True, text=True, encoding="utf-8", timeout=45)

if __name__ == "__main__":
    if schema["setup"] == "dotnet":
        subprocess.run(["dotnet", "build", "--configuration", "Release", "--nologo"],
                       cwd=root, check=True, timeout=105)
    sample = run(schema["sample"])
    assert sample.returncode == 0, sample.stderr
    assert sample.stdout == schema["expected"], sample.stdout
    blocked = run("blocked.tsv")
    assert blocked.returncode == 0 and blocked.stdout.strip() == "No feasible chain. First unreachable panel: Side"
    invalid = run(schema["invalid"])
    assert invalid.returncode == 2 and invalid.stderr, invalid.stdout
    directory = run(".")
    assert directory.returncode == 2 and directory.stderr and "Unhandled exception" not in directory.stderr, directory
    target = run(schema["sample"], "42")
    assert target.returncode == 0, target.stderr
    assert "Target angle: 42 degrees" in target.stdout, target.stdout
    assert "Front\t-20 to 30\t17 to 30" in target.stdout, target.stdout
    assert "Side\t-10 to 50\t42 to 50" in target.stdout, target.stdout
    assert "Lid\t40 to 45\t42 to 42" in target.stdout, target.stdout
    unreachable = run(schema["sample"], "39")
    assert unreachable.returncode == 0
    assert unreachable.stdout.strip() == "No feasible chain. Final target 39 degrees is unreachable."
    print("Sample, invalid input, and final target checks passed.")
