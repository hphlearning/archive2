# -*- coding: utf-8 -*-
"""把收件箱里散放的旧图片按水印日期分到日期子文件夹（一次性整理工具）"""
import os
import sys
import time
from collections import Counter

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from wechat_fetch import detect_date, log, DEFAULT_OUT

base = DEFAULT_OUT
files = [f for f in os.listdir(base)
         if f.lower().endswith((".jpg", ".png", ".jpeg"))]
log(f"待整理 {len(files)} 张图片")
counts = Counter()
t0 = time.time()

for f in sorted(files):
    src = os.path.join(base, f)
    date_str = detect_date(src)
    day_dir = os.path.join(base, date_str) if date_str else os.path.join(base, "未识别日期")
    os.makedirs(day_dir, exist_ok=True)
    os.rename(src, os.path.join(day_dir, f))
    counts[date_str or "未识别日期"] += 1
    log(f"  {f} -> {date_str or '未识别日期'}")

log(f"完成，耗时 {time.time() - t0:.1f}s")
for d, n in sorted(counts.items()):
    log(f"  {d}: {n} 张")
