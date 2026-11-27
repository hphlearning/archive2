"""只截图不点击：验证能否从微信聊天区自动识别出打卡照片的位置。"""
import sys
import io
import time
import uiautomation as auto
import win32gui
from PIL import ImageGrab, ImageDraw
import cv2
import numpy as np

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

OUT = r"C:/Users/admin/Downloads/20261127/detect_preview.png"


def find_wechat():
    root = auto.GetRootControl()
    for w in root.GetChildren():
        if "mmui::MainWindow" in (w.ClassName or ""):
            return w
    return None


win = find_wechat()
if not win:
    print("未找到微信窗口")
    sys.exit(1)

try:
    win32gui.SetForegroundWindow(win.NativeWindowHandle)
except Exception as e:
    print("置前失败:", e)
time.sleep(0.8)

msg_list = auto.FindControl(win, lambda c, d: (c.AutomationId or "") == "chat_message_list", maxDepth=20)
if not msg_list:
    print("未找到消息列表控件")
    sys.exit(1)

r = msg_list.BoundingRectangle
left, top, right, bottom = r.left, r.top, r.right, r.bottom
print(f"消息区坐标: ({left},{top})-({right},{bottom})")

img = ImageGrab.grab(bbox=(left, top, right, bottom)).convert("RGB")
img.save(OUT.replace(".png", "_chat.png"))
arr = cv2.cvtColor(np.array(img), cv2.COLOR_RGB2BGR)
hsv = cv2.cvtColor(arr, cv2.COLOR_BGR2HSV)

# 肤色区域（打卡照片里以人像为主）
skin = cv2.inRange(hsv, np.array([0, 35, 50]), np.array([25, 255, 255]))
skin = cv2.morphologyEx(skin, cv2.MORPH_CLOSE, np.ones((15, 15), np.uint8))
skin = cv2.dilate(skin, np.ones((9, 9), np.uint8), iterations=2)

# 彩色非背景区域（水印相机照片通常有明显色彩）
sat = cv2.inRange(hsv, np.array([0, 60, 40]), np.array([179, 255, 255]))
sat = cv2.morphologyEx(sat, cv2.MORPH_CLOSE, np.ones((11, 11), np.uint8))

merged = cv2.bitwise_or(skin, sat)
merged = cv2.dilate(merged, np.ones((7, 7), np.uint8), iterations=1)

contours, _ = cv2.findContours(merged, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_SIMPLE)
cands = []
for c in contours:
    x, y, w, h = cv2.boundingRect(c)
    area = w * h
    if 90 <= w <= 400 and 120 <= h <= 500 and area >= 12000:
        cands.append((x, y, w, h, area))

cands.sort(key=lambda t: t[1])
print(f"检测到 {len(cands)} 个候选图片消息:")
for x, y, w, h, area in cands:
    print(f"  相对({x},{y},{w},{h}) 绝对中心({left + x + w // 2},{top + y + h // 2}) 面积={area}")

draw = ImageDraw.Draw(img)
for x, y, w, h, area in cands:
    draw.rectangle([x, y, x + w, y + h], outline=(255, 0, 0), width=3)
    draw.text((x, y - 16), f"{w}x{h}", fill=(255, 0, 0))
img.save(OUT)
print(f"标注图已保存: {OUT}")
