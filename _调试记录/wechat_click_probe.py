"""探测：点击聊天区第一张图片后微信的反应（不保存，最后 Esc 关闭）。"""
import sys
import io
import time
import pyautogui
import win32gui
from PIL import ImageGrab

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")
pyautogui.PAUSE = 0.15

x, y = 265, 475
print(f"点击图片中心 ({x},{y})")
pyautogui.click(x, y)
time.sleep(1.5)

ImageGrab.grab().save(r"C:/Users/admin/Downloads/20261127/after_click.png")
print("截图: after_click.png")

def cb(hwnd, _):
    if win32gui.IsWindowVisible(hwnd):
        title = win32gui.GetWindowText(hwnd)
        if title.strip():
            print(f"窗口: hwnd={hwnd} title={title!r} cls={win32gui.GetClassName(hwnd)!r}")

win32gui.EnumWindows(cb, None)

print("按 Esc 关闭查看器")
pyautogui.press("esc")
