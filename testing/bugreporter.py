# -*- coding: utf-8 -*-
"""
Баг трекер — просмотр и управление багами проекта.

Баги хранятся в папке CardsBR (рядом с этим файлом / с exe).
Каждая карточка приложения — файл вида AppName.app.json.
Все изменения (добавление, редактирование, удаление) сразу
сохраняются в JSON-файл.

Запуск: двойной клик по BugReporterPro.exe
"""

import json
import os
import re
import sys
import tempfile
from datetime import datetime

import customtkinter as ctk
from tkinter import messagebox


# ---------------------------------------------------------------------------
# Оформление
# ---------------------------------------------------------------------------

FONT = "Segoe UI"

SEVERITIES = ["Критическая", "Высокая", "Средняя", "Низкая", "Тривиальная"]
PRIORITIES = ["Высокий", "Средний", "Низкий"]
STATUSES = ["Открыт", "В работе", "Исправлен", "Закрыт", "Отклонён"]

DONE_STATUSES = ("Исправлен", "Закрыт")

SEVERITY_RANK = {"Критическая": 0, "Высокая": 1, "Средняя": 2, "Низкая": 3, "Тривиальная": 4}
SEVERITY_COLOR = {
    "Критическая": "#ff4757",
    "Высокая": "#ff6b6b",
    "Средняя": "#ffa502",
    "Низкая": "#70a1ff",
    "Тривиальная": "#a4b0be",
}
STATUS_COLOR = {
    "Открыт": "#e74c3c",
    "В работе": "#f39c12",
    "Исправлен": "#2ecc71",
    "Закрыт": "#95a5a6",
    "Отклонён": "#8e44ad",
}

CARD_PATTERN = re.compile(r"^(.+)\.app\.json$")


def get_base_dir():
    """Папка, где лежит скрипт (или exe при запуске из PyInstaller)."""
    if getattr(sys, "frozen", False):
        return os.path.dirname(sys.executable)
    return os.path.dirname(os.path.abspath(__file__))


def get_cards_dir():
    folder = os.path.join(get_base_dir(), "CardsBR")
    os.makedirs(folder, exist_ok=True)
    return folder


def now_str():
    return datetime.now().strftime("%Y-%m-%d %H:%M")


def save_json(path, data):
    """Атомарно записать данные в JSON-файл."""
    fd, tmp_path = tempfile.mkstemp(prefix="tmp_", suffix=".tmp", dir=os.path.dirname(path) or ".")
    try:
        with os.fdopen(fd, "w", encoding="utf-8") as f:
            json.dump(data, f, ensure_ascii=False, indent=2)
        os.replace(tmp_path, path)
    except Exception:
        if os.path.exists(tmp_path):
            try:
                os.remove(tmp_path)
            except OSError:
                pass
        raise


def load_cards():
    """Загрузить все карточки приложений из папки CardsBR."""
    cards = []
    folder = get_cards_dir()
    for fname in sorted(os.listdir(folder)):
        if not CARD_PATTERN.match(fname):
            continue
        path = os.path.join(folder, fname)
        try:
            with open(path, "r", encoding="utf-8") as f:
                data = json.load(f)
            if isinstance(data, dict):
                data.setdefault("name", fname)
                data.setdefault("description", "")
                data.setdefault("bugs", [])
                data["_path"] = path
                cards.append(data)
        except Exception:
            continue
    return cards


def next_bug_id(card):
    """Следующий свободный ID бага. Продолжает префикс существующих ID
    (ZVR-001... -> ZVR-018). Если багов ещё нет — берёт буквы из имени."""
    bugs = card.get("bugs", [])
    prefixes, nums = [], []
    for bug in bugs:
        m = re.match(r"^([A-Z]+)-(\d+)$", bug.get("id", ""))
        if m:
            prefixes.append(m.group(1))
            nums.append(int(m.group(2)))

    if prefixes:
        prefix = max(set(prefixes), key=prefixes.count)
    else:
        name = card.get("name", "App").strip()
        words = re.split(r"[\s\-_]+", name)
        prefix = "".join(w[0] for w in words if w).upper()[:4] or "BUG"

    return "%s-%03d" % (prefix, max(nums, default=0) + 1)


def get_bug_word(n):
    """1 баг, 2 бага, 5 багов."""
    n = abs(int(n))
    if 11 <= n % 100 <= 19:
        return "багов"
    if n % 10 == 1:
        return "баг"
    if 2 <= n % 10 <= 4:
        return "бага"
    return "багов"


# ---------------------------------------------------------------------------
# Диалог добавления / редактирования бага
# ---------------------------------------------------------------------------

class BugEditDialog(ctk.CTkToplevel):
    """Модальное окно с формой бага. Результат — в self.result (dict или None)."""

    def __init__(self, parent, dialog_title, bug):
        super().__init__(parent)
        self.result = None
        self._bug = bug

        self.title(dialog_title)
        self.geometry("680x720")
        self.minsize(600, 560)
        self.transient(parent.winfo_toplevel())
        self.grab_set()

        self._build(bug)

        self.bind("<Escape>", lambda e: self.destroy())
        self.after(50, self.focus_force)

    def _build(self, bug):
        outer = ctk.CTkScrollableFrame(self, fg_color="transparent")
        outer.pack(fill="both", expand=True, padx=16, pady=(14, 6))

        form = ctk.CTkFrame(outer, fg_color="transparent")
        form.pack(fill="both", expand=True)
        form.grid_columnconfigure(1, weight=1)

        self.id_var = ctk.StringVar(value=bug.get("id", ""))
        self.title_var = ctk.StringVar(value=bug.get("title", ""))
        self.component_var = ctk.StringVar(value=bug.get("component", ""))
        self.severity_var = ctk.StringVar(value=bug.get("severity", "Средняя"))
        self.priority_var = ctk.StringVar(value=bug.get("priority", "Средний"))
        self.status_var = ctk.StringVar(value=bug.get("status", "Открыт"))

        self._entry_row(form, 0, "Номер (ID):", self.id_var, "Например: ZVR-018")
        self._entry_row(form, 1, "Название бага: *", self.title_var, "Кратко: что сломалось")
        self._entry_row(form, 2, "Компонент:", self.component_var, "Скрипт, сцена или модуль")
        self._option_row(form, 3, "Серьёзность:", self.severity_var, SEVERITIES)
        self._option_row(form, 4, "Приоритет:", self.priority_var, PRIORITIES)
        self._option_row(form, 5, "Статус:", self.status_var, STATUSES)

        self.steps_text = self._text_row(form, 6, "Шаги воспроизведения:")
        self.expected_text = self._text_row(form, 7, "Ожидалось:")
        self.actual_text = self._text_row(form, 8, "Фактически:")
        self.fix_text = self._text_row(form, 9, "Как исправлено:")

        self.steps_text.insert("1.0", bug.get("steps", ""))
        self.expected_text.insert("1.0", bug.get("expected", ""))
        self.actual_text.insert("1.0", bug.get("actual", ""))
        self.fix_text.insert("1.0", bug.get("fix", ""))

        # Кнопки
        buttons = ctk.CTkFrame(self, fg_color="transparent", height=56)
        buttons.pack(fill="x", padx=16, pady=(4, 12))
        buttons.pack_propagate(False)

        self.error_label = ctk.CTkLabel(
            buttons, text="",
            font=ctk.CTkFont(family=FONT, size=12, weight="bold"),
            text_color="#ff6b6b",
        )
        self.error_label.pack(side="left", padx=6)

        ctk.CTkButton(
            buttons, text="Отмена", width=120, height=36,
            fg_color="gray40", hover_color="gray30",
            font=ctk.CTkFont(family=FONT, size=13),
            command=self.destroy,
        ).pack(side="right", padx=(6, 0))

        ctk.CTkButton(
            buttons, text="💾 Сохранить", width=160, height=36,
            fg_color="#2ecc71", hover_color="#27ae60",
            font=ctk.CTkFont(family=FONT, size=13, weight="bold"),
            command=self._on_save,
        ).pack(side="right")

    def _entry_row(self, form, row, label, var, placeholder=""):
        ctk.CTkLabel(
            form, text=label,
            font=ctk.CTkFont(family=FONT, size=13, weight="bold"),
        ).grid(row=row, column=0, sticky="nw", padx=(2, 10), pady=(8, 0))
        ctk.CTkEntry(
            form, textvariable=var, height=34,
            placeholder_text=placeholder,
            font=ctk.CTkFont(family=FONT, size=13),
        ).grid(row=row, column=1, sticky="ew", pady=(6, 0))

    def _option_row(self, form, row, label, var, values):
        ctk.CTkLabel(
            form, text=label,
            font=ctk.CTkFont(family=FONT, size=13, weight="bold"),
        ).grid(row=row, column=0, sticky="nw", padx=(2, 10), pady=(8, 0))
        ctk.CTkOptionMenu(
            form, variable=var, values=values, height=34, width=220,
            font=ctk.CTkFont(family=FONT, size=13),
            dropdown_font=ctk.CTkFont(family=FONT, size=13),
        ).grid(row=row, column=1, sticky="w", pady=(6, 0))

    def _text_row(self, form, row, label):
        ctk.CTkLabel(
            form, text=label,
            font=ctk.CTkFont(family=FONT, size=13, weight="bold"),
        ).grid(row=row, column=0, sticky="nw", padx=(2, 10), pady=(8, 0))
        box = ctk.CTkTextbox(
            form, height=64,
            font=ctk.CTkFont(family=FONT, size=13),
        )
        box.grid(row=row, column=1, sticky="ew", pady=(6, 0))
        return box

    def _on_save(self):
        title = self.title_var.get().strip()
        if not title:
            self.error_label.configure(text="⚠ Укажите название бага")
            return

        self.result = {
            "id": self.id_var.get().strip() or self._bug.get("id", "BUG-001"),
            "title": title,
            "component": self.component_var.get().strip(),
            "severity": self.severity_var.get(),
            "priority": self.priority_var.get(),
            "status": self.status_var.get(),
            "steps": self.steps_text.get("1.0", "end").strip(),
            "expected": self.expected_text.get("1.0", "end").strip(),
            "actual": self.actual_text.get("1.0", "end").strip(),
            "fix": self.fix_text.get("1.0", "end").strip(),
            "created": self._bug.get("created", now_str()),
        }
        self.destroy()


# ---------------------------------------------------------------------------
# Главное окно
# ---------------------------------------------------------------------------

class BugTracker(ctk.CTk):
    def __init__(self):
        super().__init__()

        ctk.set_appearance_mode("dark")
        ctk.set_default_color_theme("blue")

        self.title("Баг трекер")
        self.geometry("1120x780")
        self.minsize(920, 620)

        self.cards = load_cards()
        self.current_card_index = 0
        self.filter_severity = "Все"
        self.search_text = ""
        self.expanded_ids = set()

        self._build_header()
        self._build_progress()
        self._build_controls()
        self._build_list()
        self._build_statusbar()

        self.refresh_all()

    # ---- Верхняя часть ----------------------------------------------------

    def _build_header(self):
        header = ctk.CTkFrame(self, fg_color=("gray88", "gray16"), corner_radius=14)
        header.pack(fill="x", padx=14, pady=(14, 8))

        left = ctk.CTkFrame(header, fg_color="transparent")
        left.pack(side="left", padx=18, pady=14, fill="x", expand=True)

        ctk.CTkLabel(
            left, text="🐞 Баг трекер",
            font=ctk.CTkFont(family=FONT, size=26, weight="bold"),
        ).pack(anchor="w")

        self.app_subtitle = ctk.CTkLabel(
            left, text="",
            font=ctk.CTkFont(family=FONT, size=13),
            text_color=("#555", "#9aa4b0"),
            justify="left",
        )
        self.app_subtitle.pack(anchor="w", pady=(2, 0))

        if len(self.cards) > 1:
            names = [c.get("name", "Приложение") for c in self.cards]
            self.app_selector = ctk.CTkSegmentedButton(
                header, values=names,
                command=self._on_app_selected,
                font=ctk.CTkFont(family=FONT, size=13),
            )
            self.app_selector.set(names[0])
            self.app_selector.pack(side="right", padx=18, pady=14)

    def _on_app_selected(self, name):
        for i, card in enumerate(self.cards):
            if card.get("name") == name:
                self.current_card_index = i
                break
        self.expanded_ids.clear()
        self.refresh_all()

    # ---- Прогресс ----------------------------------------------------------

    def _build_progress(self):
        self.progress_frame = ctk.CTkFrame(self, fg_color="transparent")
        self.progress_frame.pack(fill="x", padx=16, pady=(4, 2))

        self.progress_label = ctk.CTkLabel(
            self.progress_frame, text="",
            font=ctk.CTkFont(family=FONT, size=14, weight="bold"),
        )
        self.progress_label.pack(side="left")

        self.progress_bar = ctk.CTkProgressBar(
            self.progress_frame, height=16, corner_radius=8,
            progress_color="#2ecc71",
        )
        self.progress_bar.pack(side="left", fill="x", expand=True, padx=(16, 4), pady=8)
        self.progress_bar.set(0)

        self.progress_percent = ctk.CTkLabel(
            self.progress_frame, text="",
            font=ctk.CTkFont(family=FONT, size=14, weight="bold"),
            text_color="#2ecc71",
        )
        self.progress_percent.pack(side="left", padx=(4, 0))

    # ---- Поиск, фильтр, добавление ------------------------------------------

    def _build_controls(self):
        controls = ctk.CTkFrame(self, fg_color="transparent")
        controls.pack(fill="x", padx=16, pady=(4, 6))

        self.search_entry = ctk.CTkEntry(
            controls, height=38,
            placeholder_text="🔍  Поиск по названию, номеру или компоненту…",
            font=ctk.CTkFont(family=FONT, size=13),
        )
        self.search_entry.pack(side="left", fill="x", expand=True, padx=(0, 10))
        self.search_entry.bind("<KeyRelease>", self._on_search)

        ctk.CTkButton(
            controls, text="＋ Добавить баг", width=170, height=38,
            fg_color="#2ecc71", hover_color="#27ae60",
            font=ctk.CTkFont(family=FONT, size=13, weight="bold"),
            command=self.add_bug,
        ).pack(side="left")

        filter_row = ctk.CTkFrame(self, fg_color="transparent")
        filter_row.pack(fill="x", padx=16, pady=(0, 4))

        ctk.CTkLabel(
            filter_row, text="Фильтр по серьёзности:",
            font=ctk.CTkFont(family=FONT, size=12),
            text_color=("#666", "#8a94a0"),
        ).pack(side="left", padx=(2, 8))

        self.filter_buttons = ctk.CTkSegmentedButton(
            filter_row,
            values=["Все", "Критические", "Высокие", "Средние", "Низкие"],
            command=self._on_filter,
            font=ctk.CTkFont(family=FONT, size=12),
        )
        self.filter_buttons.set("Все")
        self.filter_buttons.pack(side="left")

    def _on_search(self, _event=None):
        self.search_text = self.search_entry.get().strip().lower()
        self.refresh_list()

    def _on_filter(self, value):
        self.filter_severity = value
        self.refresh_list()

    # ---- Список багов --------------------------------------------------------

    def _build_list(self):
        self.list_scroll = ctk.CTkScrollableFrame(self, fg_color="transparent")
        self.list_scroll.pack(fill="both", expand=True, padx=12, pady=(2, 4))

    def _build_statusbar(self):
        self.status_label = ctk.CTkLabel(
            self, text="", anchor="w",
            font=ctk.CTkFont(family=FONT, size=12),
            text_color=("#666", "#8a94a0"),
        )
        self.status_label.pack(fill="x", padx=18, pady=(0, 10))

    # ---- Сохранение в JSON ----------------------------------------------------

    def current_card(self):
        if not self.cards:
            return None
        return self.cards[self.current_card_index]

    def _persist(self):
        """Сохранить текущую карточку в её JSON-файл."""
        card = self.current_card()
        if not card:
            return
        path = card.get("_path")
        if not path:
            return
        data = {k: v for k, v in card.items() if not k.startswith("_")}
        data["modified"] = now_str()
        try:
            save_json(path, data)
            card["modified"] = data["modified"]
            self.status_label.configure(
                text=f"Сохранено в файл: {os.path.basename(path)}   ({now_str()})"
            )
        except Exception as e:
            messagebox.showerror("Ошибка сохранения", f"Не удалось записать файл:\n{e}")

    # ---- Добавление / редактирование / удаление ---------------------------------

    def add_bug(self):
        card = self.current_card()
        if not card:
            return
        new_bug = {
            "id": next_bug_id(card),
            "title": "",
            "component": "",
            "severity": "Средняя",
            "priority": "Средний",
            "status": "Открыт",
            "steps": "",
            "expected": "",
            "actual": "",
            "fix": "",
            "created": now_str(),
        }
        dialog = BugEditDialog(self, "Новый баг", new_bug)
        self.wait_window(dialog)
        if dialog.result:
            card["bugs"].append(dialog.result)
            self._persist()
            self.expanded_ids.add(dialog.result["id"])
            self.refresh_all()

    def edit_bug(self, bug_id):
        card = self.current_card()
        if not card:
            return
        bug = self._find_bug(bug_id)
        if not bug:
            return
        old_id = bug.get("id", "")
        dialog = BugEditDialog(self, f"Редактирование бага {old_id}", dict(bug))
        self.wait_window(dialog)
        if dialog.result:
            bug.update(dialog.result)
            if bug.get("id") != old_id:
                self.expanded_ids.discard(old_id)
                self.expanded_ids.add(bug.get("id"))
            self._persist()
            self.refresh_all()

    def delete_bug(self, bug_id):
        card = self.current_card()
        if not card:
            return
        bug = self._find_bug(bug_id)
        if not bug:
            return
        if not messagebox.askyesno(
            "Удалить баг?",
            f"Баг {bug.get('id')}: {bug.get('title', '')}\n\n"
            "Он будет удалён из JSON-файла безвозвратно. Продолжить?",
        ):
            return
        card["bugs"] = [b for b in card["bugs"] if b is not bug]
        self.expanded_ids.discard(bug_id)
        self._persist()
        self.refresh_all()

    def _find_bug(self, bug_id):
        card = self.current_card()
        if not card:
            return None
        for bug in card.get("bugs", []):
            if bug.get("id") == bug_id:
                return bug
        return None

    # ---- Обновление -----------------------------------------------------------

    def refresh_all(self):
        card = self.current_card()
        if card:
            self.app_subtitle.configure(text=card.get("description", "").strip())
        self.refresh_progress()
        self.refresh_list()

    def refresh_progress(self):
        card = self.current_card()
        bugs = card.get("bugs", []) if card else []
        total = len(bugs)
        done = sum(1 for b in bugs if b.get("status") in DONE_STATUSES)

        if total == 0:
            self.progress_label.configure(text="Багов пока нет — нажмите «＋ Добавить баг»")
            self.progress_bar.set(0)
            self.progress_percent.configure(text="")
            return

        if done == total:
            self.progress_label.configure(
                text=f"✅ Все баги исправлены — {total} {get_bug_word(total)}",
                text_color="#2ecc71",
            )
        else:
            self.progress_label.configure(
                text=f"Исправлено {done} из {total} ({total - done} осталось)",
                text_color=("#333", "#dfe4ea"),
            )
        self.progress_bar.set(done / total)
        self.progress_percent.configure(text=f"{round(done / total * 100)}%")

    def filtered_bugs(self):
        card = self.current_card()
        if not card:
            return []
        bugs = list(card.get("bugs", []))

        if self.filter_severity == "Критические":
            bugs = [b for b in bugs if b.get("severity") == "Критическая"]
        elif self.filter_severity == "Высокие":
            bugs = [b for b in bugs if b.get("severity") == "Высокая"]
        elif self.filter_severity == "Средние":
            bugs = [b for b in bugs if b.get("severity") == "Средняя"]
        elif self.filter_severity == "Низкие":
            bugs = [b for b in bugs if b.get("severity") in ("Низкая", "Тривиальная")]

        if self.search_text:
            bugs = [
                b for b in bugs
                if self.search_text in b.get("title", "").lower()
                or self.search_text in b.get("id", "").lower()
                or self.search_text in b.get("component", "").lower()
            ]

        bugs.sort(key=lambda b: (SEVERITY_RANK.get(b.get("severity", ""), 9), b.get("id", "")))
        return bugs

    def refresh_list(self):
        for widget in self.list_scroll.winfo_children():
            widget.destroy()

        card = self.current_card()
        if not card:
            ctk.CTkLabel(
                self.list_scroll,
                text="Карточки с багами не найдены.\n\nПоложите файл вида «Имя.app.json»\nв папку CardsBR рядом с программой.",
                font=ctk.CTkFont(family=FONT, size=14),
                text_color=("#777", "#8a94a0"),
                justify="center",
            ).pack(pady=60)
            self.status_label.configure(text="Нет данных")
            return

        bugs = self.filtered_bugs()
        total = len(card.get("bugs", []))

        if not bugs:
            ctk.CTkLabel(
                self.list_scroll,
                text="Ничего не найдено.\nИзмените поиск или фильтр.",
                font=ctk.CTkFont(family=FONT, size=14),
                text_color=("#777", "#8a94a0"),
                justify="center",
            ).pack(pady=60)
            self.status_label.configure(text=f"Показано 0 из {total}")
            return

        for bug in bugs:
            self._create_bug_card(bug)

        if not self.status_label.cget("text").startswith("Сохранено"):
            self.status_label.configure(text=f"Показано {len(bugs)} из {total} {get_bug_word(total)}")

    # ---- Карточка бага ---------------------------------------------------------

    def _create_bug_card(self, bug):
        bug_id = bug.get("id", "???")
        status = bug.get("status", "Открыт")
        severity = bug.get("severity", "Средняя")
        sev_color = SEVERITY_COLOR.get(severity, "#a4b0be")
        st_color = STATUS_COLOR.get(status, "#95a5a6")
        is_open = bug_id in self.expanded_ids

        card = ctk.CTkFrame(
            self.list_scroll,
            fg_color=("gray90", "gray18") if not is_open else ("gray84", "gray22"),
            corner_radius=12,
        )
        card.pack(fill="x", pady=5, padx=4)
        card.grid_columnconfigure(2, weight=1)

        stripe = ctk.CTkFrame(card, width=5, corner_radius=3, fg_color=sev_color)
        stripe.grid(row=0, column=0, rowspan=2, sticky="ns", padx=(6, 0), pady=8)

        arrow = ctk.CTkLabel(
            card, text="▼" if is_open else "▶",
            font=ctk.CTkFont(family=FONT, size=12),
            text_color=("#888", "#8a94a0"),
            width=22,
        )
        arrow.grid(row=0, column=1, sticky="nw", padx=(6, 0), pady=(12, 0))

        head = ctk.CTkFrame(card, fg_color="transparent")
        head.grid(row=0, column=2, sticky="ew", padx=(4, 10), pady=(8, 0))
        head.grid_columnconfigure(1, weight=1)

        id_label = ctk.CTkLabel(
            head, text=bug_id,
            font=ctk.CTkFont(family=FONT, size=13, weight="bold"),
            text_color=sev_color,
        )
        id_label.grid(row=0, column=0, sticky="nw", padx=(0, 10))

        title_label = ctk.CTkLabel(
            head, text=bug.get("title", "(без названия)"),
            font=ctk.CTkFont(family=FONT, size=15, weight="bold"),
            justify="left", anchor="w",
        )
        title_label.grid(row=0, column=1, sticky="ew")

        badges = ctk.CTkFrame(card, fg_color="transparent")
        badges.grid(row=1, column=2, sticky="w", padx=(4, 10), pady=(4, 8))

        component = bug.get("component", "").strip()
        if component:
            self._badge(badges, component, "#57606f", ("#ffffff", "#dfe4ea")).pack(side="left", padx=(0, 6))
        self._badge(badges, severity, sev_color, "white").pack(side="left", padx=(0, 6))
        self._badge(
            badges,
            "✔ " + status if status in DONE_STATUSES else status,
            st_color, "white",
        ).pack(side="left")

        for w in (card, arrow, head, id_label, title_label, badges):
            w.bind("<Button-1>", lambda e, bid=bug_id: self._toggle_bug(bid))
        for w in badges.winfo_children():
            w.bind("<Button-1>", lambda e, bid=bug_id: self._toggle_bug(bid))

        if is_open:
            self._build_details(card, bug)

        def _wrap(event, lbl=title_label):
            lbl.configure(wraplength=max(event.width - 260, 200))
        card.bind("<Configure>", _wrap)

    def _badge(self, parent, text, bg, fg):
        return ctk.CTkLabel(
            parent, text=f"  {text}  ",
            font=ctk.CTkFont(family=FONT, size=11, weight="bold"),
            fg_color=bg, text_color=fg,
            corner_radius=10, height=22,
        )

    def _build_details(self, card, bug):
        bug_id = bug.get("id", "???")
        details = ctk.CTkFrame(card, corner_radius=10, fg_color=("gray84", "gray20"))
        details.grid(row=2, column=1, columnspan=2, sticky="ew", padx=(14, 12), pady=(0, 10))

        sections = [
            ("Шаги воспроизведения", bug.get("steps", ""), "#f39c12"),
            ("Ожидалось", bug.get("expected", ""), "#70a1ff"),
            ("Фактически", bug.get("actual", ""), "#ff6b6b"),
            ("Как исправлено", bug.get("fix", ""), "#2ecc71"),
        ]
        for title, text, color in sections:
            if not text.strip():
                continue
            ctk.CTkLabel(
                details, text=title.upper(),
                font=ctk.CTkFont(family=FONT, size=11, weight="bold"),
                text_color=color,
            ).pack(anchor="w", padx=14, pady=(10, 0))
            ctk.CTkLabel(
                details, text=text,
                font=ctk.CTkFont(family=FONT, size=13),
                justify="left", anchor="w",
            ).pack(fill="x", padx=14, pady=(2, 0))

        # Кнопки действий
        actions = ctk.CTkFrame(details, fg_color="transparent")
        actions.pack(fill="x", padx=10, pady=(12, 8))

        ctk.CTkButton(
            actions, text="🗑 Удалить", width=130, height=32,
            fg_color="#e74c3c", hover_color="#c0392b",
            font=ctk.CTkFont(family=FONT, size=12),
            command=lambda bid=bug_id: self.delete_bug(bid),
        ).pack(side="right", padx=(6, 4))

        ctk.CTkButton(
            actions, text="✏️ Редактировать", width=160, height=32,
            fg_color="#3498db", hover_color="#2980b9",
            font=ctk.CTkFont(family=FONT, size=12, weight="bold"),
            command=lambda bid=bug_id: self.edit_bug(bid),
        ).pack(side="right")

    def _toggle_bug(self, bug_id):
        if bug_id in self.expanded_ids:
            self.expanded_ids.discard(bug_id)
        else:
            self.expanded_ids.add(bug_id)
        self.refresh_list()


# ---------------------------------------------------------------------------
# Точка входа
# ---------------------------------------------------------------------------

def main():
    app = BugTracker()
    app.mainloop()


if __name__ == "__main__":
    main()
