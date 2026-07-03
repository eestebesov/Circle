#!/usr/bin/env python3
"""Upload and run vps_setup_circle.sh on the VPS."""
from __future__ import annotations

import os
import sys
from pathlib import Path

import paramiko

HOST = os.environ.get("VPS_HOST", "153.75.224.173")
USER = os.environ.get("VPS_USER", "root")
PASSWORD = os.environ.get("VPS_PASSWORD", "")
SCRIPT = Path(__file__).with_name("vps_setup_circle.sh")

if not PASSWORD:
    print("Set VPS_PASSWORD environment variable", file=sys.stderr)
    sys.exit(1)

client = paramiko.SSHClient()
client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
client.connect(HOST, username=USER, password=PASSWORD, timeout=30)

sftp = client.open_sftp()
remote = "/tmp/vps_setup_circle.sh"
content = SCRIPT.read_text(encoding="utf-8").replace("\r\n", "\n")
with sftp.file(remote, "w") as f:
    f.write(content)
sftp.chmod(remote, 0o755)
sftp.close()

_, stdout, stderr = client.exec_command(f"bash {remote}", timeout=300)
code = stdout.channel.recv_exit_status()
sys.stdout.reconfigure(encoding="utf-8", errors="replace")
print(stdout.read().decode("utf-8", errors="replace"))
err = stderr.read().decode("utf-8", errors="replace")
if err.strip():
    print("STDERR:", err)

if code == 0:
    _, ssl_out, ssl_err = client.exec_command(
        "CERTBOT_EMAIL=admin@junctus.net /opt/junctus/scripts/renew-junctus-certs.sh || echo SSL_PENDING_DNS",
        timeout=180,
    )
    ssl_out.channel.recv_exit_status()
    print(ssl_out.read().decode("utf-8", errors="replace"))
    if ssl_err.read().decode().strip():
        print("SSL STDERR:", ssl_err.read().decode())

client.close()
sys.exit(code)
