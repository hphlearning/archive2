"""探测：点击图片查看器的"保存"按钮后出现的对话框（最后取消，不保存文件）。"""
import sys
import io
import time
import pyautogui
import uiautomation as auto
from PIL import ImageGrab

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
    print("未找到查看器")
    sys.exit(1)

save_btn = auto.FindControl(viewer, lambda c, d: c.Name == "保存" and c.ControlTypeName == "ButtonControl", maxDepth=8)
print("保存按钮:", save_btn.BoundingRectangle if save_btn else None)
rect = save_btn.BoundingRectangle
pyautogui.click(rect.left + rect.width() // 2, rect.top + rect.height() // 2)
time.sleep(1.5)

ImageGrab.grab().save(r"C:/Users/admin/Downloads/20261127/after_save_click.png")
print("截图: after_save_click.png")

for w in auto.GetRootControl().GetChildren():
    try:
        if w.Name.strip():
            print(f"顶层窗口: name={w.Name!r} cls={w.ClassName!r}")
    except Exception:
        pass

try:
    pyautogui.press("esc")
    time.sleep(0.3)
    pyautogui.press("esc")
except Exception:
    pass
print("已按 Esc 取消")
