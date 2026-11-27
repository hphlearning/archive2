"""只读探测：深入检查消息列表、渲染子窗口、所有顶层窗口。"""
import sys
import io
import uiautomation as auto

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

root = auto.GetRootControl()
wins = []
for w in root.GetChildren():
    try:
        if "WeChat" in (w.ClassName or "") or "Weixin" in (w.ClassName or "") or "mmui" in (w.ClassName or ""):
            wins.append(w)
            print(f"WINDOW name={w.Name!r} cls={w.ClassName!r} pid={w.ProcessId} rect={w.BoundingRectangle}")
    except Exception:
        pass

for w in wins:
    print("\n--- 所有含 List/Image/Message 的后代（深度12）---")
    try:
        nodes = w.GetChildren()
    except Exception:
        continue
    seen = 0
    frontier = [(n, 1) for n in nodes]
    while frontier and seen < 400:
        node, depth = frontier.pop(0)
        if depth > 12:
            continue
        seen += 1
        try:
            ctype = node.ControlTypeName or ""
            cls = node.ClassName or ""
            name = (node.Name or "")[:40]
            aid = node.AutomationId or ""
        except Exception:
            continue
        if any(k in (ctype + cls + aid + name).lower() for k in ("list", "image", "message", "bubble", "chat", "msg")):
            try:
                kids = len(node.GetChildren())
            except Exception:
                kids = -1
            rect = node.BoundingRectangle
            print(f"d{depth} {ctype} cls={cls!r} name={name!r} aid={aid!r} kids={kids} rect=({rect.left},{rect.top},{rect.width()},{rect.height()})")
        try:
            frontier.extend((c, depth + 1) for c in node.GetChildren())
        except Exception:
            pass
    print(f"扫描节点数: {seen}")

print("\n--- 渲染子窗口详情 ---")
for w in wins:
    for child in w.GetChildren():
        if "Render" in (child.ClassName or ""):
            print(f"render cls={child.ClassName} kids={len(child.GetChildren())}")
            for c in child.GetChildren()[:10]:
                print(f"  {c.ControlTypeName} cls={c.ClassName!r} name={c.Name!r} kids={len(c.GetChildren())}")
