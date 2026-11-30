# -*- coding: utf-8 -*-
"""
打开今天的收件箱文件夹，并启动 Archive 软件。
配合 一键拉取.bat 的选项 3 使用。
"""
import io
import os
import subprocess
import sys
import time
from datetime import date

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")


def log(msg):
    print(f"[{time.strftime('%H:%M:%S')}] {msg}", flush=True)


def main():
    base = os.path.dirname(os.path.abspath(__file__))
    out_dir = os.path.join(base, "微信群图片收件箱")
    today = date.today().strftime("%Y-%m-%d")
    day_dir = os.path.join(out_dir, today)

    count = 0
    if os.path.isdir(day_dir):
        for f in os.listdir(day_dir):
            if f.lower().endswith((".jpg", ".jpeg", ".png")):
                count += 1
    log(f"今天 [{today}] 收件箱图片: {count} 张")

    if os.path.isdir(day_dir):
        log(f"打开文件夹: {day_dir}")
        try:
            os.startfile(day_dir)
        except Exception as e:
            log(f"打开文件夹失败: {e}")
    else:
        log(f"今天的文件夹还不存在: {day_dir}")

    archive_exe = os.path.abspath(os.path.join(
        base, "..", "道滘校车归档", "道滘校车归档", "Archive.exe"))
    if os.path.exists(archive_exe):
        log(f"启动 Archive: {archive_exe}")
        try:
            subprocess.Popen([archive_exe], cwd=os.path.dirname(archive_exe))
        except Exception as e:
            log(f"启动 Archive 失败: {e}")
    else:
        log(f"未找到 Archive.exe: {archive_exe}")


if __name__ == "__main__":
    main()
