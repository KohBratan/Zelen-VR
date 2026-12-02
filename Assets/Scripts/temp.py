#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
obed_commits.py — 10 «правдоподобных» коммитов в Zelen-VR.

Один проход:
  1. берёт 2–3 случайных .cs из Assets/Scripts/NEW/BagetWithCheese
  2. кладёт копии в Assets/Scripts/NEW/Obed под новыми именами
     (транслит в стиле остальных скриптов проекта, к содержимому не привязан)
  3. git add + git commit ТОЛЬКО этих новых файлов, сообщение в стиле истории

Повторяется 10 раз => 10 коммитов.

Запуск:
    python obed_commits.py --dry-run    # только план, ничего не трогает
    python obed_commits.py              # делает 10 коммитов
"""

from __future__ import annotations

import argparse
import codecs
import os
import random
import re
import subprocess
import sys
import tempfile
import uuid
from pathlib import Path

# --------------------------------------------------------------------------- #
# Пути по умолчанию
# --------------------------------------------------------------------------- #
DEFAULT_SCRIPTS_DIR = Path(r"C:\Users\vovanchik\Documents\KohBratan\Zelen-VR\Assets\Scripts")
DEFAULT_SOURCE = "NEW/BagetWithCheese"
DEFAULT_DEST = "NEW/Obed"

# --------------------------------------------------------------------------- #
# Генератор имён: транслит в стиле проекта
# --------------------------------------------------------------------------- #
GENERIC_HEADS = [
    "Panel", "Knopka", "Vybor", "Posadka", "Pereklyuchatel", "Podsvetka",
    "Upravlenie", "Vrashenie", "Risovanie", "Sekciya", "Nasazhdenie",
    "Instrukciya", "Menu", "Vkladka", "Rezhim", "Spisok", "Zagotovka",
    "Nastroiki", "Otmena", "Sbros", "Indikator", "Podskazka", "Obrabotchik",
    "Pereklyuchenie", "Konteyner", "Masshtab", "Razmetka",
]
GENERIC_TAILS = [
    "Nasazhdeniya", "Nasazhdeniy", "Sekcii", "Sekciy", "Vida", "Vidov",
    "Instrumenta", "Instrumentov", "Rezhimov", "Rezhima", "Vkladki", "Vkladok",
    "Paneli", "Knopkoy", "Knopki", "Inventarya", "Navigatsii", "Instrukcii",
    "Kistyu", "Razmera", "Masshtaba", "Povorota", "Sostoyaniya", "Dannyh",
    "Prefabov", "Spiska", "Setki", "Yacheyki", "Terreyna", "Vybora",
    "Podsvetki", "Otmeny", "Sbrosa", "Zagotovok",
]
TILE_HEADS = ["Gazon", "Klumba", "Kust", "Derevo", "Setka", "Grunt", "Terreyn",
              "Yacheyka", "Cveti", "Sekciya"]
ADJ_HEADS = ["Universal", "Osnovnoy", "Bystry", "Obshchiy", "Tochny"]
ENG_HEADS = ["Prefab", "Debug", "Scene", "Grid"]
ENG_TAILS = ["Spawner", "Binder", "Helper", "Marker", "Cache", "Utils", "Registry"]

TOPICS = [
    {"ru": {"acc": "кусты", "gen": "кустов", "inst": "кустами", "prep": "кустах", "dat": "кустам"},
     "heads": ["Kust", "Kusty", "Posadka", "Podsvetka", "Vrashenie", "Vybor", "Knopka"],
     "tails": ["Kustov", "Kusta", "Nasazhdeniya", "Vida", "Razmera", "Povorota"]},
    {"ru": {"acc": "деревья", "gen": "деревьев", "inst": "деревьями", "prep": "деревьях", "dat": "деревьям"},
     "heads": ["Derevo", "Derevya", "Posadka", "Vrashenie", "Podsvetka", "Vybor", "Masshtab"],
     "tails": ["Dereva", "Derevev", "Nasazhdeniya", "Razmera", "Povorota", "Vida"]},
    {"ru": {"acc": "газон", "gen": "газона", "inst": "газоном", "prep": "газоне", "dat": "газону"},
     "heads": ["Gazon", "Risovanie", "Kist", "Upravlenie", "Setka", "Instrument"],
     "tails": ["Gazona", "Kistyu", "Instrumenta", "Rezhima", "Setki", "Razmera"]},
    {"ru": {"acc": "клумбы", "gen": "клумб", "inst": "клумбами", "prep": "клумбах", "dat": "клумбам"},
     "heads": ["Klumba", "Cveti", "Posadka", "Vybor", "Panel", "Podsvetka"],
     "tails": ["Klumby", "Cvetov", "Cveta", "Nasazhdeniya", "Vida", "Sekcii"]},
    {"ru": {"acc": "инвентарь", "gen": "инвентаря", "inst": "инвентарём", "prep": "инвентаре", "dat": "инвентарю"},
     "heads": ["Inventar", "Knopka", "Zamena", "Vybor", "Spisok", "Yacheyka", "Podsvetka"],
     "tails": ["Inventarya", "Vida", "Vidov", "Nasazhdeniya", "Knopkoy", "Yacheyki", "Spiska"]},
    {"ru": {"acc": "секции", "gen": "секций", "inst": "секциями", "prep": "секциях", "dat": "секциям"},
     "heads": ["Sekciya", "Panel", "Menu", "Vkladka", "Vybor", "Posadka", "Pereklyuchatel"],
     "tails": ["Sekcii", "Sekciy", "Vkladki", "Vkladok", "Nasazhdeniy", "Paneli"]},
    {"ru": {"acc": "инструкции", "gen": "инструкций", "inst": "инструкциями", "prep": "инструкциях", "dat": "инструкциям"},
     "heads": ["Instrukciya", "Panel", "Podskazka", "Pereklyuchatel", "Toggle", "Spisok"],
     "tails": ["Instrukcii", "Podskazki", "Rezhima", "Paneli", "Vkladki"]},
    {"ru": {"acc": "меню", "gen": "меню", "inst": "меню", "prep": "меню", "dat": "меню"},
     "heads": ["Menu", "Glavnoe", "Dzhoystik", "Navigatsiya", "Vkladka", "Pereklyuchatel", "Knopka"],
     "tails": ["Menu", "Vkladki", "Navigatsii", "Inventarya", "Rezhimov", "Knopkoy"]},
    {"ru": {"acc": "инструменты", "gen": "инструментов", "inst": "инструментами", "prep": "инструментах", "dat": "инструментам"},
     "heads": ["Instrument", "Vybor", "Kist", "Upravlenie", "Rezhim", "Pereklyuchatel", "Gazon"],
     "tails": ["Instrumenta", "Instrumentov", "Kistyu", "Rezhimov", "Rezhima", "Gazona"]},
    {"ru": {"acc": "сетку", "gen": "сетки", "inst": "сеткой", "prep": "сетке", "dat": "сетке"},
     "heads": ["Setka", "Yacheyka", "Razmetka", "Privyazka", "Podsvetka", "Marker"],
     "tails": ["Setki", "Yacheyki", "Razmetki", "Terreyna", "Razmera", "Masshtaba"]},
]

MESSAGE_TEMPLATES = [
    "Добавил скрипты на {acc}",
    "Добавление скриптов на {acc}",
    "Обновил механики связанные с {inst}",
    "Добавил заготовки под {acc}",
    "Вынес часть логики {gen} в отдельные скрипты",
    "Правки в скриптах {gen}",
    "Добавил вспомогательные скрипты для {gen}",
    "Перенёс логику {gen} в Obed",
    "Заготовки под механику {gen}",
    "Мелкие правки по {dat}",
    "Добавил пару скриптов для {gen}",
    "Собрал скрипты по {dat} в одном месте",
    "Небольшие правки в {prep}",
    "Прочие обновления",
]

META_TEMPLATE = (
    "fileFormatVersion: 2\n"
    "guid: {guid}\n"
    "MonoImporter:\n"
    "  externalObjects: {{}}\n"
    "  serializedVersion: 2\n"
    "  defaultReferences: []\n"
    "  executionOrder: 0\n"
    "  icon: {{instanceID: 0}}\n"
    "  userData: \n"
    "  assetBundleName: \n"
    "  assetBundleVariant: \n"
)

TYPE_DECL_RE = re.compile(r"\b(?:class|struct|interface|enum|record)\s+([A-Za-z_]\w*)")


# --------------------------------------------------------------------------- #
# Утилиты
# --------------------------------------------------------------------------- #
class GitError(RuntimeError):
    pass


def run_git(args, cwd, check=True):
    proc = subprocess.run(
        ["git", *args], cwd=str(cwd), capture_output=True,
        text=True, encoding="utf-8", errors="replace",
    )
    if check and proc.returncode != 0:
        raise GitError("git {} -> код {}\n{}".format(
            " ".join(args), proc.returncode, (proc.stdout + proc.stderr).strip()))
    return proc


def rel_to_repo(path: Path, repo_root: Path) -> str:
    return os.path.relpath(str(path), str(repo_root)).replace(os.sep, "/")


def _root(word: str) -> str:
    return word[:4].lower()


def _distinct_roots(parts) -> bool:
    roots = [_root(p) for p in parts]
    return len(set(roots)) == len(roots)


def gen_name(topic: dict, rng: random.Random, used: set) -> str:
    """Случайное имя в стиле проекта. К содержимому скрипта не привязано."""
    heads = topic["heads"] + GENERIC_HEADS
    tails = topic["tails"] + GENERIC_TAILS
    for _ in range(500):
        style = rng.random()
        h, t = rng.choice(heads), rng.choice(tails)
        if style < 0.50:                       # VyborKustov
            parts = [h, t]
        elif style < 0.66:                     # MenuVkladkiSekcii
            parts = [h, t, rng.choice(tails)]
        elif style < 0.80:                     # DzhoystikNavigatsiyaInventarya
            parts = [h, rng.choice(heads), t]
        elif style < 0.88:                     # GazonTile / KlumbaTile
            parts = [rng.choice(TILE_HEADS), "Tile"]
        elif style < 0.94:                     # UniversalSekciya
            parts = [rng.choice(ADJ_HEADS), h]
        else:                                  # PrefabSpawner / DebugAllActions
            parts = [rng.choice(ENG_HEADS), rng.choice(ENG_TAILS)]
        if not _distinct_roots(parts):
            continue
        name = "".join(parts)
        if len(name) > 38 or name.lower() in used:
            continue
        return name
    raise RuntimeError("Не смог придумать уникальное имя (слишком много занятых?)")


def rename_types(text: str, source_stem: str, new_stem: str) -> str:
    """Переименовывает объявленные в файле типы, чтобы не было CS0101 в Unity."""
    decls = []
    for m in TYPE_DECL_RE.finditer(text):
        n = m.group(1)
        if n not in decls:
            decls.append(n)
    if not decls:
        return text
    primary = source_stem if source_stem in decls else decls[0]
    mapping = {primary: new_stem}
    for n in decls:
        if n != primary:
            mapping[n] = new_stem + n
    pattern = re.compile(r"\b(" + "|".join(
        sorted((re.escape(k) for k in mapping), key=len, reverse=True)) + r")\b")
    return pattern.sub(lambda m: mapping[m.group(1)], text)


def copy_script(src: Path, dst: Path, do_rename: bool) -> None:
    raw = src.read_bytes()
    had_bom = raw.startswith(codecs.BOM_UTF8)
    try:
        text = raw.decode("utf-8-sig")
        encoding = "utf-8-sig" if had_bom else "utf-8"
    except UnicodeDecodeError:
        text = raw.decode("cp1251")
        encoding = "cp1251"
    if do_rename:
        text = rename_types(text, src.stem, dst.stem)
    dst.write_bytes(text.encode(encoding))   # переносы строк сохраняются как есть


def build_plan(rng, sources, used, count, min_files, max_files):
    topics = rng.sample(TOPICS, k=min(count, len(TOPICS)))
    while len(topics) < count:
        topics.append(rng.choice(TOPICS))
    templates = rng.sample(MESSAGE_TEMPLATES, k=min(count, len(MESSAGE_TEMPLATES)))
    while len(templates) < count:
        templates.append(rng.choice(MESSAGE_TEMPLATES))

    pool, plan = [], []
    for i in range(count):
        files = []
        for _ in range(rng.randint(min_files, max_files)):
            if not pool:
                pool = list(sources)
                rng.shuffle(pool)
            src = pool.pop()
            name = gen_name(topics[i], rng, used)
            used.add(name.lower())
            files.append((src, name))
        plan.append({"files": files, "message": templates[i].format(**topics[i]["ru"])})
    return plan


# --------------------------------------------------------------------------- #
# main
# --------------------------------------------------------------------------- #
def main(argv=None) -> int:
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")

    ap = argparse.ArgumentParser(description="10 коммитов с новыми скриптами в Obed")
    ap.add_argument("--scripts-dir", type=Path, default=DEFAULT_SCRIPTS_DIR)
    ap.add_argument("--source", default=DEFAULT_SOURCE, help="папка-донор относительно scripts-dir")
    ap.add_argument("--dest", default=DEFAULT_DEST, help="папка-приёмник относительно scripts-dir")
    ap.add_argument("--count", type=int, default=10, help="сколько коммитов (по умолчанию 10)")
    ap.add_argument("--min-files", type=int, default=2)
    ap.add_argument("--max-files", type=int, default=3)
    ap.add_argument("--seed", type=int, default=None, help="для воспроизводимого плана")
    ap.add_argument("--dry-run", action="store_true", help="только показать план")
    ap.add_argument("--no-rename", action="store_true",
                    help="не переименовывать классы внутри копий (байт-в-байт копия)")
    ap.add_argument("--meta", action="store_true", help="сразу создавать .cs.meta и коммитить их")
    ap.add_argument("--force-add", action="store_true", help="git add -f, если папка в .gitignore")
    args = ap.parse_args(argv)

    scripts_dir = args.scripts_dir.resolve()
    src_dir = (scripts_dir / args.source).resolve()
    dst_dir = (scripts_dir / args.dest).resolve()

    if not src_dir.is_dir():
        print(f"Нет папки-донора: {src_dir}", file=sys.stderr)
        return 1
    sources = sorted(src_dir.glob("*.cs"))
    if len(sources) < args.max_files:
        print(f"В {src_dir} слишком мало .cs ({len(sources)})", file=sys.stderr)
        return 1

    rng = random.Random(args.seed)
    used = {p.stem.lower() for p in scripts_dir.rglob("*.cs")}
    plan = build_plan(rng, sources, used, args.count, args.min_files, args.max_files)

    print(f"Донор:   {src_dir}\nПриёмник:{dst_dir}\nКоммитов: {args.count}\n")
    for i, step in enumerate(plan, 1):
        names = ", ".join(n + ".cs" for _, n in step["files"])
        print(f"[{i:>2}/{args.count}] {names}\n         «{step['message']}»")
    if args.dry_run:
        print("\n--dry-run: ничего не записано и не закоммичено.")
        return 0

    # --- проверки git -------------------------------------------------------
    try:
        run_git(["--version"], cwd=scripts_dir)
        repo_root = Path(run_git(["rev-parse", "--show-toplevel"], cwd=scripts_dir).stdout.strip())
        for key in ("user.name", "user.email"):
            if run_git(["config", key], cwd=repo_root, check=False).returncode != 0:
                print(f"Не задан git {key}. Укажи: git config --global {key} \"...\"", file=sys.stderr)
                return 1
        dst_dir.mkdir(parents=True, exist_ok=True)
        dst_rel = rel_to_repo(dst_dir, repo_root)
        ign = run_git(["check-ignore", "-v", "--", dst_rel], cwd=repo_root, check=False)
        if ign.returncode == 0 and not args.force_add:
            print(f"Папка {dst_rel} игнорируется git:\n{ign.stdout.strip()}\n"
                  f"Поправь .gitignore или запусти с --force-add.", file=sys.stderr)
            return 1
        if run_git(["diff", "--cached", "--quiet"], cwd=repo_root, check=False).returncode != 0:
            print("Внимание: в индексе уже есть посторонние изменения — "
                  "они НЕ попадут в эти коммиты (commit по pathspec).\n")
    except (GitError, FileNotFoundError) as e:
        print(f"git недоступен/ошибка: {e}", file=sys.stderr)
        return 1

    # --- выполнение ---------------------------------------------------------
    print()
    done = 0
    for i, step in enumerate(plan, 1):
        created = []
        try:
            for src_path, name in step["files"]:
                target = dst_dir / f"{name}.cs"
                copy_script(src_path, target, do_rename=not args.no_rename)
                created.append(target)
                if args.meta:
                    meta = dst_dir / f"{name}.cs.meta"
                    meta.write_bytes(META_TEMPLATE.format(guid=uuid.uuid4().hex).encode("utf-8"))
                    created.append(meta)

            rel = [rel_to_repo(p, repo_root) for p in created]
            add_args = ["add"] + (["--force"] if args.force_add else []) + ["--", *rel]
            run_git(add_args, cwd=repo_root)

            with tempfile.NamedTemporaryFile("w", encoding="utf-8", suffix=".txt", delete=False) as fh:
                fh.write(step["message"] + "\n")
                msg_file = fh.name
            try:
                run_git(["-c", "i18n.commitEncoding=UTF-8", "commit", "-F", msg_file, "--", *rel],
                        cwd=repo_root)
            finally:
                os.unlink(msg_file)

            sha = run_git(["rev-parse", "--short", "HEAD"], cwd=repo_root).stdout.strip()
            done += 1
            print(f"[{i:>2}/{args.count}] {sha}  {step['message']}")
            for p in created:
                print(f"          + {rel_to_repo(p, repo_root)}")
        except Exception as e:
            rel = [rel_to_repo(p, repo_root) for p in created]
            if rel:
                run_git(["reset", "-q", "--", *rel], cwd=repo_root, check=False)
            for p in created:
                try:
                    p.unlink()
                except OSError:
                    pass
            print(f"\nШаг {i} не удался, файлы откатаны: {e}", file=sys.stderr)
            print(f"Успешно создано коммитов: {done}", file=sys.stderr)
            return 1

    print(f"\nГотово: {done} коммитов.\n")
    print(run_git(["log", "--oneline", "-n", str(args.count)], cwd=repo_root).stdout)
    return 0


if __name__ == "__main__":
    try:
        sys.exit(main())
    except KeyboardInterrupt:
        print("\nПрервано.", file=sys.stderr)
        sys.exit(130)