# -*- coding: utf-8 -*-
"""诊断：用 UIA 直接操作另存为对话框，验证中文路径能否保存。"""
import sys
import io
import os
import time
import pyautogui
import uiautomation as auto
from PIL import ImageGrab


TARGET = r"C:\Users\admin\Downloads\20261127\测试收件箱\uia_test.jpg"
os.makedirs(os.path.dirname(TARGET), exist_ok=True)

sys.path.insert(0, r"C:/Users/admin/Downloads/20261127")
from wechat_group_fetcher import find_wechat, focus_wechat, open_group, scroll_to_bottom, detect_photo_boxes

win = find_wechat()
focus_wechat(win)
win = find_wechat()
open_group(win, "育才公司（道滘工作群）")
scroll_to_bottom(win)
boxes = detect_photo_boxes(win)
print("图片位置:", boxes)
x, y = boxes[-1]

# 打开图片查看器
pyautogui.click(x, y)
time.sleep(1.2)

viewer = None
for w in auto.GetRootControl().GetChildren():
    if w.Name == "图片和视频" and "PreviewWindow" in (w.ClassName or ""):
        viewer = w
        break
print("viewer:", viewer.Name if viewer else None)

save = auto.FindControl(viewer, lambda c, d: c.Name == "保存" and c.ControlTypeName == "ButtonControl", maxDepth=8)
r = save.BoundingRectangle
pyautogui.click(r.left + r.width() // 2, r.top + r.height() // 2)
time.sleep(1.0)

# 找到另存为对话框
dlg = None
for w in auto.GetRootControl().GetChildren():
    try:
        if "另存为" in (w.Name or "") or w.ClassName == "#32770":
            dlg = w
            break
    except Exception:
        pass
print("dialog:", dlg.Name if dlg else None, dlg.ClassName if dlg else None)

if dlg:
    for c, d in auto.WalkControl(dlg, maxDepth=5):
        try:
            print("d%d" % d, c.ControlTypeName, repr(c.Name or ""), repr(c.AutomationId or ""), repr(c.ClassName or ""))
        except Exception:
            pass

    edit = auto.FindControl(dlg, lambda c, d: c.ControlTypeName == "EditControl" and c.Name == "文件名:", maxDepth=6)
    if not edit:
        edits = [c for c, d in auto.WalkControl(dlg, maxDepth=6) if c.ControlTypeName == "EditControl"]
        print("edits:", [(e.Name, e.AutomationId) for e in edits])
        edit = edits[0] if edits else None
    if edit:
        print("edit value before:", edit.GetValuePattern().Value if edit.GetValuePattern() else "?")
        try:
            edit.GetValuePattern().SetValue(TARGET)
            print("SetValue ok")
        except Exception as e:
            print("SetValue err:", e)
        time.sleep(0.3)
        btn = auto.FindControl(dlg, lambda c, d: c.Name == "保存(S)" and c.ControlTypeName == "ButtonControl", maxDepth=6)
        print("save btn:", btn.BoundingRectangle if btn else None)
        if btn:
            btn.GetInvokePattern().Invoke()
        else:
            pyautogui.press("enter")
        time.sleep(1.5)
        print("file exists:", os.path.exists(TARGET), os.path.getsize(TARGET) if os.path.exists(TARGET) else 0)
        ImageGrab.grab().save(r"C:/Users/admin/Downloads/20261127/uia_save_result.png")

pyautogui.press("esc")
