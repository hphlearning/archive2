"""只读探测：打印微信窗口的 UI Automation 控件树，用于确认图片消息能否被识别。"""
import sys
import io
import uiautomation as auto

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

MAX_NODES = 2500
MAX_DEPTH = 16
count = 0


def dump(node, depth=0):
    global count
    if count >= MAX_NODES or depth > MAX_DEPTH:
        return
    count += 1
    try:
        rect = node.BoundingRectangle
        pos = f"({rect.left},{rect.top},{rect.width()},{rect.height()})"
    except Exception:
        pos = "?"
    try:
        name = (node.Name or "").replace("\n", " ")[:70]
    except Exception:
        name = "?"
    try:
        cls = node.ClassName or ""
    except Exception:
        cls = "?"
    try:
        ctype = node.ControlTypeName or ""
    except Exception:
        ctype = "?"
    try:
        aid = node.AutomationId or ""
    except Exception:
        aid = "?"
    print(f"{'  ' * depth}[{depth}] {ctype} name={name!r} cls={cls!r} aid={aid!r} rect={pos}")
    try:
        children = node.GetChildren()
    except Exception:
        return
    for child in children[:80]:
        dump(child, depth + 1)


root = auto.GetRootControl()
found = []
for win in root.GetChildren():
    try:
        cls = win.ClassName or ""
        name = win.Name or ""
        if "WeChat" in cls or "Weixin" in cls or "微信" in name:
            found.append(win)
            print(f"=== TOP WINDOW: name={name!r} cls={cls!r} pid={win.ProcessId} ===")
    except Exception:
        pass

if not found:
    print("没有找到微信顶层窗口，当前所有顶层窗口：")
    for win in root.GetChildren():
        try:
            print(f"  name={win.Name!r} cls={win.ClassName!r} pid={win.ProcessId}")
        except Exception:
            pass
else:
    dump(found[-1])
    print(f"--- 共输出 {count} 个节点 ---")
