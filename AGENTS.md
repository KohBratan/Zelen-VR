# AGENTS.md — Zelen-VR

## agent-desktop — предпочтительный инструмент для работы с десктопом

Установлен и настроен глобально (`agent-desktop@1.4.1`, Windows x64, доступность выдана).
Также зарегистрирован как MCP-сервер `agent-desktop` (stdio: `agent-desktop mcp`) в `~/.kimi-code/mcp.json`.

**Правило экономии токенов: для любых действий с десктопными приложениями (окна, клики, ввод текста, меню, буфер обмена, уведомления) СНАЧАЛА используй `agent-desktop`.** Он читает accessibility tree и возвращает компактный JSON с ref — это в разы дешевле, чем скриншоты + CV-анализ (KimiCU). К KimiCU / встроенному браузеру обращайся только если agent-desktop не справился (игры, OpenGL/DirectX-окна без accessibility, canvas-приложения).

### Базовый цикл (всегда так)

```
agent-desktop snapshot --app <App.exe> -i --compact   # дерево интерактивных элементов с ref
agent-desktop click '@<snapshot>:e8'                   # действие по ref
agent-desktop snapshot ...                             # новый снапшот = проверка результата
```

- **Ref привязаны к снапшоту.** После изменения UI старые ref мертвы (`STALE_REF`) — снимай новый снапшот, не подставляй старые ref.
- **Всегда** добавляй `-i --compact` (только интерактивные элементы, без лишнего).
- **Плотные приложения** (Slack, Discord): сначала `--skeleton`, потом дрелл по региону: `snapshot --root '@snap:e3' -i --compact`.
- Действия семантические (без курсора и фокуса). Физические клавиши (`press`) требуют активного окна — headless-режим их фоновым окнам не шлёт; для ввода текста используй `type`/`set-value` по ref (работают headless).
- `focus-window`, своровка фокуса и `--headed` — только по явной просьбе пользователя (политика POLICY_DENIED).
- PowerShell не используется (bash). Если вдруг: ref всегда в кавычках `'@s8:e2'`.
- Каждая команда печатает JSON-конверт: смотри `ok`, `error.code`, `error.disposition.retry` (повторять только если `retry: safe`).

### Частые команды

| Задача | Команда |
| --- | --- |
| Состояние/права | `agent-desktop status` |
| Список приложений | `agent-desktop list-apps` |
| Снимок | `snapshot --app X -i --compact` (или `--window-id`, `--root`, `--skeleton`) |
| Клик/ввод | `click`, `double-click`, `right-click`, `type`, `set-value`, `clear`, `focus`, `scroll` |
| Мышь/клавиатура | `press`, `hover`, `drag`, `mouse-wheel` (нужен foreground/`--headed`) |
| Окна | `launch`, `close-app`, `list-windows`, `minimize`, `maximize` |
| Буфер | `clipboard-get/set/clear` |
| Уведомления | `list-notifications`, `dismiss-notification` |
| Скриншот (только для финальной визуальной проверки) | `screenshot --app X <path>` |

### Прочее

- Секреты вводить через `--stdin`, не аргументами.
- Снапшоты/буфер могут содержать приватное — не постить в публичные логи.
- Встроенные гайды: `agent-desktop skills get desktop`, `agent-desktop skills get platform`, `<cmd> --help`.
