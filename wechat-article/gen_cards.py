# -*- coding: utf-8 -*-
"""生成公众号贴图号 6 张竖版卡片 SVG（1080x1440，3:4）。"""
import os

OUT = os.path.dirname(os.path.abspath(__file__))
W, H = 1080, 1440
M = 76  # 左右安全边距

DEFS = """<defs>
<linearGradient id="bg" x1="0" y1="0" x2="1" y2="1">
  <stop offset="0%" stop-color="#0b1220"/><stop offset="55%" stop-color="#111a30"/><stop offset="100%" stop-color="#1a1228"/>
</linearGradient>
<radialGradient id="glowR" cx="85%" cy="8%" r="70%">
  <stop offset="0%" stop-color="#e74c3c" stop-opacity="0.28"/><stop offset="100%" stop-color="#e74c3c" stop-opacity="0"/>
</radialGradient>
<radialGradient id="glowG" cx="15%" cy="92%" r="70%">
  <stop offset="0%" stop-color="#27ae60" stop-opacity="0.20"/><stop offset="100%" stop-color="#27ae60" stop-opacity="0"/>
</radialGradient>
<linearGradient id="num" x1="0" y1="0" x2="0" y2="1">
  <stop offset="0%" stop-color="#ff6b5b"/><stop offset="100%" stop-color="#c0392b"/>
</linearGradient>
<pattern id="grid" width="36" height="36" patternUnits="userSpaceOnUse">
  <path d="M36 0H0V36" fill="none" stroke="#ffffff" stroke-opacity="0.035" stroke-width="1"/>
</pattern>
<filter id="sglow" x="-50%" y="-50%" width="200%" height="200%">
  <feGaussianBlur stdDeviation="12" result="b"/><feMerge><feMergeNode in="b"/><feMergeNode in="SourceGraphic"/></feMerge>
</filter>
</defs>"""

F = "Microsoft YaHei, sans-serif"
FA = "Arial, sans-serif"


def txt(x, y, s, size=32, fill="#ffffff", weight="normal", anchor="start", spacing=0, font=F, opacity=None):
    op = f' opacity="{opacity}"' if opacity else ""
    return (f'<text x="{x}" y="{y}" font-family="{font}" font-size="{size}" font-weight="{weight}" '
            f'fill="{fill}" text-anchor="{anchor}" letter-spacing="{spacing}"{op}>{s}</text>')


def rect(x, y, w, h, fill, stroke=None, sw=1, rx=10, fo=None):
    fop = f' fill-opacity="{fo}"' if fo else ""
    st = f' stroke="{stroke}" stroke-width="{sw}"' if stroke else ""
    return f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{rx}" fill="{fill}"{fop}{st}/>'


def card(page, total, kicker, body_parts, glow="glowR"):
    p = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}">', DEFS,
         f'<rect width="{W}" height="{H}" fill="url(#bg)"/>',
         f'<rect width="{W}" height="{H}" fill="url(#grid)"/>',
         f'<rect width="{W}" height="{H}" fill="url(#{glow})"/>',
         rect(0, 0, 9, H, "#e74c3c", rx=0)]
    # 页眉
    p.append(txt(M, 86, "NemesIIS · CVE-2026-142748", 26, "#8fa3c4", "bold", spacing=2))
    p.append(txt(W - M, 86, f"{page:02d} / {total:02d}", 26, "#5c6d8a", "bold", anchor="end", font=FA))
    p.append(rect(M, 110, W - 2 * M, 2, "#ffffff", fo=0.10, rx=0))
    # 主内容
    p.extend(body_parts)
    # 页脚
    p.append(rect(M, H - 118, W - 2 * M, 2, "#ffffff", fo=0.10, rx=0))
    p.append(txt(M, H - 74, kicker, 22, "#5c6d8a"))
    p.append(txt(M, H - 42, "数据来源：微软官方通告及多家安全厂商风险通告 · 仅用于授权范围内的安全加固", 19, "#475975"))
    p.append('</svg>')
    return "\n".join(p)


def title_block(y, main, sub=None, accent="#ffffff"):
    out = [rect(M, y - 46, 8, 52, "#e74c3c", rx=0),
           txt(M + 28, y, main, 56, accent, "bold")]
    if sub:
        out.append(txt(M + 28, y + 56, sub, 32, "#8fa3c4"))
    return out


def save(name, svg):
    with open(os.path.join(OUT, name), "w", encoding="utf-8") as f:
        f.write(svg)
    print("wrote", name)


# ============ 第 1 张：封面警示 ============
b = []
b.append(txt(M, 210, "安全预警 / SECURITY ALERT", 30, "#e74c3c", "bold", spacing=4))
b.append(txt(M + 8, 250, "微软紧急修复 · CVSS 9.8 · 正在被利用", 30, "#c7d2e6"))
b.append(txt(W / 2, 620, "9.8", 400, "url(#num)", "bold", anchor="middle", font=FA, opacity=1))
b.append(txt(W / 2, 690, "严重 / CRITICAL", 40, "#ff8a7a", "bold", anchor="middle", spacing=8))
b.append(rect(M, 760, W - 2 * M, 2, "#ffffff", fo=0.12, rx=0))
b.append(txt(M, 880, "一个 HTTP 请求", 76, "#ffffff", "bold"))
b.append(txt(M, 976, "就能拿下整台 IIS 服务器", 76, "#ffffff", "bold"))
b.append(txt(M, 1060, "NemesIIS 远程代码执行漏洞（CVE-2026-142748）", 34, "#c7d2e6"))
b.append(rect(M, 1118, 470, 66, "#e74c3c", fo=0.14, stroke="#e74c3c", sw=1.5))
b.append(txt(M + 24, 1163, "未认证 RCE · 无需用户交互", 30, "#ff8a7a", "bold"))
b.append(txt(M, 1270, "← 左右滑动，看完整解析 →", 30, "#8fa3c4", anchor="middle"))
# 修正上面那行居中：改到页面中心
b[-1] = txt(W / 2, 1270, "← 左右滑动，看完整解析 →", 30, "#8fa3c4", anchor="middle")
save("贴图01-封面.svg", card(1, 6, "NemesIIS 漏洞 · 一张图看懂", b))

# ============ 第 2 张：漏洞是什么 ============
b = title_block(210, "这是个什么漏洞？", "藏在 ASP.NET 运行时编译管线里")
b.append(txt(M, 350, "官方定性：代码注入漏洞（CWE-94）", 34, "#c7d2e6"))
# 成因流程 4 步
steps = [
    ("01", "请求路径带特殊字符", "编码引号、行分隔符（U+2028）等"),
    ("02", "冲出编译器指令边界", "路径未充分转义，写进生成源码"),
    ("03", "恶意代码被注入源码", "攻击者可控内容混入 .aspx 编译"),
    ("04", "服务器编译并执行", "以 Web 进程权限执行任意代码"),
]
y = 430
for n, h, d in steps:
    b.append(rect(M, y, W - 2 * M, 172, "#ffffff", fo=0.045, stroke="#ffffff", sw=1, fo2=None) if False else
             rect(M, y, W - 2 * M, 172, "#ffffff", fo=0.045, stroke="#ffffff", sw=1))
    b.append(rect(M, y, 96, 172, "#e74c3c", fo=0.9, rx=10))
    b.append(txt(M + 48, y + 108, n, 52, "#ffffff", "bold", anchor="middle", font=FA))
    b.append(txt(M + 128, y + 74, h, 40, "#ffffff", "bold"))
    b.append(txt(M + 128, y + 130, d, 28, "#8fa3c4"))
    y += 196
save("贴图02-成因.svg", card(2, 6, "漏洞成因 · 一个请求即可触发", b))

# ============ 第 3 张：影响范围 ============
b = title_block(210, "谁受影响？", "覆盖面比想象中广")
# 红卡：受影响
b.append(rect(M, 330, W - 2 * M, 430, "#c0392b", fo=0.12, stroke="#e74c3c", sw=1.5))
b.append(txt(M + 32, 400, "● 受影响", 40, "#ff6b5b", "bold"))
b.append(txt(M + 32, 470, ".NET Framework 3.5", 36, "#ffffff", "bold"))
b.append(txt(M + 32, 528, "4.6.2 / 4.7 / 4.7.1 / 4.7.2 / 4.8 / 4.8.1", 34, "#ffffff"))
b.append(txt(M + 32, 596, "Windows 10 / 11、Server 2016 ~ 2025", 30, "#c7d2e6"))
b.append(txt(M + 32, 660, "Exchange OWA、SharePoint、WSUS、AD FS、Citrix", 28, "#c7d2e6"))
b.append(txt(M + 32, 718, "各类 Web Forms / MVC 自研系统", 28, "#c7d2e6"))
# 绿卡：不受影响
b.append(rect(M, 790, W - 2 * M, 250, "#27ae60", fo=0.10, stroke="#27ae60", sw=1.5))
b.append(txt(M + 32, 858, "● 不受影响", 40, "#4ade80", "bold"))
b.append(txt(M + 32, 928, ".NET 4.5 / 4.5.1 / 4.5.2、4.6 / 4.6.1", 32, "#ffffff"))
b.append(txt(M + 32, 990, "ASP.NET Core、.NET 5 及以上版本", 32, "#ffffff"))
# 冷知识
b.append(rect(M, 1070, W - 2 * M, 180, "#ffffff", fo=0.045, stroke="#ffffff", sw=1))
b.append(txt(M + 32, 1132, "冷知识：4.5 不受此漏洞 ≠ 安全", 34, "#ffd166", "bold"))
b.append(txt(M + 32, 1192, "它早已停止支持，微软不再提供任何安全更新，建议迁移到 4.8 / 4.8.1", 28, "#c7d2e6"))
save("贴图03-影响范围.svg", card(3, 6, "影响范围 · 3.5 与 4.6.2 ~ 4.8.1", b))

# ============ 第 4 张：最大的坑 ============
b = title_block(210, "最大的坑：你可能", "一直" + chr(0x201C) + "查错了" + chr(0x201D))
b.append(txt(M, 360, "打完补丁，怎么确认真的修好了？", 32, "#c7d2e6"))
# 错误口径
b.append(rect(M, 420, W - 2 * M, 320, "#c0392b", fo=0.10, stroke="#e74c3c", sw=1.5))
b.append(txt(M + 32, 492, "× 错误口径：查注册表 Version", 38, "#ff6b5b", "bold"))
b.append(txt(M + 32, 590, "4.8.10008", 76, "#ff6b5b", "bold", font=FA))
b.append(txt(M + 32, 660, "运行时版本，不是补丁级别 → 误判", 30, "#c7d2e6"))
b.append(txt(M + 32, 710, "看到数字新，就以为" + chr(0x201C) + "已经修好了" + chr(0x201D), 28, "#8fa3c4"))
# 正确口径
b.append(rect(M, 770, W - 2 * M, 320, "#27ae60", fo=0.10, stroke="#27ae60", sw=1.5))
b.append(txt(M + 32, 842, "✓ 正确口径：看文件版本", 38, "#4ade80", "bold"))
b.append(txt(M + 32, 940, "4.8.10011.0", 76, "#4ade80", "bold", font=FA))
b.append(txt(M + 32, 1010, "System.Web.dll，与官方基线数值比对", 30, "#c7d2e6"))
b.append(txt(M + 32, 1060, "达标才算真的修好，别停在" + chr(0x201C) + "我以为" + chr(0x201D), 28, "#8fa3c4"))
# 结论条
b.append(rect(M, 1120, W - 2 * M, 110, "#ffffff", fo=0.06, stroke="#ffffff", sw=1))
b.append(txt(W / 2, 1190, "注册表 Release 只判大版本分支 · 补丁必须看文件版本", 30, "#ffffff", "bold", anchor="middle"))
save("贴图04-误判.svg", card(4, 6, "检测口径 · 实测 4.8.10008 vs 4.8.10011.0", b, glow="glowG"))

# ============ 第 5 张：行动清单 ============
b = title_block(210, "三步自查", "别急着重启，先看明白")
acts = [
    ("①", "先查", "双击运行，看" + chr(0x201C) + "环境检测" + chr(0x201D) + "页的色块与判定依据", "#e74c3c"),
    ("②", "再修", "按" + chr(0x201C) + "修复方案" + chr(0x201D) + "的 KB 装补丁，装完重启服务器", "#e67e22"),
    ("③", "复验", "重启后再检测，确认文件版本真的达标", "#27ae60"),
]
y = 350
for n, h, d, c in acts:
    b.append(rect(M, y, W - 2 * M, 230, "#ffffff", fo=0.045, stroke="#ffffff", sw=1))
    b.append(txt(M + 36, y + 130, n, 76, c, "bold"))
    b.append(txt(M + 160, y + 100, h, 48, "#ffffff", "bold"))
    b.append(txt(M + 160, y + 170, d, 30, "#c7d2e6"))
    y += 258
# 特性标签
b.append(txt(M, 1180, "工具特性", 30, "#8fa3c4", "bold"))
tags = ["免安装单 exe", "零第三方依赖", "检测免提权", "中英双语"]
tx = M
for t in tags:
    w = 34 + len(t) * 28
    b.append(rect(tx, 1210, w, 62, "#ffffff", fo=0.06, stroke="#ffffff", sw=1, rx=31))
    b.append(txt(tx + w / 2, 1252, t, 26, "#c7d2e6", anchor="middle"))
    tx += w + 18
save("贴图05-行动.svg", card(5, 6, "行动清单 · 查 → 修 → 复验", b))

# ============ 第 6 张：开源结尾 ============
b = title_block(210, "为什么敢开源", "因为你不用信任我这个分发者")
b.append(txt(M, 380, "它就是一个查漏洞、装微软官方补丁的工具", 34, "#c7d2e6"))
b.append(txt(M, 440, "没有任何需要藏着掖着的地方。", 34, "#c7d2e6"))
feats = [
    ("MIT 协议", "源码全部公开，自由审阅与编译"),
    ("零第三方依赖", "只用 .NET Framework BCL + Win32 P/Invoke"),
    ("89 项测试全过", "版本比较、补丁矩阵、签名校验全覆盖"),
]
y = 520
for h, d in feats:
    b.append(rect(M, y, W - 2 * M, 168, "#ffffff", fo=0.045, stroke="#ffffff", sw=1))
    b.append(rect(M, y, 10, 168, "#27ae60", rx=0))
    b.append(txt(M + 40, y + 70, h, 40, "#4ade80", "bold"))
    b.append(txt(M + 40, y + 126, d, 28, "#c7d2e6"))
    y += 192
# 结尾互动
b.append(rect(M, 1110, W - 2 * M, 200, "#e74c3c", fo=0.10, stroke="#e74c3c", sw=1.5))
b.append(txt(W / 2, 1180, "你的机器是" + chr(0x201C) + "真的安全" + chr(0x201D) + "，", 40, "#ffffff", "bold", anchor="middle"))
b.append(txt(W / 2, 1244, "还是" + chr(0x201C) + "注册表看起来安全" + chr(0x201D) + "？", 40, "#ff8a7a", "bold", anchor="middle"))
save("贴图06-开源.svg", card(6, 6, "MIT 开源 · 零依赖 · 可自行编译审计", b, glow="glowG"))

print("ALL DONE")
