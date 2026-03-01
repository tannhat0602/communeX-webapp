// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.
(function () {
    const wrap = document.getElementById('user-tray-actions');
    if (!wrap) return;
    wrap.querySelectorAll('.dc-btn[data-action]').forEach(btn => {
        btn.addEventListener('click', () => {
            btn.classList.toggle('is-active');
            // TODO: gọi API backend để lưu trạng thái nếu cần
        });
    });
})();


(async function () {
    // 1) fetch unread count
    async function refreshUnread() {
        const r = await fetch('/notifications/unread-count');
        const j = await r.json();
        setBadge(j.count || 0);
    }

    function setBadge(count) {
        const badge = document.getElementById('notiBadge');
        if (!badge) return;
        if (count > 0) {
            badge.style.display = '';
            badge.textContent = count > 99 ? '99+' : String(count);
        } else {
            badge.style.display = 'none';
            badge.textContent = '0';
        }
    }

    // 2) load recent list
    async function loadRecent() {
        const r = await fetch('/notifications/recent?take=30');
        const list = await r.json();
        renderList(list);
    }

    function renderList(items) {
        const el = document.getElementById('notiList');
        if (!el) return;
        el.innerHTML = '';
        items.forEach(n => {
            const a = document.createElement('a');
            a.className = 'list-group-item list-group-item-action';
            a.href = n.url || '#';
            a.dataset.id = n.id;
            a.innerHTML = `
        <div style="display:flex; gap:10px;">
          <div style="opacity:${n.isRead ? 0.5 : 1};">•</div>
          <div style="flex:1;">
            <div style="font-weight:700;">${escapeHtml(n.title)}</div>
            ${n.body ? `<div style="opacity:.8; font-size:13px;">${escapeHtml(n.body)}</div>` : ''}
            <div style="opacity:.6; font-size:12px;">${new Date(n.createdAtIso).toLocaleString()}</div>
          </div>
        </div>`;
            a.addEventListener('click', async (e) => {
                if (a.href.endsWith('#')) return;
                await fetch(`/notifications/read/${n.id}`, { method: 'POST' });
            });
            el.appendChild(a);
        });
    }

    function toast(dto) {
        // MVP: dùng alert/toast tự code; bạn có thể thay bằng Bootstrap toast
        // ở đây demo console
        console.log('NOTI', dto.title, dto.body);
    }

    function escapeHtml(s) {
        return (s ?? '').replace(/[&<>"']/g, m => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[m]));
    }

    // 3) panel toggle
    const btn = document.getElementById('notiBtn');
    const panel = document.getElementById('notiPanel');
    if (btn && panel) {
        btn.addEventListener('click', async () => {
            panel.style.display = panel.style.display === 'none' ? '' : 'none';
            if (panel.style.display !== 'none') {
                await loadRecent();
                await refreshUnread();
            }
        });
    }

    const readAll = document.getElementById('notiReadAll');
    if (readAll) {
        readAll.addEventListener('click', async () => {
            await fetch('/notifications/read-all', { method: 'POST' });
            await loadRecent();
            await refreshUnread();
        });
    }

    // 4) connect signalR
    if (!window.signalR) {
        await refreshUnread();
        return;
    }

    const conn = new signalR.HubConnectionBuilder()
        .withUrl('/notifyHub')
        .withAutomaticReconnect()
        .build();

    conn.on('notify:new', (dto) => {
        toast(dto);
        // tăng badge nhanh (hoặc gọi API count)
        refreshUnread();
    });

    conn.on('notify:unreadCount', (count) => setBadge(count));

    await conn.start();
    await refreshUnread();
})();
