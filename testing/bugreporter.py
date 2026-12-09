# -*- coding: utf-8 -*-
"""
BugReporter Pro — карточки приложений со списком багов внутри.
Красивое оформление через customtkinter (тёмная тема, скруглённые углы).

Структура данных:
  Карточка приложения = один файл AppName.app.json
  {
    "name": "Zelen-VR",
    "description": "...",
    "created": "2026-12-02 14:00",
    "modified": "2026-12-02 14:30",
    "bugs": [
      {
        "id": "ZVR-001",
        "title": "...",
        "component": "...",
        "severity": "Высокая|Средняя|Низкая|Критическая",
        "priority": "Высокий|Средний|Низкий",
        "status": "Открыт|В работе|Исправлен|Закрыт|Отклонён",
        "steps": "...",
        "expected": "...",
        "actual": "...",
        "fix": "...",
        "created": "..."
      }
    ]
  }
"""

import json
import os
import sys
import re
from datetime import datetime

try:
    import customtkinter as ctk
    from tkinter import filedialog, messagebox, simpledialog
except ImportError:
    import tkinter as tk
    from tkinter import messagebox
    messagebox.showerror("Ошибка", "Не установлен customtkinter.\nВыполни: pip install customtkinter")
    sys.exit(1)


# ---------------------------------------------------------------------------
# Настройки оформления
# ---------------------------------------------------------------------------

# Цвета статусов (полоска слева у бага)
COLOR_STATUS = {
    "Открыт": "#e74c3c",       # красный
    "В работе": "#f39c12",     # оранжевый
    "Исправлен": "#2ecc71",    # зелёный
    "Закрыт": "#95a5a6",       # серый
    "Отклонён": "#8e44ad",     # фиолетовый
}

# Цвета серьёзности (текст)
COLOR_SEVERITY = {
    "Критическая": "#ff4757",
    "Высокая":     "#ff6b6b",
    "Средняя":     "#ffa502",
    "Низкая":      "#70a1ff",
    "Тривиальная": "#747d8c",
}

ZNACHENIYA_SYERYOZNOSTI = ["Критическая", "Высокая", "Средняя", "Низкая", "Тривиальная"]
ZNACHENIYA_PRIORITETA   = ["Высокий", "Средний", "Низкий"]
ZNACHENIYA_STATUSA      = ["Открыт", "В работе", "Исправлен", "Закрыт", "Отклонён"]


# ---------------------------------------------------------------------------
# Определение папки карточек (рядом с исполняемым файлом или скриптом)
# ---------------------------------------------------------------------------

def get_base_dir():
    """Папка, где лежит скрипт (или exe при упаковке)."""
    if getattr(sys, "frozen", False):
        # Запуск из exe
        return os.path.dirname(sys.executable)
    return os.path.dirname(os.path.abspath(__file__))


def get_cards_dir():
    """Папка для карточек приложений."""
    base = get_base_dir()
    cards_dir = os.path.join(base, "CardsBR")
    os.makedirs(cards_dir, exist_ok=True)
    return cards_dir


def get_testing_dir():
    """Папка Testing (родитель от cards)."""
    return get_base_dir()


# ---------------------------------------------------------------------------
# Логика работы с карточками (без UI)
# ---------------------------------------------------------------------------

FILENAME_PATTERN = re.compile(r"^(.+)\.app\.json$")


def now_str():
    return datetime.now().strftime("%Y-%m-%d %H:%M")


def get_bug_word(n):
    """Правильная форма слова 'баг' для русского языка: 1 баг, 2 бага, 5 багов."""
    n = abs(int(n))
    mod100 = n % 100
    mod10 = n % 10
    if 11 <= mod100 <= 19:
        return "багов"
    if mod10 == 1:
        return "баг"
    if 2 <= mod10 <= 4:
        return "бага"
    return "багов"


def empty_card(name=""):
    """Новая пустая карточка приложения."""
    return {
        "name": name,
        "description": "",
        "created": now_str(),
        "modified": now_str(),
        "bugs": [],
    }


def next_bug_id(card):
    """Следующий ID бага в формате 'XXX-NNN'.
    Если приложение называется 'Zelen-VR' -> ZVR-001, ZVR-002, ...
    Берём первые буквы слов названия (до 4), заглавные, + 3-значный номер.
    """
    name = card.get("name", "App").strip()
    # Разбиваем по пробелам, дефисам, подчёркиваниям
    words = re.split(r"[\s\-_]+", name)
    prefix = "".join(w[0] for w in words if w).upper()[:4]
    if not prefix:
        prefix = "BUG"

    existing_nums = []
    for bug in card.get("bugs", []):
        m = re.match(r"^[A-Z]+-(\d+)$", bug.get("id", ""))
        if m:
            existing_nums.append(int(m.group(1)))

    next_num = max(existing_nums, default=0) + 1
    return "%s-%03d" % (prefix, next_num)


def list_cards(cards_dir):
    """Список всех карточек в папке (пути к файлам), отсортированный."""
    if not os.path.isdir(cards_dir):
        return []
    result = []
    for fname in sorted(os.listdir(cards_dir)):
        if FILENAME_PATTERN.match(fname):
            result.append(os.path.join(cards_dir, fname))
    return result


def load_card(path):
    """Загрузить карточку из файла."""
    with open(path, "r", encoding="utf-8") as f:
        data = json.load(f)
    if not isinstance(data, dict):
        raise ValueError("Некорректный файл карточки")
    data.setdefault("name", "")
    data.setdefault("description", "")
    data.setdefault("created", now_str())
    data.setdefault("modified", now_str())
    data.setdefault("bugs", [])
    return data


def save_card(path, card):
    """Сохранить карточку в файл (атомарно через tmp)."""
    import tempfile
    card = dict(card)
    card["modified"] = now_str()
    tmp_fd, tmp_path = tempfile.mkstemp(prefix="tmp_", suffix=".tmp",
                                         dir=os.path.dirname(path) or ".")
    try:
        with os.fdopen(tmp_fd, "w", encoding="utf-8") as f:
            json.dump(card, f, ensure_ascii=False, indent=2)
        os.replace(tmp_path, path)
    except Exception:
        if os.path.exists(tmp_path):
            try: os.remove(tmp_path)
            except OSError: pass
        raise


def card_path_for_name(cards_dir, name):
    """Путь к файлу карточки по имени приложения."""
    safe = re.sub(r'[^\w\-]+', '_', name.strip()) or "App"
    return os.path.join(cards_dir, "%s.app.json" % safe)


def import_bugs_json(cards_dir):
    """Импорт bugs.json в карточку Zelen-VR (если ещё не существует)."""
    testing_dir = get_testing_dir()
    bugs_json = os.path.join(testing_dir, "bugs.json")
    if not os.path.isfile(bugs_json):
        return None
    target = card_path_for_name(cards_dir, "Zelen-VR")
    if os.path.exists(target):
        return target  # уже импортировано

    try:
        with open(bugs_json, "r", encoding="utf-8") as f:
            bugs = json.load(f)
    except Exception:
        return None

    if not isinstance(bugs, list):
        return None

    # Конвертируем поля bugs.json в формат багов BugReporter
    converted = []
    for b in bugs:
        converted.append({
            "id": b.get("id", "BUG-001"),
            "title": b.get("title", ""),
            "component": b.get("component", ""),
            "severity": b.get("severity", "Средняя"),
            "priority": b.get("priority", "Средний"),
            "status": b.get("status", "Открыт"),
            "steps": b.get("steps", ""),
            "expected": b.get("expected", ""),
            "actual": b.get("actual", ""),
            "fix": b.get("fix", ""),
            "created": now_str(),
        })

    card = {
        "name": "Zelen-VR",
        "description": "VR-проект Unity. Баги из Testing/bugs.json.",
        "created": now_str(),
        "modified": now_str(),
        "bugs": converted,
    }
    save_card(target, card)
    return target


# ---------------------------------------------------------------------------
# UI: главное окно
# ---------------------------------------------------------------------------

class BugReporterApp(ctk.CTk):
    def __init__(self):
        super().__init__()

        # Настройки внешнего вида
        ctk.set_appearance_mode("dark")
        ctk.set_default_color_theme("blue")

        self.title("BugReporter Pro — карточки приложений")
        self.geometry("1280x800")
        self.minsize(1000, 650)

        # Состояние
        self.cards_dir = get_cards_dir()
        self.current_path = None   # путь к открытой карточке
        self.current_data = None   # данные текущей карточки (dict)
        self.selected_bug_index = None  # индекс выбранного бага

        # Автоматический импорт bugs.json при первом запуске
        import_bugs_json(self.cards_dir)

        # Собираем интерфейс
        self._build_ui()
        self.refresh_cards_list()
        
        # Автоматически открываем первую карточку если есть
        paths = list_cards(self.cards_dir)
        if paths:
            self.open_card(paths[0])

    # ---- Построение интерфейса -------------------------------------------

    def _build_ui(self):
        # Шапка с кнопками
        self._build_header()

        # Основной контейнер: левая панель (список карточек) + правая (содержимое)
        self.paned = ctk.CTkFrame(self, fg_color="transparent")
        self.paned.pack(fill="both", expand=True, padx=12, pady=(0, 12))
        self.paned.grid_columnconfigure(1, weight=1)
        self.paned.grid_rowconfigure(0, weight=1)

        # Левая панель: список карточек
        self._build_left_panel()
        # Правая панель: содержимое карточки
        self._build_right_panel()

        # Строка состояния
        self._build_statusbar()

    def _build_header(self):
        header = ctk.CTkFrame(self, fg_color=("gray85", "gray17"), height=56)
        header.pack(fill="x", padx=12, pady=12)
        header.pack_propagate(False)

        # Заголовок слева
        title = ctk.CTkLabel(
            header,
            text="🐞 BugReporter Pro",
            font=ctk.CTkFont(size=20, weight="bold"),
            text_color=("#1a1a1a", "#f0f0f0"),
        )
        title.pack(side="left", padx=16)

        # Кнопки справа
        btn_frame = ctk.CTkFrame(header, fg_color="transparent")
        btn_frame.pack(side="right", padx=12)

        ctk.CTkButton(
            btn_frame, text="+ Новая карта", width=130,
            fg_color="#2ecc71", hover_color="#27ae60",
            font=ctk.CTkFont(weight="bold"),
            command=self.new_card,
        ).pack(side="left", padx=4)

        ctk.CTkButton(
            btn_frame, text="💾 Сохранить карту", width=160,
            fg_color="#3498db", hover_color="#2980b9",
            font=ctk.CTkFont(weight="bold"),
            command=self.save_current,
        ).pack(side="left", padx=4)

        ctk.CTkButton(
            btn_frame, text="🗑️ Удалить карту", width=140,
            fg_color="#e74c3c", hover_color="#c0392b",
            font=ctk.CTkFont(weight="bold"),
            command=self.delete_card,
        ).pack(side="left", padx=4)

    def _build_left_panel(self):
        left = ctk.CTkFrame(self.paned, width=280, fg_color=("gray90", "gray14"))
        left.grid(row=0, column=0, sticky="nsew", padx=(0, 8))
        left.grid_propagate(False)
        left.grid_rowconfigure(1, weight=1)  # Секция багов растягивается
        left.grid_rowconfigure(3, weight=1)  # Список багов растягивается

        # --- Секция приложений ---
        header = ctk.CTkLabel(
            left,
            text="Приложения",
            font=ctk.CTkFont(size=14, weight="bold"),
            text_color=("#333", "#ccc"),
        )
        header.grid(row=0, column=0, pady=(12, 8), padx=12, sticky="w")

        self.cards_scroll = ctk.CTkScrollableFrame(left, fg_color="transparent")
        self.cards_scroll.grid(row=1, column=0, sticky="nsew", padx=8, pady=(0, 8))

        self.cards_count = ctk.CTkLabel(
            left, text="Всего: 0",
            font=ctk.CTkFont(size=11),
            text_color=("#666", "#888"),
        )
        self.cards_count.grid(row=2, column=0, pady=(0, 8))

        # --- Разделитель ---
        sep = ctk.CTkFrame(left, height=2, fg_color=("gray70", "gray30"))
        sep.grid(row=3, column=0, sticky="ew", padx=8, pady=4)

        # --- Секция багов ---
        self.bugs_header_label = ctk.CTkLabel(
            left,
            text="Баги",
            font=ctk.CTkFont(size=14, weight="bold"),
            text_color=("#333", "#ccc"),
        )
        self.bugs_header_label.grid(row=4, column=0, pady=(8, 8), padx=12, sticky="w")

        # Кнопки управления багами
        bugs_btns = ctk.CTkFrame(left, fg_color="transparent")
        bugs_btns.grid(row=5, column=0, pady=(0, 4), padx=8, sticky="ew")

        ctk.CTkButton(
            bugs_btns, text="+ Добавить", width=90, height=28,
            fg_color="#f39c12", hover_color="#d35400",
            font=ctk.CTkFont(size=11, weight="bold"),
            command=self.add_bug,
        ).pack(side="left", padx=2)

        ctk.CTkButton(
            bugs_btns, text="Удалить", width=80, height=28,
            fg_color="#e74c3c", hover_color="#c0392b",
            font=ctk.CTkFont(size=11),
            command=self.delete_bug,
        ).pack(side="left", padx=2)

        self.bugs_scroll = ctk.CTkScrollableFrame(left, fg_color="transparent")
        self.bugs_scroll.grid(row=6, column=0, sticky="nsew", padx=8, pady=(0, 8))

    def _build_right_panel(self):
        right = ctk.CTkFrame(self.paned, fg_color=("gray92", "gray16"))
        right.grid(row=0, column=1, sticky="nsew")

        # Скроллируемая область для редактора
        editor_scroll = ctk.CTkScrollableFrame(right, fg_color="transparent")
        editor_scroll.pack(fill="both", expand=True, padx=0, pady=0)

        # Верхняя часть: информация о приложении
        self._build_app_info(editor_scroll)

        # Разделитель
        sep = ctk.CTkFrame(editor_scroll, height=1, fg_color=("gray75", "gray30"))
        sep.pack(fill="x", padx=12, pady=8)

        # Нижняя часть: только редактор бага (без списка багов)
        self._build_bug_editor(editor_scroll)

    def _build_app_info(self, parent):
        info_frame = ctk.CTkFrame(parent, fg_color="transparent")
        info_frame.pack(fill="x", padx=12, pady=(12, 0))

        # Название приложения (редактируемое)
        name_row = ctk.CTkFrame(info_frame, fg_color="transparent")
        name_row.pack(fill="x", pady=(0, 6))

        ctk.CTkLabel(
            name_row, text="Приложение:",
            font=ctk.CTkFont(size=13, weight="bold"),
            text_color=("#444", "#bbb"),
        ).pack(side="left", padx=(0, 8))

        self.app_name_var = ctk.StringVar()
        self.app_name_entry = ctk.CTkEntry(
            name_row, textvariable=self.app_name_var,
            height=34, font=ctk.CTkFont(size=15, weight="bold"),
            placeholder_text="Название приложения",
        )
        self.app_name_entry.pack(side="left", fill="x", expand=True)

        # Описание
        desc_row = ctk.CTkFrame(info_frame, fg_color="transparent")
        desc_row.pack(fill="x")

        ctk.CTkLabel(
            desc_row, text="Описание:",
            font=ctk.CTkFont(size=12),
            text_color=("#666", "#999"),
        ).pack(anchor="w")

        self.app_desc_text = ctk.CTkTextbox(
            info_frame, height=50, font=ctk.CTkFont(size=12),
            fg_color=("gray85", "gray20"),
        )
        self.app_desc_text.pack(fill="x", pady=(2, 4))

        # Даты
        self.dates_label = ctk.CTkLabel(
            info_frame, text="",
            font=ctk.CTkFont(size=11),
            text_color=("#888", "#666"),
        )
        self.dates_label.pack(anchor="w", pady=(2, 0))



    def _build_bug_editor(self, parent):
        editor = ctk.CTkFrame(parent, fg_color=("gray88", "gray18"))
        editor.pack(fill="x", padx=12, pady=(10, 10))
        editor.grid_columnconfigure(1, weight=1)

        ctk.CTkLabel(
            editor, text="Редактирование бага",
            font=ctk.CTkFont(size=13, weight="bold"),
            text_color=("#444", "#ccc"),
        ).grid(row=0, column=0, columnspan=2, sticky="w", padx=12, pady=(8, 4))

        # Row 1: ID, Заголовок, Компонент
        fields_row1 = [
            ("ID:", "bug_id_var", 120, False),
            ("Заголовок:", "bug_title_var", 0, True),
            ("Компонент:", "bug_component_var", 180, False),
        ]
        self.bug_id_var = ctk.StringVar()
        self.bug_title_var = ctk.StringVar()
        self.bug_component_var = ctk.StringVar()

        ctk.CTkLabel(editor, text="ID:").grid(row=1, column=0, sticky="w", padx=(12, 6), pady=4)
        ctk.CTkEntry(editor, textvariable=self.bug_id_var, width=110).grid(
            row=1, column=1, sticky="w", padx=(0, 8), pady=4)

        ctk.CTkLabel(editor, text="Заголовок:").grid(row=2, column=0, sticky="w", padx=(12, 6), pady=4)
        ctk.CTkEntry(editor, textvariable=self.bug_title_var).grid(
            row=2, column=1, sticky="ew", padx=(0, 12), pady=4)

        ctk.CTkLabel(editor, text="Компонент:").grid(row=3, column=0, sticky="w", padx=(12, 6), pady=4)
        ctk.CTkEntry(editor, textvariable=self.bug_component_var).grid(
            row=3, column=1, sticky="ew", padx=(0, 12), pady=4)

        # Row 2: Серьёзность, Приоритет, Статус
        ctk.CTkLabel(editor, text="Серьёзность:").grid(row=4, column=0, sticky="w", padx=(12, 6), pady=4)
        self.bug_severity_var = ctk.StringVar(value="Средняя")
        ctk.CTkOptionMenu(
            editor, variable=self.bug_severity_var,
            values=ZNACHENIYA_SYERYOZNOSTI, width=150,
        ).grid(row=4, column=1, sticky="w", padx=(0, 12), pady=4)

        ctk.CTkLabel(editor, text="Приоритет:").grid(row=5, column=0, sticky="w", padx=(12, 6), pady=4)
        self.bug_priority_var = ctk.StringVar(value="Средний")
        ctk.CTkOptionMenu(
            editor, variable=self.bug_priority_var,
            values=ZNACHENIYA_PRIORITETA, width=150,
        ).grid(row=5, column=1, sticky="w", padx=(0, 12), pady=4)

        ctk.CTkLabel(editor, text="Статус:").grid(row=6, column=0, sticky="w", padx=(12, 6), pady=4)
        self.bug_status_var = ctk.StringVar(value="Открыт")
        ctk.CTkOptionMenu(
            editor, variable=self.bug_status_var,
            values=ZNACHENIYA_STATUSA, width=150,
        ).grid(row=6, column=1, sticky="w", padx=(0, 12), pady=4)

        # Row 3: Шаги (большое поле)
        ctk.CTkLabel(editor, text="Шаги:").grid(row=7, column=0, sticky="nw", padx=(12, 6), pady=4)
        self.bug_steps_text = ctk.CTkTextbox(editor, height=45, font=ctk.CTkFont(size=11))
        self.bug_steps_text.grid(row=7, column=1, sticky="ew", padx=(0, 12), pady=4)

        # Row 4: Ожидалось
        ctk.CTkLabel(editor, text="Ожидалось:").grid(row=8, column=0, sticky="nw", padx=(12, 6), pady=4)
        self.bug_expected_text = ctk.CTkTextbox(editor, height=40, font=ctk.CTkFont(size=11))
        self.bug_expected_text.grid(row=8, column=1, sticky="ew", padx=(0, 12), pady=4)

        # Row 5: Фактически
        ctk.CTkLabel(editor, text="Фактически:").grid(row=9, column=0, sticky="nw", padx=(12, 6), pady=4)
        self.bug_actual_text = ctk.CTkTextbox(editor, height=40, font=ctk.CTkFont(size=11))
        self.bug_actual_text.grid(row=9, column=1, sticky="ew", padx=(0, 12), pady=4)

        # Row 6: Решение
        ctk.CTkLabel(editor, text="Решение:").grid(row=10, column=0, sticky="nw", padx=(12, 6), pady=4)
        self.bug_fix_text = ctk.CTkTextbox(editor, height=40, font=ctk.CTkFont(size=11))
        self.bug_fix_text.grid(row=10, column=1, sticky="ew", padx=(0, 12), pady=(4, 10))

        # Кнопка «Применить»
        ctk.CTkButton(
            editor, text="✓ Применить изменения к багу", width=240,
            fg_color="#3498db", hover_color="#2980b9",
            font=ctk.CTkFont(weight="bold"),
            command=self.apply_bug_edits,
        ).grid(row=11, column=0, columnspan=2, pady=(0, 10))

    def _build_statusbar(self):
        bar = ctk.CTkFrame(self, height=28, fg_color=("gray80", "gray20"))
        bar.pack(fill="x", side="bottom", padx=12, pady=(0, 8))
        bar.pack_propagate(False)
        self.status_label = ctk.CTkLabel(
            bar, text="Готово.", anchor="w",
            font=ctk.CTkFont(size=11),
            text_color=("#555", "#aaa"),
        )
        self.status_label.pack(fill="both", padx=12)

    # ---- Вспомогательные ------------------------------------------------

    def say(self, text):
        self.status_label.configure(text=text)

    def open_cards_folder(self):
        cards_dir = self.cards_dir
        if sys.platform == "win32":
            os.startfile(cards_dir)
        else:
            os.system('open "%s"' % cards_dir)
        self.say("Папка карточек: %s" % cards_dir)

    # ---- Список карточек ------------------------------------------------

    def refresh_cards_list(self):
        # Очистить список
        for widget in self.cards_scroll.winfo_children():
            widget.destroy()

        paths = list_cards(self.cards_dir)
        self.cards_count.configure(text="Всего: %d" % len(paths))

        if not paths:
            ctk.CTkLabel(
                self.cards_scroll,
                text="Нет карточек.\nНажмите «+ Приложение»\nдля создания первой.",
                font=ctk.CTkFont(size=12),
                text_color=("#888", "#666"),
                justify="center",
            ).pack(pady=40, padx=20)
            return

        for path in paths:
            try:
                data = load_card(path)
            except Exception:
                continue
            name = data.get("name") or os.path.basename(path)
            bug_count = len(data.get("bugs", []))

            # Карточка-кнопка
            is_selected = (path == self.current_path)
            card_btn = ctk.CTkButton(
                self.cards_scroll,
                text="%s\n%d %s" % (name, bug_count, get_bug_word(bug_count)),
                anchor="w", height=64,
                font=ctk.CTkFont(size=13, weight="bold"),
                fg_color=("#3498db", "#2980b9") if is_selected else ("gray80", "gray25"),
                hover_color=("#2980b9", "#1f6dad"),
                text_color=("white", "white"),
                command=lambda p=path: self.open_card(p),
            )
            card_btn.pack(fill="x", pady=4, padx=4)

    # ---- Открытие / сохранение карточек ---------------------------------

    def open_card(self, path):
        try:
            data = load_card(path)
        except Exception as e:
            messagebox.showerror("Ошибка", "Не удалось открыть:\n%s" % e)
            return
        self.current_path = path
        self.current_data = data
        self.selected_bug_index = None

        # Заполняем поля
        self.app_name_var.set(data.get("name", ""))
        self.app_desc_text.delete("1.0", "end")
        self.app_desc_text.insert("1.0", data.get("description", ""))
        self.dates_label.configure(
            text="Создана: %s   •   Изменена: %s" % (
                data.get("created", ""), data.get("modified", ""))
        )

        self.refresh_bugs_list()
        self.refresh_cards_list()  # чтобы подсветить текущую
        self.clear_bug_editor()
        self.say("Открыто: %s" % os.path.basename(path))

    def save_current(self):
        if not self.current_path or not self.current_data:
            messagebox.showinfo("Сохранение", "Сначала выберите или создайте карту.")
            return
        # Сначала сохраняем изменения текущего бага в данные
        self._save_current_bug_edits()
        # Обновляем данные из формы
        name = self.app_name_var.get().strip()
        if not name:
            messagebox.showwarning("Внимание", "Название приложения не может быть пустым.")
            return
        self.current_data["name"] = name
        self.current_data["description"] = self.app_desc_text.get("1.0", "end").strip()

        try:
            # Если имя изменилось — переименовать файл
            new_path = card_path_for_name(self.cards_dir, name)
            if new_path != self.current_path and not os.path.exists(new_path):
                os.replace(self.current_path, new_path)
                self.current_path = new_path
            save_card(self.current_path, self.current_data)
        except Exception as e:
            messagebox.showerror("Ошибка сохранения", str(e))
            return

        self.dates_label.configure(
            text="Создана: %s   •   Изменена: %s" % (
                self.current_data.get("created", ""), now_str())
        )
        self.refresh_cards_list()
        self.say("Сохранено: %s" % os.path.basename(self.current_path))

    def new_card(self):
        name = simpledialog.askstring(
            "Новая карта",
            "Введите название карты:",
            parent=self,
        )
        if not name:
            return
        name = name.strip()
        if not name:
            return
        path = card_path_for_name(self.cards_dir, name)
        if os.path.exists(path):
            messagebox.showwarning("Внимание", "Карта с таким именем уже существует.")
            return
        card = empty_card(name)
        try:
            save_card(path, card)
        except Exception as e:
            messagebox.showerror("Ошибка", str(e))
            return
        self.refresh_cards_list()
        self.open_card(path)
        self.say("Создана карта: %s" % os.path.basename(path))

    def open_card_dialog(self):
        path = filedialog.askopenfilename(
            title="Открыть карту",
            initialdir=self.cards_dir,
            filetypes=[("JSON файлы", "*.app.json"), ("Все файлы", "*.*")],
        )
        if not path:
            return
        self.open_card(path)

    def delete_card(self):
        if not self.current_path:
            messagebox.showinfo("Удаление", "Сначала выберите карту.")
            return
        if not messagebox.askyesno(
            "Удалить карту?",
            "Карта «%s» будет удалена безвозвратно.\n\nПродолжить?"
            % self.current_data.get("name", ""),
        ):
            return
        try:
            os.remove(self.current_path)
        except Exception as e:
            messagebox.showerror("Ошибка", str(e))
            return
        self.current_path = None
        self.current_data = None
        self.app_name_var.set("")
        self.app_desc_text.delete("1.0", "end")
        self.dates_label.configure(text="")
        self.clear_bug_editor()
        self.refresh_cards_list()
        self.refresh_bugs_list()
        self.say("Карта удалена.")

    # ---- Список багов ---------------------------------------------------

    def refresh_bugs_list(self):
        for w in self.bugs_scroll.winfo_children():
            w.destroy()

        if not self.current_data:
            self.bugs_header_label.configure(text="Баги")
            return

        bugs = self.current_data.get("bugs", [])
        self.bugs_header_label.configure(
            text="Баги (%d %s)" % (len(bugs), get_bug_word(len(bugs)))
        )

        if not bugs:
            ctk.CTkLabel(
                self.bugs_scroll,
                text="В этом приложении пока нет багов.\nНажмите «+ Добавить».",
                font=ctk.CTkFont(size=12),
                text_color=("#888", "#666"),
                justify="center",
            ).pack(pady=30, padx=20)
            return

        for i, bug in enumerate(bugs):
            self._create_bug_card(i, bug)

    def _create_bug_card(self, index, bug):
        status = bug.get("status", "Открыт")
        severity = bug.get("severity", "Средняя")
        color = COLOR_STATUS.get(status, "#95a5a6")
        sev_color = COLOR_SEVERITY.get(severity, "#ffa502")

        is_selected = (index == self.selected_bug_index)

        frame = ctk.CTkFrame(
            self.bugs_scroll,
            fg_color=("gray85", "gray22") if not is_selected else ("#d5e8f7", "#2a3a4a"),
            corner_radius=8,
            border_width=0,
        )
        frame.pack(fill="x", pady=4, padx=4)
        frame.grid_columnconfigure(2, weight=1)

        # Цветная полоска слева (по статусу)
        indicator = ctk.CTkFrame(frame, width=4, fg_color=color, corner_radius=2)
        indicator.grid(row=0, column=0, rowspan=3, sticky="ns", padx=(4, 8), pady=6)

        # Кнопка выбора (весь блок кликабельный через binding)
        # ID + Заголовок
        id_label = ctk.CTkLabel(
            frame, text=bug.get("id", "???"),
            font=ctk.CTkFont(size=12, weight="bold"),
            text_color=sev_color,
        )
        id_label.grid(row=0, column=1, sticky="w", padx=(0, 6), pady=(8, 0))

        title_label = ctk.CTkLabel(
            frame,
            text=bug.get("title", "(без заголовка)"),
            font=ctk.CTkFont(size=13, weight="bold"),
            anchor="w",
        )
        title_label.grid(row=0, column=2, sticky="w", pady=(8, 0))

        # Компонент + серьёзность
        component = bug.get("component", "")
        info_text = component if component else "—"
        info_label = ctk.CTkLabel(
            frame, text=info_text,
            font=ctk.CTkFont(size=11),
            text_color=("#666", "#999"),
            anchor="w",
        )
        info_label.grid(row=1, column=2, sticky="w")

        # Статус справа
        status_badge = ctk.CTkLabel(
            frame, text="  %s  " % status,
            font=ctk.CTkFont(size=10, weight="bold"),
            text_color="white",
            fg_color=color,
            corner_radius=10,
            height=20,
        )
        status_badge.grid(row=0, column=3, rowspan=2, sticky="e", padx=(0, 10), pady=(6, 0))

        # Делаем весь блок кликабельным
        for widget in (frame, id_label, title_label, info_label, status_badge):
            widget.bind("<Button-1>", lambda e, idx=index: self.select_bug(idx))

    def _save_current_bug_edits(self):
        """Сохраняет изменения из формы в текущий баг и на диск."""
        if self.selected_bug_index is None or self.current_data is None:
            return
        if self.selected_bug_index >= len(self.current_data["bugs"]):
            return
        
        bug = self.current_data["bugs"][self.selected_bug_index]
        bug["id"] = self.bug_id_var.get().strip() or bug["id"]
        bug["title"] = self.bug_title_var.get().strip()
        bug["component"] = self.bug_component_var.get().strip()
        bug["severity"] = self.bug_severity_var.get()
        bug["priority"] = self.bug_priority_var.get()
        bug["status"] = self.bug_status_var.get()
        bug["steps"] = self.bug_steps_text.get("1.0", "end").strip()
        bug["expected"] = self.bug_expected_text.get("1.0", "end").strip()
        bug["actual"] = self.bug_actual_text.get("1.0", "end").strip()
        bug["fix"] = self.bug_fix_text.get("1.0", "end").strip()
        
        # Сохраняем на диск
        if self.current_path:
            try:
                save_card(self.current_path, self.current_data)
            except Exception:
                pass

    def select_bug(self, index):
        # Сначала сохраняем изменения из предыдущего бага (если был выбран)
        if self.selected_bug_index is not None and self.current_data is not None:
            self._save_current_bug_edits()
        
        self.selected_bug_index = index
        bug = self.current_data["bugs"][index]

        # Заполняем редактор
        self.bug_id_var.set(bug.get("id", ""))
        self.bug_title_var.set(bug.get("title", ""))
        self.bug_component_var.set(bug.get("component", ""))
        self.bug_severity_var.set(bug.get("severity", "Средняя"))
        self.bug_priority_var.set(bug.get("priority", "Средний"))
        self.bug_status_var.set(bug.get("status", "Открыт"))

        self.bug_steps_text.delete("1.0", "end")
        self.bug_steps_text.insert("1.0", bug.get("steps", ""))
        self.bug_expected_text.delete("1.0", "end")
        self.bug_expected_text.insert("1.0", bug.get("expected", ""))
        self.bug_actual_text.delete("1.0", "end")
        self.bug_actual_text.insert("1.0", bug.get("actual", ""))
        self.bug_fix_text.delete("1.0", "end")
        self.bug_fix_text.insert("1.0", bug.get("fix", ""))

        self.refresh_bugs_list()
        self.say("Выбран баг: %s" % bug.get("id", ""))

    def clear_bug_editor(self):
        self.bug_id_var.set("")
        self.bug_title_var.set("")
        self.bug_component_var.set("")
        self.bug_severity_var.set("Средняя")
        self.bug_priority_var.set("Средний")
        self.bug_status_var.set("Открыт")
        for tb in (self.bug_steps_text, self.bug_expected_text,
                   self.bug_actual_text, self.bug_fix_text):
            tb.delete("1.0", "end")

    def _load_bug_to_editor(self, index):
        """Загружает баг в редактор без автосохранения."""
        if self.current_data is None:
            return
        self.selected_bug_index = index
        bug = self.current_data["bugs"][index]
        
        # Загружаем ВСЕ данные в поля редактора
        self.bug_id_var.set(bug.get("id", ""))
        self.bug_title_var.set(bug.get("title", ""))
        self.bug_component_var.set(bug.get("component", ""))
        self.bug_severity_var.set(bug.get("severity", "Средняя"))
        self.bug_priority_var.set(bug.get("priority", "Средний"))
        self.bug_status_var.set(bug.get("status", "Открыт"))

        self.bug_steps_text.delete("1.0", "end")
        self.bug_steps_text.insert("1.0", bug.get("steps", ""))
        self.bug_expected_text.delete("1.0", "end")
        self.bug_expected_text.insert("1.0", bug.get("expected", ""))
        self.bug_actual_text.delete("1.0", "end")
        self.bug_actual_text.insert("1.0", bug.get("actual", ""))
        self.bug_fix_text.delete("1.0", "end")
        self.bug_fix_text.insert("1.0", bug.get("fix", ""))

    def add_bug(self):
        if not self.current_data:
            messagebox.showinfo("Баг", "Сначала выберите или создайте приложение.")
            return
        # Сохраняем изменения текущего бага перед созданием нового
        self._save_current_bug_edits()
        new_id = next_bug_id(self.current_data)
        new_bug = {
            "id": new_id,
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
        self.current_data.setdefault("bugs", []).append(new_bug)
        # Заполняем редактор новым багом (без автосохранения)
        new_index = len(self.current_data["bugs"]) - 1
        self._load_bug_to_editor(new_index)
        self.refresh_bugs_list()
        
        # Сохраняем на диск сразу после добавления
        try:
            save_card(self.current_path, self.current_data)
            self.say("Добавлен баг %s. Сохранено на диск." % new_id)
        except Exception as e:
            self.say("Баг %s добавлен, но не сохранен: %s" % (new_id, str(e)))

    def delete_bug(self):
        if self.selected_bug_index is None:
            messagebox.showinfo("Удаление", "Сначала выберите баг в списке.")
            return
        if self.current_data is None:
            return
        assert self.current_data is not None
        bug = self.current_data["bugs"][self.selected_bug_index]
        if not messagebox.askyesno(
            "Удалить баг?",
            "Баг %s: %s\n\nУдалить?" % (bug.get("id"), bug.get("title", "")),
        ):
            return
        self.current_data["bugs"].pop(self.selected_bug_index)
        self.selected_bug_index = None
        self.clear_bug_editor()
        self.refresh_bugs_list()
        self.say("Баг удалён.")

    def apply_bug_edits(self):
        if self.selected_bug_index is None:
            messagebox.showinfo("Применение", "Сначала выберите баг в списке.")
            return
        if self.current_data is None:
            return
        assert self.current_data is not None

        bug = self.current_data["bugs"][self.selected_bug_index]
        bug["id"] = self.bug_id_var.get().strip() or bug["id"]
        bug["title"] = self.bug_title_var.get().strip()
        bug["component"] = self.bug_component_var.get().strip()
        bug["severity"] = self.bug_severity_var.get()
        bug["priority"] = self.bug_priority_var.get()
        bug["status"] = self.bug_status_var.get()
        bug["steps"] = self.bug_steps_text.get("1.0", "end").strip()
        bug["expected"] = self.bug_expected_text.get("1.0", "end").strip()
        bug["actual"] = self.bug_actual_text.get("1.0", "end").strip()
        bug["fix"] = self.bug_fix_text.get("1.0", "end").strip()

        # Сохраняем изменения на диск
        try:
            save_card(self.current_path, self.current_data)
            self.refresh_bugs_list()
            self.say("Изменения в баге %s сохранены." % bug["id"])
        except Exception as e:
            messagebox.showerror("Ошибка сохранения", str(e))


# ---------------------------------------------------------------------------
# Точка входа
# ---------------------------------------------------------------------------

def main():
    app = BugReporterApp()
    app.mainloop()


if __name__ == "__main__":
    main()
