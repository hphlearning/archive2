# -*- coding: utf-8 -*-
"""
中文操作菜单（由 一键拉取.bat 调用）
bat 本身保持纯 ASCII，避免中文乱码；菜单文字全部在这里用 UTF-8 输出。
"""
import io
import os
import subprocess
import sys
import time

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

BASE = os.path.dirname(os.path.abspath(__file__))
PY = sys.executable


def run_script(filename, extra_args=None):
    """运行指定脚本，完成后返回菜单"""
    path = os.path.join(BASE, filename)
    cmd = [PY, path] + (extra_args or [])
    print()
    print(f"正在运行：{filename}", flush=True)
    print("-" * 56, flush=True)
    try:
        subprocess.run(cmd, cwd=BASE, check=False)
    except Exception as e:
        print(f"启动失败：{e}", flush=True)
    print("-" * 56, flush=True)
    try:
        input("运行结束，按回车返回菜单...")
    except EOFError:
        pass


def main():
    while True:
        print()
        print("=" * 56, flush=True)
        print("        微信群打卡照片拉取工具", flush=True)
        print("=" * 56, flush=True)
        print("  1 = 批量拉取（查重）：已保存的跳过，继续往上翻", flush=True)
        print("  2 = 增量拉取（查重）：遇到已保存的图片就停止", flush=True)
        print("  3 = 打开今天的收件箱文件夹，并启动归档软件", flush=True)
        print("  0 = 退出", flush=True)
        print("-" * 56, flush=True)
        print("  开始前请确认微信已登录；运行过程中不要动鼠标键盘。", flush=True)
        print("  程序会自动把微信窗口摆好，不需要你手动摆位。", flush=True)
        print("=" * 56, flush=True)

        try:
            choice = input("请输入 1 / 2 / 3（0 退出）后回车：").strip()
        except EOFError:
            break

        if choice == "0":
            print("已退出。", flush=True)
            break
        elif choice == "1":
            run_script("wechat_fetch.py", ["--max", "100"])
        elif choice == "2":
            run_script("wechat_fetch_dedup.py", ["--max", "100"])
        elif choice == "3":
            run_script("open_today.py")
        else:
            print("输入无效，请输入 1、2、3 或 0。", flush=True)
            time.sleep(1)


if __name__ == "__main__":
    main()
