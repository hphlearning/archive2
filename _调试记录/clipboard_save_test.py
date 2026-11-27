# -*- coding: utf-8 -*-
"""验证：图片查看器里 Ctrl+C 复制图片 -> 从剪贴板直接保存。"""
import sys
import os
import time
import pyautogui
import uiautomation as auto
from PIL import ImageGrab

sys.path.insert(0, r"C:/Users/admin/Downloads/20261127")
from wechat_group_fetcher import find_wechat, focus_wechat, open_group, scroll_to_bottom, detect_photo_boxes

win = find_wechat()
focus_wechat(win)
win = find_wechat()
open_group(win, "育才公司（道滘工作群）")
scroll_to_bottom(win)
boxes = detect_photo_boxes(win)
print("图片位置:", boxes, flush=True)
if boxes:
    pyautogui.click(*boxes[-1])
    time.sleep(1.2)

viewer = None
for w in auto.GetRootControl().GetChildren():
    if w.Name == "图片和视频" and "PreviewWindow" in (w.ClassName or ""):
        viewer = w
        break
print("viewer:", viewer.Name if viewer else None, flush=True)

if viewer:
    pyautogui.hotkey("ctrl", "c")
    time.sleep(0.6)
    img = ImageGrab.grabclipboard()
    print("clipboard image:", type(img), img.size if img else None, flush=True)
    if img:
        target = r"C:/Users/admin/Downloads/20261127/测试收件箱/clipboard_test.jpg"
        os.makedirs(os.path.dirname(target), exist_ok=True)
        img.convert("RGB").save(target, quality=95)
        print("saved:", target, os.path.getsize(target), flush=True)
pyautogui.press("esc")
