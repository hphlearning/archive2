# -*- coding: utf-8 -*-
"""
微信群打卡图片 - 增量拉取（查重版）
====================================
用途：第一次先用 wechat_fetch.py 不查重批量拉取；之后每隔一段时间运行本脚本，
      从最新图片往上收，遇到本地已经保存过的图片就停止（再往上都是旧图）。

边界规则与主脚本一致：今天发的图（含无水印）统一存今天文件夹，
遇到“昨天/前天/具体日期”时间标签也停止。

本脚本复用 wechat_fetch.py 的全部函数，不改主脚本、不改 Archive 软件。
"""
import argparse
import os
import sys
import time

import wechat_fetch as wf


def fetch_by_day_dedup(group_name, out_dir, max_count=50, target_date=None, dry_run=False):
    target_date = target_date or time.strftime("%Y-%m-%d")
    day_dir = os.path.join(out_dir, target_date)
    os.makedirs(day_dir, exist_ok=True)

    wf.cleanup_windows()
    win = wf.find_wechat()
    if not win:
        raise RuntimeError("微信未运行或未登录")
    wf.focus_wechat(win)
    win = wf.find_wechat()
    wf.open_group(win, group_name)
    wf.scroll_to_bottom(win)

    # 本地全部图片 MD5（递归扫描所有日期文件夹）
    seen = set()
    for root, dirs, files in os.walk(out_dir):
        for f in files:
            if f.lower().endswith((".jpg", ".png")):
                try:
                    seen.add(wf.md5_of(os.path.join(root, f)))
                except Exception:
                    pass
    wf.log(f"本地已有 {len(seen)} 张图片，今天日期: {target_date}")

    if dry_run:
        labels0 = wf.read_day_labels(win)
        wf.log(f"聊天区时间标签: {[t for _, t in labels0]}")
        wf.restore_wechat(win)
        return

    saved = 0
    index = 0
    stop = False
    scroll_round = 0
    max_scroll = 1000  # 最多滚动屏数，防止死循环（原来 40 会导致上方图片没收就停）

    def scroll_up_one_screen():
        """沿用主脚本的 scroll 小步上翻，避免 PageUp 漏图"""
        left, top, right, bottom = wf.get_msg_rect(win)
        wf.pyautogui.moveTo((left + right) // 2, (top + bottom) // 2)
        before = tuple(sorted(round(y / 20) for _, y in wf.detect_photo_boxes(win)))
        for attempt in range(6):
            for _ in range(3):
                wf.pyautogui.scroll(25)
                time.sleep(0.04)
            time.sleep(0.4)
            after = tuple(sorted(round(y / 20) for _, y in wf.detect_photo_boxes(win)))
            if after != before:
                return True
        return False

    while not stop and saved < max_count and scroll_round < max_scroll:
        scroll_round += 1

        # 每屏都读时间标签，保证“昨天”边界不会被翻过去
        labels = wf.read_day_labels(win)
        wf.log(f"第{scroll_round}屏 时间标签: {[t for _, t in labels]}")
        has_yesterday_label = any(wf.is_older_day_label(t) for _, t in labels)

        boxes = wf.detect_photo_boxes(win)
        if not boxes:
            wf.log("本屏无图片，向上滚动继续")
        else:
            wf.log(f"第{scroll_round}屏 识别到 {len(boxes)} 张图片，从下往上处理")

        for x, y in reversed(boxes):
            if saved >= max_count:
                stop = True
                break

            # 判断图片属于哪一天：看它上方最近的时间标签
            above = [(ly, t) for ly, t in labels if ly < y]
            if above:
                nearest_label = max(above, key=lambda item: item[0])[1]
                if wf.is_older_day_label(nearest_label):
                    wf.log(f"图片(y={y})属于[{nearest_label}]（昨天及更早），停止，不收")
                    stop = True
                    break

            index += 1
            wf.pyautogui.click(x, y)
            time.sleep(1.0)
            viewer = wf.get_viewer()
            if not viewer:
                wf.log("  ⚠ 查看器未打开，跳过")
                continue
            result = wf.save_current_picture(viewer, out_dir, seen, index, force_date=target_date)
            wf.pyautogui.press("esc")
            time.sleep(0.4)

            if result == "saved":
                saved += 1
            elif result == "duplicate":
                wf.log("  ⛔ 遇到本地已保存过的图片，后面都是旧图，停止")
                stop = True
                break
            else:
                wf.log("  ⚠ 读取失败，继续")

        if stop:
            break

        if has_yesterday_label:
            wf.log("本屏已出现昨天日期标签，今天的图已收完，停止")
            break

        if not scroll_up_one_screen():
            wf.log("已滚动到聊天记录顶部，停止")
            break

    wf.restore_wechat(win)
    if scroll_round >= max_scroll and not stop:
        wf.log(f"⚠ 已翻满 {max_scroll} 屏上限，上方可能还有图片未收集；请再次运行继续往上翻")
    wf.log(f"完成：增量新保存 {saved} 张 → {day_dir}")


def main():
    ap = argparse.ArgumentParser(description="微信群图片增量拉取（遇到已保存图片即停止）")
    ap.add_argument("--group", default=wf.DEFAULT_GROUP, help="群名（与微信会话列表一致）")
    ap.add_argument("--out", default=wf.DEFAULT_OUT, help="图片保存目录")
    ap.add_argument("--max", type=int, default=100, help="最多拉取多少张（默认100）")
    ap.add_argument("--date", default=None, help="目标日期 YYYY-MM-DD（默认今天）")
    ap.add_argument("--dry-run", action="store_true", help="只识别，不保存")
    args = ap.parse_args()

    wf.log("增量模式：从最新往上收，遇到本地已保存图片立即停止")
    wf.log(f"目标群: {args.group}")
    wf.log(f"保存位置: {args.out}")
    wf.log("开始后请勿操作鼠标键盘（程序会自动点击微信窗口）")
    wf.log("-" * 56)

    try:
        fetch_by_day_dedup(args.group, args.out, args.max, args.date, args.dry_run)
    except Exception as e:
        wf.log(f"失败: {e}")
        sys.exit(1)


if __name__ == "__main__":
    main()
