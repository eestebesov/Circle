import os
import subprocess
import sys

import paramiko

HOST = os.environ.get("VPS_HOST", "153.75.224.173")
PASSWORD = os.environ.get("VPS_PASSWORD", "")
REPO = os.environ.get("GITHUB_REPO", "eestebesov/Circle")

if not PASSWORD:
    print("Set VPS_PASSWORD", file=sys.stderr)
    sys.exit(1)

cred = subprocess.check_output(
    ["git", "credential-manager", "get"],
    input="protocol=https\nhost=github.com\n\n",
    text=True,
)
token = next(line.split("=", 1)[1] for line in cred.splitlines() if line.startswith("password="))

client = paramiko.SSHClient()
client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
client.connect(HOST, username="root", password=PASSWORD, timeout=20)
_, stdout, _ = client.exec_command("cat /opt/junctus/deploy-keys/github_actions")
key = stdout.read().decode("utf-8").replace("\r\n", "\n").strip() + "\n"
client.close()

env = os.environ.copy()
env["GH_TOKEN"] = token
for name, value in [
    ("VPS_HOST", HOST),
    ("VPS_USER", "deploy"),
    ("VPS_SSH_KEY", key),
]:
    subprocess.run(
        ["gh", "secret", "set", name, "-R", REPO],
        input=value.encode("utf-8") if name == "VPS_SSH_KEY" else value,
        check=True,
        env=env,
    )
    print(f"{name} set on {REPO}")
