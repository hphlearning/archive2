"""探测图片查看器窗口的控件树（不点击保存，最后 Esc 关闭）。"""
import sys
import io
import time
import pyautogui
import uiautomation as auto

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")
pyautogui.PAUSE = 0.15

pyautogui.click(265, 475)
time.sleep(1.2)

viewer = None
for w in auto.GetRootControl().GetChildren():
    try:
        if w.Name == "图片和视频":
            viewer = w
            break
    except Exception:
        pass

if not viewer:
    print("未找到图片查看器窗口")
else:
    print(f"查看器: cls={viewer.ClassName!r} rect={viewer.BoundingRectangle}")

    def walk(node, depth=0):
        if depth > 8:
            return
        try:
            name = (node.Name or "")[:50]
            cls = node.ClassName or ""
            aid = node.AutomationId or ""
            ctype = node.ControlTypeName or ""
            rect = node.BoundingRectangle
            print(f"{'  ' * depth}[{depth}] {ctype} name={name!r} cls={cls!r} aid={aid!r} rect=({rect.left},{rect.top},{rect.width()},{rect.height()})")
        except Exception:
            return
        for child in node.GetChildren():
            walk(child, depth + 1)

    walk(viewer)

pyautogui.press("esc")
