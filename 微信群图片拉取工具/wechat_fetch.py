# -*- coding: utf-8 -*-
"""
微信群打卡图片批量拉取器 v1
================================
作用：自动打开指定微信群，把群里的图片逐张另存到收件箱文件夹。
      拉下来的图片仍由现有 Archive 软件人工确认、归档（本工具不改现有软件）。

原理：纯前台 UI 自动化（不 hook 微信进程、不读加密数据库，不会触发封号风控）。
      通过 UI Automation 定位微信窗口/按钮，通过截图识别聊天区的图片消息。

用法（在本文件所在目录打开命令行）：
  python wechat_group_fetcher.py --max 20
  python wechat_group_fetcher.py --group "育才公司（道滘工作群）" --out "D:\\微信群图片收件箱"
  python wechat_group_fetcher.py --dry-run          # 只识别图片位置，不保存

依赖：pip install uiautomation pyautogui pillow opencv-python-headless pywin32 pyperclip
"""
import argparse
import hashlib
import io
import os
import sys
import time

import cv2
import numpy as np
import pyautogui
import pyperclip
import uiautomation as auto
import win32gui
from PIL import ImageGrab, ImageDraw

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")
pyautogui.PAUSE = 0.12
pyautogui.FAILSAFE = True  # 鼠标甩到左上角可紧急停止

DEFAULT_GROUP = "育才公司（道滘工作群）"
DEFAULT_OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "微信群图片收件箱")

_OCR = None


def get_ocr():
    """懒加载 OCR 引擎（首次识别时才初始化，避免无谓开销）"""
    global _OCR
    if _OCR is None:
        from rapidocr_onnxruntime import RapidOCR
        _OCR = RapidOCR()
    return _OCR


def _parse_date_texts(res):
    """从 OCR 结果里解析日期；失败返回 None"""
    import re
    if not res:
        return None
    texts = []
    for item in res:
        box, t, score = item[0], item[1], float(item[2])
        xs = [p[0] for p in box]
        ys = [p[1] for p in box]
        texts.append({"t": t, "score": score,
                      "x": min(xs), "y": min(ys), "h": max(ys) - min(ys)})

    # 样式1&2：同一行带完整年月日
    for it in texts:
        m = re.search(r"(20\d{2})[.\-/年]\s*(\d{1,2})[.\-/月]\s*(\d{1,2})", it["t"])
        if m:
            y, mo, d = m.groups()
            if 1 <= int(mo) <= 12 and 1 <= int(d) <= 31:
                return f"{y}-{int(mo):02d}-{int(d):02d}"

    # 样式3：年月一行 + 正下方的大字号日期（避开血压仪屏幕数字）
    for it in texts:
        m = re.search(r"(20\d{2})[.\-/年]\s*(\d{1,2})", it["t"])
        if not m or not (1 <= int(m.group(2)) <= 12):
            continue
        if it["h"] < 12:  # 排除细小文字
            continue
        ym_y, ym_x = it["y"], it["x"]
        candidates = []
        for other in texts:
            s = other["t"].strip()
            dm = re.fullmatch(r"(\d{1,2})日?", s)
            if not dm or not (1 <= int(dm.group(1)) <= 31):
                continue
            dy = other["y"] - ym_y
            dx = abs(other["x"] - ym_x)
            # 日期大字：在年月下方，左对齐（x 差 < 60），字号明显更大
            if 0 <= dy <= 220 and dx < 60 and other["h"] >= max(32, it["h"] * 1.6):
                candidates.append((other["h"], int(dm.group(1))))
        if candidates:
            candidates.sort(reverse=True)
            return f"{m.group(1)}-{int(m.group(2)):02d}-{candidates[0][1]:02d}"
    return None


def detect_date(path):
    """识别打卡图水印上的日期，返回 YYYY-MM-DD；识别不到返回 None

    兼容三种水印样式：
      2026.11.18 星期三 / 2026-11-16 / 2026-11 + 大字号 18
    """
    try:
        res, _ = get_ocr()(path)
    except Exception as e:
        log(f"  ⚠ 日期识别失败: {e}")
        return None

    result = _parse_date_texts(res)
    if result:
        return result

    # 兜底：裁左下角水印区放大再试（水印固定在左下角，避开血压仪数字干扰）
    try:
        import cv2
        import numpy as np
        from PIL import Image as PILImage
        img = cv2.cvtColor(np.array(PILImage.open(path).convert("RGB")), cv2.COLOR_RGB2BGR)
        h, w = img.shape[:2]
        crop = img[int(h * 0.66):int(h * 0.94), 0:int(w * 0.38)]
        crop = cv2.resize(crop, None, fx=2, fy=2, interpolation=cv2.INTER_CUBIC)
        res2, _ = get_ocr()(crop)
        if res2:
            # 裁剪图坐标已变，单独用宽松规则解析（只认年月 + 独立两位数字）
            return _parse_date_texts(res2)
    except Exception:
        pass
    return None


def log(msg):
    print(f"[{time.strftime('%H:%M:%S')}] {msg}", flush=True)


def find_wechat():
    """找到微信主窗口"""
    for w in auto.GetRootControl().GetChildren():
        try:
            if "mmui::MainWindow" in (w.ClassName or ""):
                return w
        except Exception:
            pass
    return None


_ORIGINAL_WINDOW_RECT = None


def focus_wechat(win):
    """把微信窗口移到屏幕内并置前（记录原位置以便结束时恢复）"""
    global _ORIGINAL_WINDOW_RECT
    hwnd = win.NativeWindowHandle
    try:
        _ORIGINAL_WINDOW_RECT = win32gui.GetWindowRect(hwnd)
        sw, sh = pyautogui.size()
        w = min(1100, sw - 80)
        h = min(820, sh - 80)
        win32gui.MoveWindow(hwnd, 40, 40, w, h, True)
        win32gui.ShowWindow(hwnd, 9)
        win32gui.SetForegroundWindow(hwnd)
    except Exception:
        try:
            win.SetFocus()
        except Exception:
            pass
    time.sleep(0.7)


def restore_wechat(win):
    """结束时恢复微信窗口原来的位置"""
    if not _ORIGINAL_WINDOW_RECT:
        return
    try:
        x1, y1, x2, y2 = _ORIGINAL_WINDOW_RECT
        win32gui.MoveWindow(win.NativeWindowHandle, x1, y1, x2 - x1, y2 - y1, True)
    except Exception:
        pass


def find_control(root, predicate, max_depth=20):
    return auto.FindControl(root, lambda c, d: predicate(c), maxDepth=max_depth)


def cleanup_windows():
    """关闭上次运行可能残留的图片查看器 / 独立聊天窗口"""
    import win32con
    for w in auto.GetRootControl().GetChildren():
        try:
            name = w.Name or ""
            cls = w.ClassName or ""
            if (name == "图片和视频" and "PreviewWindow" in cls) or ("mmui::ChatWindow" in cls and "微信" != name):
                win32gui.PostMessage(w.NativeWindowHandle, win32con.WM_CLOSE, 0, 0)
        except Exception:
            pass


def open_group(win, group_name):
    """通过会话列表打开目标群聊，带重试"""
    for attempt in range(4):
        # 检查是否已经打开目标群（消息列表存在即认为已打开）
        if find_control(win, lambda c: c.AutomationId == "chat_message_list", max_depth=16):
            return
        item = find_control(win, lambda c: (c.AutomationId or "") == f"session_item_{group_name}")
        if not item:
            log(f"会话列表里没找到 [{group_name}]，尝试模糊匹配...")
            items = []
            for c in auto.WalkControl(win, maxDepth=25):
                try:
                    if (c.AutomationId or "").startswith("session_item_") and group_name[:6] in (c.AutomationId or ""):
                        items.append(c)
                except Exception:
                    pass
            if not items:
                raise RuntimeError(f"找不到群聊: {group_name}（请确认群名与会话列表一致）")
            item = items[0]
        # 单击会话项打开群聊（双击会弹出独立窗口；Select/Invoke 对微信 4.x 不生效）
        r = item.BoundingRectangle
        pyautogui.click((r.left + r.right) // 2, (r.top + r.bottom) // 2)
        time.sleep(1.0)
        if find_control(win, lambda c: c.AutomationId == "chat_message_list", max_depth=16):
            log(f"已打开群聊: {group_name}")
            return
        log(f"第 {attempt + 1} 次点击未打开群聊，重试...")
        time.sleep(0.5)
    raise RuntimeError("多次点击后仍无法打开群聊，请手动点开目标群后重试")


def get_msg_rect(win):
    for attempt in range(6):
        lst = find_control(win, lambda c: c.AutomationId == "chat_message_list")
        if lst:
            r = lst.BoundingRectangle
            return r.left, r.top, r.right, r.bottom
        time.sleep(0.4)
    raise RuntimeError("找不到聊天消息列表区域（请确认聊天窗口已打开）")


def scroll_to_bottom(win):
    """滚动聊天区到最新消息"""
    left, top, right, bottom = get_msg_rect(win)
    pyautogui.moveTo((left + right) // 2, (top + bottom) // 2)
    for _ in range(15):
        pyautogui.scroll(-20)
        time.sleep(0.06)
    time.sleep(0.4)


def detect_photo_boxes(win, debug=False):
    """从聊天区截图识别图片消息（粉色肤色 + 彩色水印照片）"""
    left, top, right, bottom = get_msg_rect(win)
    img = ImageGrab.grab(bbox=(left, top, right, bottom)).convert("RGB")
    arr = cv2.cvtColor(np.array(img), cv2.COLOR_RGB2BGR)
    hsv = cv2.cvtColor(arr, cv2.COLOR_BGR2HSV)

    skin = cv2.inRange(hsv, np.array([0, 35, 50]), np.array([25, 255, 255]))
    skin = cv2.morphologyEx(skin, cv2.MORPH_CLOSE, np.ones((15, 15), np.uint8))
    skin = cv2.dilate(skin, np.ones((9, 9), np.uint8), iterations=2)
    sat = cv2.inRange(hsv, np.array([0, 60, 40]), np.array([179, 255, 255]))
    sat = cv2.morphologyEx(sat, cv2.MORPH_CLOSE, np.ones((11, 11), np.uint8))
    merged = cv2.bitwise_or(skin, sat)
    merged = cv2.dilate(merged, np.ones((7, 7), np.uint8), iterations=1)

    contours, _ = cv2.findContours(merged, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_SIMPLE)
    boxes = []
    for c in contours:
        x, y, w, h = cv2.boundingRect(c)
        if 90 <= w <= 400 and 120 <= h <= 500 and w * h >= 12000:
            boxes.append((x, y, w, h))
    boxes.sort(key=lambda b: b[1])

    if debug:
        draw = ImageDraw.Draw(img)
        for x, y, w, h in boxes:
            draw.rectangle([x, y, x + w, y + h], outline=(255, 0, 0), width=3)
        path = os.path.join(os.path.dirname(os.path.abspath(__file__)), "detect_preview.png")
        img.save(path)
        log(f"识别预览已保存: {path}")

    return [(left + x + w // 2, top + y + h // 2) for x, y, w, h in boxes]


def read_day_labels(win):
    """读取聊天区里居中的时间分隔标签，返回 [(屏幕y, 文本), ...]

    微信聊天区的时间标签（如 "昨天17:39"、"06:46"）是居中灰色小字。
    先整屏 OCR；识别不到时，再对"中间竖条"放大 3 倍 OCR 兜底，
    避免灰色小字因置信度低而漏掉，导致翻过"昨天"边界。
    """
    import numpy as np
    left, top, right, bottom = get_msg_rect(win)
    img = ImageGrab.grab(bbox=(left, top, right, bottom)).convert("RGB")
    w, h = img.size
    cx_screen = (left + right) / 2
    labels = []
    seen_keys = set()

    def collect(res, scale=1.0, crop_offset_x=0, min_score=0.35):
        for item in (res or []):
            box, text, score = item[0], item[1], float(item[2])
            if score < min_score:
                continue
            xs = [p[0] for p in box]
            ys = [p[1] for p in box]
            x_screen = min(xs) / scale + left + crop_offset_x
            bw = (max(xs) - min(xs)) / scale
            center_x = x_screen + bw / 2
            if abs(center_x - cx_screen) > 140:  # 居中文字
                continue
            y_screen = min(ys) / scale + top
            key = (round(y_screen / 10), text.strip())
            if key not in seen_keys:
                seen_keys.add(key)
                labels.append((y_screen, text.strip()))

    # 第一遍：整屏 OCR
    res, _ = get_ocr()(np.array(img))
    collect(res)

    # 兜底：只取中间竖条放大 3 倍再 OCR（时间标签一定在中间）
    if not labels:
        x0 = max(0, w // 2 - 200)
        x1 = min(w, w // 2 + 200)
        strip = img.crop((x0, 0, x1, h)).resize(((x1 - x0) * 3, h * 3))
        res2, _ = get_ocr()(np.array(strip))
        collect(res2, scale=3.0, crop_offset_x=x0, min_score=0.30)

    labels.sort()
    return labels


def is_older_day_label(text):
    """判断时间标签是否表示"今天之前"（昨/前天/具体日期/星期）"""
    import re
    if any(k in text for k in ("昨天", "前天", "星期", "周")):
        return True
    # "11月26日"、"11/26" 这类明确日期（但纯 "06:46" 不算）
    if re.search(r"\d{1,2}\s*月\s*\d{1,2}\s*日?", text) or re.fullmatch(r"\d{1,2}/\d{1,2}", text):
        return True
    return False


def get_viewer():
    for w in auto.GetRootControl().GetChildren():
        try:
            if w.Name == "图片和视频" and "PreviewWindow" in (w.ClassName or ""):
                return w
        except Exception:
            pass
    return None


def viewer_button(viewer, name):
    btn = find_control(viewer, lambda c: c.Name == name and c.ControlTypeName == "ButtonControl", max_depth=8)
    return btn


def md5_of(path):
    h = hashlib.md5()
    with open(path, "rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def wait_file(path, timeout=8):
    end = time.time() + timeout
    while time.time() < end:
        if os.path.exists(path) and os.path.getsize(path) > 1000:
            return True
        time.sleep(0.2)
    return False


def save_current_picture(viewer, dest_dir, seen_hashes, index, force_date=None):
    """查看器里 Ctrl+C 复制图片，按日期分文件夹保存

    force_date: 若指定（YYYY-MM-DD），强制存入该日期文件夹（用于无水印图按发送日存今天）
    """
    pyautogui.hotkey("ctrl", "c")
    time.sleep(0.5)
    clip = ImageGrab.grabclipboard()
    name = f"{time.strftime('%Y%m%d_%H%M%S')}_{index:03d}.jpg"

    # 先落到临时文件，识别日期后再移到对应日期文件夹
    tmp = os.path.join(dest_dir, "_tmp_" + name)
    if isinstance(clip, list) and clip:
        src = clip[0]
        if not os.path.exists(src):
            log("  ⚠ 剪贴板里的原图路径已失效")
            return "failed"
        from shutil import copyfile
        copyfile(src, tmp)
    else:
        try:
            from PIL import Image as PILImage
            if isinstance(clip, PILImage.Image):
                clip.convert("RGB").save(tmp, quality=95)
            else:
                raise RuntimeError("剪贴板无图片")
        except Exception:
            log("  ⚠ 剪贴板没有图片")
            return "failed"

    digest = md5_of(tmp)
    if digest in seen_hashes:
        os.remove(tmp)
        log("  ↷ 遇到已归档过的图片")
        return "duplicate"

    date_str = force_date or detect_date(tmp)
    day_dir = os.path.join(dest_dir, date_str) if date_str else os.path.join(dest_dir, "未识别日期")
    os.makedirs(day_dir, exist_ok=True)
    target = os.path.join(day_dir, name)
    try:
        os.replace(tmp, target)
    except Exception:
        os.rename(tmp, target)

    seen_hashes.add(digest)
    log(f"  ✓ 已保存 [{date_str or '未识别日期'}] {name} ({os.path.getsize(target) // 1024} KB)")
    return "saved"


def fetch(group_name, out_dir, max_count, dry_run=False):
    os.makedirs(out_dir, exist_ok=True)
    cleanup_windows()
    win = find_wechat()
    if not win:
        raise RuntimeError("微信未运行或未登录")

    focus_wechat(win)
    win = find_wechat()  # 窗口移动后重新获取，避免 UIA 坐标缓存
    open_group(win, group_name)
    scroll_to_bottom(win)

    boxes = detect_photo_boxes(win, debug=dry_run)
    if not boxes:
        raise RuntimeError("聊天区没有识别到图片（可把微信窗口最大化后再试）")
    log(f"识别到 {len(boxes)} 个图片位置，从最下方一张开始打开")

    if dry_run:
        return

    # 打开最靠下（最新）的一张图片
    x, y = boxes[-1]
    pyautogui.click(x, y)
    time.sleep(1.0)
    viewer = get_viewer()
    if not viewer:
        raise RuntimeError("图片查看器没有打开")

    seen = set()
    # 已存在的文件计入去重（递归扫描日期子文件夹）
    for root, dirs, files in os.walk(out_dir):
        for f in files:
            if f.lower().endswith((".jpg", ".png")):
                try:
                    seen.add(md5_of(os.path.join(root, f)))
                except Exception:
                    pass

    saved = 0
    index = 0
    fail_streak = 0
    while saved < max_count:
        index += 1
        log(f"第 {index} 张：保存当前图片")
        result = save_current_picture(viewer, out_dir, seen, index)
        if result == "saved":
            saved += 1
            fail_streak = 0
        elif result == "duplicate":
            # 按时间倒序遍历，遇到旧图说明已追平历史，不必再往前翻
            log("已追平上次拉取进度，停止")
            break
        else:
            fail_streak += 1
            if fail_streak >= 3:
                log("连续 3 张读取失败，停止")
                break

        prev = viewer_button(viewer, "上一张")
        if not prev or not prev.IsEnabled:
            log("已到群里最早一张图片，结束")
            break
        r = prev.BoundingRectangle
        pyautogui.click(r.left + r.width() // 2, r.top + r.height() // 2)
        time.sleep(0.6)

    pyautogui.press("esc")
    time.sleep(0.3)
    restore_wechat(win)
    log(f"完成：新保存 {saved} 张图片 → {out_dir}")


def fetch_by_day(group_name, out_dir, max_count, target_date=None, dry_run=False):
    """按发送日收集：从最新图片往上收，遇到"昨天"时间标签即停止。

    - 今天发的图（无论水印日期、无论有无水印）统一存到 target_date 文件夹
    - 遇到"昨天/前天/具体日期"标签下方的第一批图停止，不收昨天及更早的图
    """
    target_date = target_date or time.strftime("%Y-%m-%d")
    day_dir = os.path.join(out_dir, target_date)
    os.makedirs(day_dir, exist_ok=True)

    cleanup_windows()
    win = find_wechat()
    if not win:
        raise RuntimeError("微信未运行或未登录")
    focus_wechat(win)
    win = find_wechat()
    open_group(win, group_name)
    scroll_to_bottom(win)

    # 去重：递归扫描所有日期文件夹
    seen = set()
    for root, dirs, files in os.walk(out_dir):
        for f in files:
            if f.lower().endswith((".jpg", ".png")):
                try:
                    seen.add(md5_of(os.path.join(root, f)))
                except Exception:
                    pass
    log(f"已有 {len(seen)} 张历史图片，今天日期: {target_date}")

    first_boxes = detect_photo_boxes(win, debug=dry_run)
    if not first_boxes:
        raise RuntimeError("聊天区没有识别到图片（可把微信窗口最大化后再试）")
    log(f"本屏识别到 {len(first_boxes)} 个图片位置")
    if dry_run:
        labels0 = read_day_labels(win)
        log(f"聊天区时间标签: {[t for _, t in labels0]}")
        return

    saved = 0
    index = 0
    stop = False
    scroll_round = 0
    max_scroll = 1000  # 最多滚动屏数，防止死循环（原来 40 会导致上方图片没收就停）
    processed_digests = set()  # 本轮已点开过的图片哈希，避免滚动后重复识别

    def scroll_up_one_screen():
        """向上滚动，直到聊天区内容确实变化（用图片位置和标签指纹判断）"""
        left, top, right, bottom = get_msg_rect(win)
        pyautogui.moveTo((left + right) // 2, (top + bottom) // 2)
        before = tuple(sorted(round(y / 20) for _, y in detect_photo_boxes(win)))
        for attempt in range(6):
            # 小步滚动（约 1/3 视口），确保不漏掉中间的图；哈希去重会跳过已处理的
            for _ in range(3):
                pyautogui.scroll(25)
                time.sleep(0.04)
            time.sleep(0.4)
            after = tuple(sorted(round(y / 20) for _, y in detect_photo_boxes(win)))
            if after != before:
                return True
        return False

    while not stop and saved < max_count and scroll_round < max_scroll:
        scroll_round += 1

        # 每屏都重新读取时间标签和图片位置（滚动后坐标会变）
        labels = read_day_labels(win)
        log(f"第{scroll_round}屏 时间标签: {[t for _, t in labels]}")
        has_yesterday_label = any(is_older_day_label(t) for _, t in labels)

        boxes = detect_photo_boxes(win)
        if not boxes:
            log("本屏无图片，向上滚动继续")
        else:
            log(f"第{scroll_round}屏 识别到 {len(boxes)} 张图片，从下往上处理")

        # 从下往上（最新→最旧）处理本屏图片
        for x, y in reversed(boxes):
            if saved >= max_count:
                stop = True
                break
            # 判断这张图属于哪一天：看它上方最近的时间标签
            # 标签标记"其下方那一批消息"的日期；图上方最近的标签决定图的日期
            above = [(ly, t) for ly, t in labels if ly < y]
            if above:
                nearest_label = max(above, key=lambda item: item[0])[1]
                if is_older_day_label(nearest_label):
                    log(f"图片(y={y})属于[{nearest_label}]（昨天及更早），停止，不收")
                    stop = True
                    break

            index += 1
            pyautogui.click(x, y)
            time.sleep(1.0)
            viewer = get_viewer()
            if not viewer:
                log("  ⚠ 查看器未打开，跳过")
                continue
            result = save_current_picture(viewer, out_dir, seen, index, force_date=target_date)
            pyautogui.press("esc")
            time.sleep(0.4)

            if result == "saved":
                saved += 1
            elif result == "duplicate":
                # 已归档图：可能是滚动后重复识别，不算失败，继续看下一张
                log("  ↷ 已归档过，继续")
            else:
                log("  ⚠ 读取失败，继续")

        if stop:
            break

        # 本屏已出现"昨天"标签且已处理完今天的图 → 收工，不再往上翻
        if has_yesterday_label:
            log("本屏已出现昨天日期标签，今天的图已收完，停止")
            break

        # 向上滚动一屏，继续往更早的消息翻
        if not scroll_up_one_screen():
            log("已滚动到聊天记录顶部，停止")
            break

    restore_wechat(win)
    if scroll_round >= max_scroll and not stop:
        log(f"⚠ 已翻满 {max_scroll} 屏上限，上方可能还有图片未收集；请再次运行继续往上翻")
    log(f"完成：新保存 {saved} 张图片 → {day_dir}")


def main():
    ap = argparse.ArgumentParser(description="微信群打卡图片批量拉取器（按发送日收集）")
    ap.add_argument("--group", default=DEFAULT_GROUP, help="群名（与微信会话列表一致）")
    ap.add_argument("--out", default=DEFAULT_OUT, help="图片保存目录")
    ap.add_argument("--max", type=int, default=50, help="最多拉取多少张（默认50）")
    ap.add_argument("--date", default=None, help="目标日期 YYYY-MM-DD（默认今天，今天发的图都存这里）")
    ap.add_argument("--all", action="store_true", help="旧模式：按水印日期分文件夹，翻到重复即停（不按昨天边界）")
    ap.add_argument("--dry-run", action="store_true", help="只识别图片位置并生成预览图，不点击不保存")
    args = ap.parse_args()

    log(f"目标群: {args.group}")
    log(f"保存位置: {args.out}")
    log("开始后请勿操作鼠标键盘（程序会自动点击微信窗口）")
    log("-" * 56)

    try:
        if args.all:
            fetch(args.group, args.out, args.max, args.dry_run)
        else:
            fetch_by_day(args.group, args.out, args.max, args.date, args.dry_run)
    except Exception as e:
        log(f"失败: {e}")
        sys.exit(1)


if __name__ == "__main__":
    main()
