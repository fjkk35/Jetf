/*
 * 右下角 AI 助手。
 * 對話紀錄存在 sessionStorage，切換頁面時保留；關閉瀏覽器分頁或換帳號登入後清除。
 * 圖示與視窗可拖曳，視窗可拖拉四邊與四角調整大小，位置與大小存在 localStorage，下次開啟時沿用。
 * 全螢幕狀態存在 sessionStorage，切換頁面時保留；按 Esc 可還原。
 * 這個檔案經過 ASP.NET 打包壓縮（WebGrease），只能使用 ES5 語法。
 */
(function (window, document, $) {
    'use strict';

    var STORAGE_KEY = 'jetfAiAssistant.messages';
    var OPEN_KEY = 'jetfAiAssistant.open';
    var FULLSCREEN_KEY = 'jetfAiAssistant.fullscreen';
    var USER_KEY = 'jetfAiAssistant.user';
    var FAB_POSITION_KEY = 'jetfAiAssistant.fabPosition';
    var PANEL_POSITION_KEY = 'jetfAiAssistant.panelPosition';
    var PANEL_SIZE_KEY = 'jetfAiAssistant.panelSize';
    var RESIZE_EDGES = ['n', 's', 'e', 'w', 'ne', 'nw', 'se', 'sw'];
    var DRAG_THRESHOLD_PX = 5;
    var EDGE_MARGIN_PX = 8;
    var MAX_HISTORY = 20;
    var REQUEST_TIMEOUT_MS = 300000;

    var TOOL_LABELS = {
        read_knowledge_doc: '閱讀功能說明',
        search_schema: '尋找資料位置',
        get_table_schema: '確認資料內容',
        get_object_definition: '確認系統處理邏輯',
        run_select_query: '查詢資料',
        search_system_log: '查詢系統紀錄'
    };

    var root = document.getElementById('aiAssistant');
    if (!root || !$) {
        return;
    }

    var chatUrl = root.getAttribute('data-chat-url');
    var panel = root.querySelector('.ai-assistant-panel');
    var list = root.querySelector('.ai-assistant-messages');
    var welcome = root.querySelector('.ai-assistant-welcome');
    var input = root.querySelector('.ai-assistant-input textarea');
    var sendButton = root.querySelector('.ai-assistant-send');
    var fullscreenButton = root.querySelector('.ai-assistant-fullscreen');
    var headerBar = root.querySelector('.ai-assistant-header');
    var headerTitle = headerBar.title;
    var fullscreen = window.sessionStorage.getItem(FULLSCREEN_KEY) === '1';
    clearOtherUserMessages();
    var messages = loadMessages();
    var busy = false;
    var minSize = { width: 0, height: 0 };

    // 同一個分頁換帳號登入時，清除前一個帳號的對話；每個帳號可查詢的功能不同，對話也可能含個資。
    function clearOtherUserMessages() {
        var userId = root.getAttribute('data-user-id') || '';
        if (window.sessionStorage.getItem(USER_KEY) !== userId) {
            window.sessionStorage.removeItem(STORAGE_KEY);
            window.sessionStorage.setItem(USER_KEY, userId);
        }
    }

    function loadMessages() {
        try {
            var stored = JSON.parse(window.sessionStorage.getItem(STORAGE_KEY) || '[]');
            return Array.isArray(stored) ? stored : [];
        } catch (e) {
            return [];
        }
    }

    function saveMessages() {
        try {
            window.sessionStorage.setItem(STORAGE_KEY, JSON.stringify(messages));
        } catch (e) {
            // 儲存空間不足時只影響切換頁面後的保留，不影響使用。
        }
    }

    function setOpen(open) {
        panel.hidden = !open;
        root.classList.toggle('is-open', open);
        window.sessionStorage.setItem(OPEN_KEY, open ? '1' : '0');
        applyFullscreen();
        if (open) {
            scrollToBottom();
            input.focus();
        }
    }

    // ---------- 全螢幕 ----------

    function isFullscreen() {
        return fullscreen && isPanelOpen();
    }

    function applyFullscreen() {
        var active = isFullscreen();
        var label = active ? '還原視窗（Esc）' : '全螢幕';
        root.classList.toggle('is-fullscreen', active);
        document.documentElement.classList.toggle('ai-assistant-no-scroll', active);
        fullscreenButton.title = label;
        fullscreenButton.setAttribute('aria-label', label);
        fullscreenButton.querySelector('i').className = active ? 'fas fa-compress' : 'fas fa-expand';
        headerBar.title = active ? '' : headerTitle;
        applyPosition();
    }

    function setFullscreen(value) {
        fullscreen = value;
        window.sessionStorage.setItem(FULLSCREEN_KEY, value ? '1' : '0');
        applyFullscreen();
        input.focus();
    }

    function scrollToBottom() {
        list.scrollTop = list.scrollHeight;
    }

    // ---------- 拖曳 ----------

    function isPanelOpen() {
        return !panel.hidden;
    }

    function loadLayout(key, names) {
        try {
            var layout = JSON.parse(window.localStorage.getItem(key) || 'null');
            return layout && names.every(function (name) { return isFinite(layout[name]); }) ? layout : null;
        } catch (e) {
            return null;
        }
    }

    function loadPosition(key) {
        return loadLayout(key, ['right', 'bottom']);
    }

    function saveLayout(key, layout) {
        try {
            window.localStorage.setItem(key, JSON.stringify(layout));
        } catch (e) {
            // 無法儲存時只影響下次開啟的位置與大小，不影響使用。
        }
    }

    // 以距離右邊、下邊的像素定位，並限制在畫面內。回傳實際套用的位置。
    function moveTo(position) {
        var maxRight = document.documentElement.clientWidth - root.offsetWidth - EDGE_MARGIN_PX;
        var maxBottom = window.innerHeight - root.offsetHeight - EDGE_MARGIN_PX;
        var applied = {
            right: Math.max(EDGE_MARGIN_PX, Math.min(position.right, maxRight)),
            bottom: Math.max(EDGE_MARGIN_PX, Math.min(position.bottom, maxBottom))
        };
        root.style.right = applied.right + 'px';
        root.style.bottom = applied.bottom + 'px';
        return applied;
    }

    // 圖示與視窗各自記住位置；視窗沒有拖曳過時，在圖示的位置展開。都沒有拖曳過時使用 CSS 的預設位置。
    function applyPosition() {
        // 位置要依視窗大小限制在畫面內，所以先套用大小。
        applySize(null);
        if (isFullscreen()) {
            root.style.right = '';
            root.style.bottom = '';
            return;
        }

        // 最小就是 CSS 的預設大小，趁還沒套用調整過的大小時量測。
        minSize = { width: panel.offsetWidth, height: panel.offsetHeight };
        applySize(loadLayout(PANEL_SIZE_KEY, ['width', 'height']));

        var position = (isPanelOpen() && loadPosition(PANEL_POSITION_KEY)) || loadPosition(FAB_POSITION_KEY);
        if (position) {
            moveTo(position);
        } else {
            root.style.right = '';
            root.style.bottom = '';
        }
    }

    function enableDrag(handle, positionKey) {
        var start = null;
        var position = null;
        var suppressClick = false;

        function endDrag() {
            if (position) {
                saveLayout(positionKey, position);
                root.classList.remove('is-dragging');
                // 放開滑鼠後瀏覽器會接著觸發 click，拖曳時不可視為點擊。
                suppressClick = true;
                window.setTimeout(function () { suppressClick = false; }, 0);
            }

            start = null;
            position = null;
        }

        handle.addEventListener('pointerdown', function (event) {
            var button = event.target.closest('button');
            if (isFullscreen() || !event.isPrimary || event.button !== 0 || (button && button !== handle)) {
                return;
            }

            // 滑鼠移出圖示或標題列後，仍要收到移動與放開的事件。
            handle.setPointerCapture(event.pointerId);
            var rect = root.getBoundingClientRect();
            start = {
                x: event.clientX,
                y: event.clientY,
                right: document.documentElement.clientWidth - rect.right,
                bottom: window.innerHeight - rect.bottom
            };
        });

        handle.addEventListener('pointermove', function (event) {
            if (!start || !event.isPrimary) {
                return;
            }

            var deltaX = event.clientX - start.x;
            var deltaY = event.clientY - start.y;
            if (!position) {
                // 移動超過幾個像素才算拖曳，避免點擊時手稍微晃動就變成拖曳。
                if (Math.abs(deltaX) < DRAG_THRESHOLD_PX && Math.abs(deltaY) < DRAG_THRESHOLD_PX) {
                    return;
                }

                root.classList.add('is-dragging');
            }

            position = moveTo({ right: start.right - deltaX, bottom: start.bottom - deltaY });
        });

        handle.addEventListener('pointerup', endDrag);
        handle.addEventListener('pointercancel', endDrag);
        handle.addEventListener('click', function (event) {
            if (suppressClick) {
                event.preventDefault();
                event.stopImmediatePropagation();
            }
        }, true);
    }

    // ---------- 調整大小 ----------

    // 沒有調整過大小時使用 CSS 的預設大小；調整過時不小於預設大小，也不超出畫面。
    function applySize(size) {
        root.classList.toggle('is-resized', !!size);
        panel.style.width = size ? clamp(size.width, minSize.width, document.documentElement.clientWidth - EDGE_MARGIN_PX * 2) + 'px' : '';
        panel.style.height = size ? clamp(size.height, minSize.height, window.innerHeight - EDGE_MARGIN_PX * 2) + 'px' : '';
    }

    function clamp(value, min, max) {
        return Math.max(min, Math.min(value, max));
    }

    // edge 是拖拉的邊或角，例如 n 是上邊、nw 是左上角；只移動拖拉的邊，對邊固定不動。
    function enableResize(edge) {
        var start = null;
        var size = null;
        var position = null;
        var handle = document.createElement('div');
        handle.className = 'ai-assistant-resize is-' + edge;
        handle.title = '拖拉可調整視窗大小';
        root.appendChild(handle);

        function has(side) {
            return edge.indexOf(side) >= 0;
        }

        function endResize() {
            if (size) {
                saveLayout(PANEL_SIZE_KEY, size);
                saveLayout(PANEL_POSITION_KEY, position);
            }

            start = null;
            size = null;
            position = null;
        }

        handle.addEventListener('pointerdown', function (event) {
            if (!event.isPrimary || event.button !== 0) {
                return;
            }

            handle.setPointerCapture(event.pointerId);
            start = { x: event.clientX, y: event.clientY, rect: panel.getBoundingClientRect() };
        });

        handle.addEventListener('pointermove', function (event) {
            if (!start || !event.isPrimary) {
                return;
            }

            var deltaX = event.clientX - start.x;
            var deltaY = event.clientY - start.y;
            if (!size && !deltaX && !deltaY) {
                return;
            }

            var viewWidth = document.documentElement.clientWidth;
            var viewHeight = window.innerHeight;
            var rect = start.rect;
            var left = has('w') ? clamp(rect.left + deltaX, EDGE_MARGIN_PX, rect.right - minSize.width) : rect.left;
            var right = has('e') ? clamp(rect.right + deltaX, rect.left + minSize.width, viewWidth - EDGE_MARGIN_PX) : rect.right;
            var top = has('n') ? clamp(rect.top + deltaY, EDGE_MARGIN_PX, rect.bottom - minSize.height) : rect.top;
            var bottom = has('s') ? clamp(rect.bottom + deltaY, rect.top + minSize.height, viewHeight - EDGE_MARGIN_PX) : rect.bottom;

            size = { width: right - left, height: bottom - top };
            applySize(size);
            position = moveTo({ right: viewWidth - right, bottom: viewHeight - bottom });
        });

        handle.addEventListener('pointerup', endResize);
        handle.addEventListener('pointercancel', endResize);
    }

    // ---------- Markdown（只支援回答會用到的子集，先跳脫 HTML 再轉換） ----------

    function escapeHtml(text) {
        return String(text)
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;')
            .replace(/'/g, '&#39;');
    }

    function renderInline(text) {
        var codes = [];
        var html = escapeHtml(text).replace(/`([^`]+)`/g, function (match, code) {
            codes.push('<code>' + code + '</code>');
            return '\u0000' + (codes.length - 1) + '\u0000';
        });
        html = html.replace(/\*\*([^*]+)\*\*/g, '<strong>$1</strong>');
        return html.replace(/\u0000(\d+)\u0000/g, function (match, index) {
            return codes[Number(index)];
        });
    }

    function splitTableRow(line) {
        var trimmed = line.trim().replace(/^\|/, '').replace(/\|$/, '');
        return trimmed.split('|').map(function (cell) {
            return cell.trim();
        });
    }

    function isTableSeparator(line) {
        return /^\s*\|?\s*:?-{3,}:?\s*(\|\s*:?-{3,}:?\s*)*\|?\s*$/.test(line);
    }

    function renderMarkdown(source) {
        var lines = String(source).replace(/\r\n/g, '\n').split('\n');
        var html = [];
        var paragraph = [];
        var listType = null;
        var i = 0;

        function flushParagraph() {
            if (paragraph.length) {
                html.push('<p>' + paragraph.map(renderInline).join('<br>') + '</p>');
                paragraph = [];
            }
        }

        function closeList() {
            if (listType) {
                html.push('</' + listType + '>');
                listType = null;
            }
        }

        while (i < lines.length) {
            var line = lines[i];
            var fence = /^\s*```\s*([\w-]*)\s*$/.exec(line);

            if (fence) {
                flushParagraph();
                closeList();
                var code = [];
                i++;
                while (i < lines.length && !/^\s*```\s*$/.test(lines[i])) {
                    code.push(lines[i]);
                    i++;
                }
                i++;
                html.push('<div class="ai-assistant-code"><button type="button" class="ai-assistant-copy">複製</button><pre><code>' +
                    escapeHtml(code.join('\n')) + '</code></pre></div>');
                continue;
            }

            if (/^\s*\|/.test(line) && i + 1 < lines.length && isTableSeparator(lines[i + 1])) {
                flushParagraph();
                closeList();
                var header = splitTableRow(line);
                var rows = [];
                i += 2;
                while (i < lines.length && /^\s*\|/.test(lines[i])) {
                    rows.push(splitTableRow(lines[i]));
                    i++;
                }
                html.push('<div class="ai-assistant-table-wrap"><table><thead><tr>' +
                    header.map(function (cell) { return '<th>' + renderInline(cell) + '</th>'; }).join('') +
                    '</tr></thead><tbody>' +
                    rows.map(function (row) {
                        return '<tr>' + row.map(function (cell) { return '<td>' + renderInline(cell) + '</td>'; }).join('') + '</tr>';
                    }).join('') +
                    '</tbody></table></div>');
                continue;
            }

            var heading = /^\s*#{1,6}\s+(.*)$/.exec(line);
            if (heading) {
                flushParagraph();
                closeList();
                html.push('<div class="ai-heading">' + renderInline(heading[1]) + '</div>');
                i++;
                continue;
            }

            var bullet = /^\s*[-*]\s+(.*)$/.exec(line);
            var numbered = /^\s*\d+\.\s+(.*)$/.exec(line);
            if (bullet || numbered) {
                flushParagraph();
                var type = bullet ? 'ul' : 'ol';
                if (listType !== type) {
                    closeList();
                    html.push('<' + type + '>');
                    listType = type;
                }
                html.push('<li>' + renderInline((bullet || numbered)[1]) + '</li>');
                i++;
                continue;
            }

            if (/^\s*$/.test(line)) {
                flushParagraph();
                closeList();
                i++;
                continue;
            }

            closeList();
            paragraph.push(line);
            i++;
        }

        flushParagraph();
        closeList();
        return html.join('');
    }

    // ---------- 畫面 ----------

    function renderToolCalls(toolCalls) {
        if (!toolCalls || !toolCalls.length) {
            return '';
        }

        // 使用者看不到資料庫設計，只顯示步驟名稱；知識文件名稱是業務用語，可以顯示。
        var items = toolCalls.map(function (call) {
            var label = TOOL_LABELS[call.Name] || '查詢資料';
            var detail = call.Name === 'read_knowledge_doc' && call.Summary ? '：' + escapeHtml(call.Summary) : '';
            var status = call.IsSuccess ? '' : '（失敗）';
            return '<li>' + escapeHtml(label) + detail + status + '</li>';
        }).join('');
        return '<details class="ai-assistant-tools"><summary>查詢了 ' + toolCalls.length + ' 次資料</summary><ul>' + items + '</ul></details>';
    }

    // 含個資的查詢結果：由後端直接提供，未經過 AI。
    function renderTables(tables) {
        if (!tables || !tables.length) {
            return '';
        }

        return tables.map(function (table) {
            var note = table.IsTruncated ? '，只顯示前 ' + table.Rows.length + ' 筆' : '';
            return '<div class="ai-assistant-pii">' +
                '<div class="ai-assistant-pii-title"><i class="fas fa-user-shield"></i> 查詢結果 ' + table.Rows.length + ' 筆' + note +
                '（含個資，僅顯示於此，未提供給 AI）</div>' +
                '<div class="ai-assistant-table-wrap"><table><thead><tr>' +
                table.Columns.map(function (column) { return '<th>' + escapeHtml(column) + '</th>'; }).join('') +
                '</tr></thead><tbody>' +
                table.Rows.map(function (row) {
                    return '<tr>' + row.map(function (cell) { return '<td>' + escapeHtml(cell) + '</td>'; }).join('') + '</tr>';
                }).join('') +
                '</tbody></table></div></div>';
        }).join('');
    }

    function appendBubble(kind, html) {
        var wrapper = document.createElement('div');
        wrapper.className = 'ai-assistant-message is-' + kind;
        var bubble = document.createElement('div');
        bubble.className = 'ai-assistant-bubble';
        bubble.innerHTML = html;
        wrapper.appendChild(bubble);
        list.appendChild(wrapper);
        scrollToBottom();
        return wrapper;
    }

    function renderMessage(message) {
        if (message.role === 'user') {
            appendBubble('user', escapeHtml(message.content));
        } else if (message.role === 'assistant') {
            appendBubble('assistant', renderMarkdown(message.content) + renderTables(message.tables) + renderToolCalls(message.toolCalls));
        } else {
            appendBubble('error', escapeHtml(message.content) + renderTables(message.tables) + renderToolCalls(message.toolCalls));
        }
    }

    function renderAll() {
        var existing = list.querySelectorAll('.ai-assistant-message');
        for (var i = 0; i < existing.length; i++) {
            list.removeChild(existing[i]);
        }

        welcome.hidden = messages.length > 0;
        messages.forEach(renderMessage);
    }

    function setBusy(value) {
        busy = value;
        sendButton.disabled = value;
        input.disabled = value;
    }

    // ---------- 送出 ----------

    function buildRequestMessages() {
        // 錯誤訊息只顯示在畫面上，不送給 AI。
        return messages
            .filter(function (message) { return message.role === 'user' || message.role === 'assistant'; })
            .slice(-MAX_HISTORY)
            .map(function (message) { return { Role: message.role, Content: message.content }; });
    }

    function pushMessage(message) {
        messages.push(message);
        saveMessages();
        welcome.hidden = true;
        renderMessage(message);
    }

    function send(text) {
        var question = (text || '').trim();
        if (!question || busy) {
            return;
        }

        input.value = '';
        pushMessage({ role: 'user', content: question });
        setBusy(true);
        var loading = appendBubble('loading', '思考中…查詢資料時可能需要一分鐘左右。');

        $.ajax({
            url: chatUrl,
            type: 'POST',
            contentType: 'application/json; charset=utf-8',
            dataType: 'json',
            data: JSON.stringify({ messages: buildRequestMessages() }),
            timeout: REQUEST_TIMEOUT_MS
        }).done(function (result) {
            if (result && result.IsSuccess) {
                pushMessage({ role: 'assistant', content: result.Answer, toolCalls: result.ToolCalls, tables: result.Tables });
            } else {
                pushMessage({
                    role: 'error',
                    content: (result && result.ErrorMessage) || '沒有取得回答，請再試一次。',
                    toolCalls: result && result.ToolCalls,
                    tables: result && result.Tables
                });
            }
        }).fail(function (xhr, status) {
            var message = status === 'timeout'
                ? '回答逾時，請把問題縮小範圍後再試。'
                : status === 'parsererror'
                    ? '登入已逾時或沒有 AI 助手權限，請重新整理頁面。'
                    : '連線失敗，請稍後再試。';
            pushMessage({ role: 'error', content: message });
        }).always(function () {
            list.removeChild(loading);
            setBusy(false);
            input.focus();
        });
    }

    function copyText(text, button) {
        function done() {
            button.textContent = '已複製';
            window.setTimeout(function () { button.textContent = '複製'; }, 1500);
        }

        if (window.navigator.clipboard && window.isSecureContext) {
            window.navigator.clipboard.writeText(text).then(done);
            return;
        }

        // 內網 http 不能使用 Clipboard API，改用選取後複製。
        var area = document.createElement('textarea');
        area.value = text;
        area.style.position = 'fixed';
        area.style.opacity = '0';
        document.body.appendChild(area);
        area.select();
        document.execCommand('copy');
        document.body.removeChild(area);
        done();
    }

    // ---------- 事件 ----------

    // 拖曳要先註冊，才能在拖曳結束時攔下圖示的 click。
    enableDrag(root.querySelector('.ai-assistant-fab'), FAB_POSITION_KEY);
    enableDrag(headerBar, PANEL_POSITION_KEY);
    RESIZE_EDGES.forEach(enableResize);
    window.addEventListener('resize', applyPosition);

    root.querySelector('.ai-assistant-fab').addEventListener('click', function () { setOpen(true); });
    fullscreenButton.addEventListener('click', function () { setFullscreen(!fullscreen); });
    document.addEventListener('keydown', function (event) {
        // 輸入法選字時的 Esc 是取消選字，不還原視窗。
        if (event.key === 'Escape' && !event.isComposing && isFullscreen()) {
            setFullscreen(false);
        }
    });
    root.querySelector('.ai-assistant-close').addEventListener('click', function () { setOpen(false); });
    root.querySelector('.ai-assistant-clear').addEventListener('click', function () {
        if (busy) {
            return;
        }

        messages = [];
        saveMessages();
        renderAll();
        input.focus();
    });

    sendButton.addEventListener('click', function () { send(input.value); });
    input.addEventListener('keydown', function (event) {
        if (event.key === 'Enter' && !event.shiftKey && !event.isComposing) {
            event.preventDefault();
            send(input.value);
        }
    });

    list.addEventListener('click', function (event) {
        var target = event.target;
        if (target.classList.contains('ai-assistant-example')) {
            send(target.textContent);
        } else if (target.classList.contains('ai-assistant-copy')) {
            copyText(target.parentNode.querySelector('code').textContent, target);
        }
    });

    renderAll();
    setOpen(window.sessionStorage.getItem(OPEN_KEY) === '1');
})(window, document, window.jQuery);
