"""交互式 Steam 工坊上传，使用用户提供的 Create/Update VDF。"""
STEAM_USERNAME = ""  # Steam account is supplied locally; never commit credentials.

import argparse
import os
import re
import shutil
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent
TOKENS = re.compile(r'//[^\n]*|"(?:\\.|[^"\\])*"|[{}]|[^\s{}"]+|"', re.S)


def read_id(path):
    """Read only the ID; leave all other metadata to the supplied VDF."""
    if path.is_symlink():
        raise ValueError(f"Linked VDF is not supported: {path}")
    raw = path.read_bytes()
    text = raw.decode("utf-8-sig")
    tokens = [m for m in TOKENS.finditer(text) if not m.group().startswith("//")]
    if (len(tokens) < 3 or tokens[0].group().strip('"').lower() != "workshopitem"
            or tokens[1].group() != "{" or tokens[-1].group() != "}"):
        raise ValueError(f"Expected a workshopitem block: {path}")
    body = tokens[2:-1]
    if len(body) % 2 or any(m.group() in ('{', '}', '"') for m in body):
        raise ValueError(f"Expected flat VDF key/value pairs: {path}")
    ids = [v for k, v in zip(body[::2], body[1::2])
           if k.group().strip('"').lower() == "publishedfileid"]
    if len(ids) != 1:
        raise ValueError(f"Provide exactly one publishedfileid in {path}")
    value = ids[0].group().strip('"')
    if not re.fullmatch(r"[0-9]+", value) or int(value) >= 2**64:
        raise ValueError(f"Invalid publishedfileid: {path}")
    return int(value), raw, text, ids[0].span()


def select_vdf(create, update):
    item_id, _, _, _ = read_id(create)
    update_id, raw, text, (start, end) = read_id(update)
    if item_id == 0:
        return create, item_id
    if update_id != item_id:
        text = text[:start] + f'"{item_id}"' + text[end:]
        update.write_bytes(text.encode("utf-8-sig" if raw.startswith(b"\xef\xbb\xbf") else "utf-8"))
    return update, item_id


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("mods", nargs="*", help="可选模组名列表，省略时从现有 Create VDF 中多选")
    parser.add_argument("--dry-run", action="store_true", help="select VDF and sync ID without uploading")
    local_tool = ROOT.parent / "tools/steamcmd/steamcmd.exe"
    parser.add_argument("--steamcmd", default=os.environ.get("STEAMCMD") or
                        (str(local_tool) if local_tool.is_file() else "steamcmd"))
    args = parser.parse_args(argv)
    if not args.mods:
        mods = sorted(p.name[:-11] for p in ROOT.glob("TE2_*_Create.vdf"))
        if not mods:
            parser.error("release 目录没有 Create VDF，请先提供 Create/Update 两份文件")
        for i, mod in enumerate(mods, 1):
            print(f"{i}. {mod}")
        while True:
            choice = input("选择模组编号，逗号或空格分隔（回车或 0 退出）：").strip()
            if choice in ("", "0"):
                return
            choices = re.split(r"[,，\s]+", choice)
            if all(re.fullmatch(r"[0-9]+", c) and 1 <= int(c) <= len(mods) for c in choices):
                args.mods = [mods[int(c) - 1] for c in choices]
                break
            print("编号无效，请重新选择。")
    args.mods = list(dict.fromkeys(args.mods))
    if any(not re.fullmatch(r"TE2_[A-Za-z0-9_]+", mod) for mod in args.mods):
        parser.error("Expected a mod name such as TE2_AutoLoad")
    pairs = [(ROOT / (mod + "_Create.vdf"), ROOT / (mod + "_Update.vdf")) for mod in args.mods]
    uploads = []
    for create, update in pairs:
        selected, item_id = select_vdf(create, update)
        uploads.append(selected)
        print(f"{'首次创建' if item_id == 0 else '更新'}：{selected}; publishedfileid={item_id}")
    if args.dry_run:
        print("DRY-RUN：仅预览，未上传。")
        return
    while True:
        action = input("操作：1 仅预览，2 上传，0 取消（默认 1）：").strip() or "1"
        if action in ("0", "1"):
            print("未上传。")
            return
        if action == "2":
            break
        print("请选择 0、1 或 2。")
    username = STEAM_USERNAME.strip() or os.environ.get("STEAM_USERNAME", "").strip() or input("Steam 账号名（密码及验证码由 SteamCMD 提示）：").strip()
    steamcmd = shutil.which(args.steamcmd) or shutil.which(input("未找到 SteamCMD，请输入 steamcmd.exe 完整路径：").strip().strip('"'))
    if not steamcmd or not re.fullmatch(r"[\w.@-]+", username):
        parser.error("Steam 账号名或 SteamCMD 路径无效")
    work = ROOT.parent / "work" / (args.mods[0] + "/upload" if len(args.mods) == 1 else "CrossMod/steam-upload")
    work.mkdir(parents=True, exist_ok=True)
    command = [steamcmd, "+login", username]
    for selected in uploads:
        command.extend(["+workshop_build_item", str(selected)])
    command.append("+quit")
    try:
        # Inherit this terminal's stdin/stdout/stderr, including Steam Guard prompts.
        subprocess.run(command,
                       cwd=work, check=True, env={k: v for k, v in os.environ.items()
                                                 if k not in ("STEAM_PASSWORD", "STEAM_GUARD_CODE")})
    finally:
        # SteamCMD may have created an item even if content upload then failed.
        for create, update in pairs:
            select_vdf(create, update)
    print(f"SteamCMD finished; check the upload result of each of the {len(uploads)} selected mods.")


if __name__ == "__main__":
    try:
        main()
    except (EOFError, KeyboardInterrupt):
        print("\n已取消。")
    except (ValueError, OSError, subprocess.SubprocessError) as error:
        print(f"Upload failed: {error}", file=sys.stderr)
        sys.exit(1)
