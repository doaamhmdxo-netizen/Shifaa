/* Shifaa real database-backed chat workspace (text + voice recordings via ChatController). */
(() => {
    'use strict';
    const $ = (selector, root = document) => root.querySelector(selector);
    const esc = value => String(value ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    const isEnglish = () => (localStorage.getItem('shifaa-language') || localStorage.getItem('shifaa-auth-language')) === 'en';
    const t = (ar, en) => isEnglish() ? en : ar;
    const role = () => document.body.dataset.role === 'doctor' ? 'doctor' : 'patient';

    const formatTime = value => {
        if (!value) return '';
        const date = new Date(value);
        return Number.isNaN(date.getTime()) ? '' : date.toLocaleString(isEnglish() ? 'en-US' : 'ar-EG', { day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit' });
    };

    let conversationsList = [];
    let currentUserId = null;
    let selectedPeerId = null;
    let currentMessages = [];
    let pollTimer = null;
    let activeRecorder = null;
    let activeStream = null;
    let recordingTimer = null;
    let recordingStartedAt = 0;

    function chatRoot() {
        return document.querySelector('[data-tab-panel="chats"]') || $('.page-content');
    }

    function notify(message) {
        let node = $('#chat-feedback');
        if (!node) {
            node = document.createElement('div');
            node.id = 'chat-feedback';
            node.className = 'chat-feedback';
            node.setAttribute('role', 'status');
            node.setAttribute('aria-live', 'polite');
            document.body.append(node);
        }
        node.textContent = message;
        node.classList.add('is-visible');
        clearTimeout(window.__shifaaChatFeedbackTimer);
        window.__shifaaChatFeedbackTimer = setTimeout(() => node.classList.remove('is-visible'), 4000);
    }

    async function getAntiForgeryToken() {
        const res = await fetch('/Home/antiforgery_token', { credentials: 'same-origin' });
        if (!res.ok) throw new Error('Antiforgery error');
        const data = await res.json();
        return data.token;
    }

    async function loadConversations() {
        const res = await fetch('/Chat/GetConversations', { credentials: 'same-origin' });
        if (!res.ok) return [];
        const data = await res.json();
        currentUserId = data.currentUserId;
        conversationsList = data.conversations || [];
        return conversationsList;
    }

    async function loadMessages(peerId, afterId = 0) {
        if (!peerId) return [];
        const res = await fetch(`/Chat/GetChatMessages?peerId=${encodeURIComponent(peerId)}&afterId=${afterId}`, { credentials: 'same-origin' });
        if (!res.ok) return [];
        const data = await res.json();
        return data.messages || [];
    }

    function renderMessagesMarkup(messages) {
        if (!messages.length) {
            return `<div class="chat-empty-state">${t('ابدأ المحادثة برسالة ترحيب.', 'Send a hello to start the conversation.')}</div>`;
        }
        return messages.map(m => {
            const mine = currentUserId != null
                ? Number(m.senderId) === Number(currentUserId)
                : String(m.senderRole || '').toLowerCase() === role();
            const body = m.messageType === 'audio' && m.audioUrl
                ? `<div class="chat-audio-attachment"><span class="chat-attachment-icon"><i data-lucide="audio-lines"></i></span><div><strong>${esc(t('رسالة صوتية', 'Voice message'))}</strong><audio controls preload="metadata" src="${esc(m.audioUrl)}"></audio></div></div>`
                : (m.textContent ? `<p>${esc(m.textContent)}</p>` : '');
            return `<div class="chat-bubble-row ${mine ? 'mine' : 'theirs'}">
                <article class="chat-bubble">
                    ${body}
                    <time>${esc(formatTime(m.sentAt))}</time>
                </article>
            </div>`;
        }).join('');
    }

    function scrollMessagesToBottom() {
        const panel = $('#chat-messages');
        if (panel) panel.scrollTop = panel.scrollHeight;
    }

    function setRecordStatus(text, isRecording = false) {
        const status = $('#chat-record-status');
        const button = $('#chat-record-button');
        if (status) status.textContent = text;
        if (button) {
            button.classList.toggle('is-recording', isRecording);
            const span = $('span', button);
            if (span) span.textContent = isRecording ? t('إيقاف التسجيل', 'Stop recording') : t('تسجيل صوتي', 'Record voice');
            const icon = $('i', button);
            if (icon) icon.setAttribute('data-lucide', isRecording ? 'square' : 'mic');
        }
        if (window.lucide) window.lucide.createIcons();
    }

    async function toggleRecording() {
        if (!selectedPeerId) return;
        if (activeRecorder && activeRecorder.state === 'recording') {
            activeRecorder.stop();
            return;
        }
        if (!navigator.mediaDevices?.getUserMedia || !window.MediaRecorder) {
            notify(t('المتصفح لا يدعم تسجيل الصوت. افتح شفاء من متصفح حديث.', 'This browser does not support audio recording.'));
            return;
        }
        try {
            activeStream = await navigator.mediaDevices.getUserMedia({ audio: true });
            const options = MediaRecorder.isTypeSupported('audio/webm;codecs=opus') ? { mimeType: 'audio/webm;codecs=opus' } : {};
            activeRecorder = new MediaRecorder(activeStream, options);
            const chunks = [];
            activeRecorder.addEventListener('dataavailable', e => { if (e.data?.size) chunks.push(e.data); });
            activeRecorder.addEventListener('stop', async () => {
                clearInterval(recordingTimer);
                const durationSec = Math.max(1, Math.round((Date.now() - recordingStartedAt) / 1000));
                const mimeType = (activeRecorder.mimeType || 'audio/webm').split(';')[0].trim();
                const blob = new Blob(chunks, { type: mimeType });
                activeStream?.getTracks().forEach(track => track.stop());
                activeStream = null;
                activeRecorder = null;
                setRecordStatus('');
                if (!blob.size) return;
                if (blob.size > 10 * 1024 * 1024) {
                    notify(t('حجم التسجيل يتجاوز ١٠ ميجابايت.', 'Recording exceeds 10 MB.'));
                    return;
                }
                try {
                    const token = await getAntiForgeryToken();
                    const fd = new FormData();
                    fd.append('audioFile', blob, 'voice-message.webm');
                    fd.append('receiverId', String(selectedPeerId));
                    fd.append('durationSec', String(durationSec));
                    fd.append('__RequestVerificationToken', token);
                    const res = await fetch('/Chat/UploadAudioMessage', { method: 'POST', credentials: 'same-origin', body: fd });
                    if (!res.ok) throw new Error('Upload failed');
                    await refreshSelectedMessages();
                } catch (_) {
                    notify(t('تعذر إرسال التسجيل الصوتي.', 'Could not send voice message.'));
                }
            });
            activeRecorder.start(500);
            recordingStartedAt = Date.now();
            setRecordStatus(t('جارٍ التسجيل… اضغط للإيقاف', 'Recording… tap to stop'), true);
            recordingTimer = setInterval(() => {
                const secs = Math.floor((Date.now() - recordingStartedAt) / 1000);
                const status = $('#chat-record-status');
                if (status) status.textContent = `${t('جارٍ التسجيل', 'Recording')} · ${String(Math.floor(secs / 60)).padStart(2, '0')}:${String(secs % 60).padStart(2, '0')}`;
                if (secs >= 120 && activeRecorder?.state === 'recording') activeRecorder.stop();
            }, 500);
        } catch (_) {
            setRecordStatus('');
            notify(t('لم نتمكن من فتح الميكروفون. راجع صلاحيات المتصفح.', 'Could not access the microphone.'));
        }
    }

    async function refreshSelectedMessages() {
        if (!selectedPeerId || location.hash !== '#chats') return;
        const lastId = currentMessages.length ? currentMessages[currentMessages.length - 1].id : 0;
        const fresh = await loadMessages(selectedPeerId, lastId);
        if (fresh.length) {
            currentMessages = currentMessages.concat(fresh);
            const box = $('#chat-messages');
            if (box) {
                box.innerHTML = renderMessagesMarkup(currentMessages);
                if (window.lucide) window.lucide.createIcons();
                scrollMessagesToBottom();
            }
        }
    }

    function startPolling() {
        clearInterval(pollTimer);
        pollTimer = setInterval(refreshSelectedMessages, 4000);
    }

    async function render(peerIdOverride = null) {
        const root = chatRoot();
        if (!root) return;
        const isDoctor = role() === 'doctor';
        await loadConversations();

        if (peerIdOverride != null) {
            selectedPeerId = Number(peerIdOverride);
        } else if (selectedPeerId == null || !conversationsList.some(c => Number(c.peerId) === Number(selectedPeerId))) {
            selectedPeerId = conversationsList.length ? Number(conversationsList[0].peerId) : null;
        }

        const selected = conversationsList.find(c => Number(c.peerId) === Number(selectedPeerId)) || null;
        currentMessages = selected ? await loadMessages(selected.peerId, 0) : [];

        const title = isDoctor ? t('محادثات المرضى', 'Patient chats') : t('محادثاتي مع الأطباء', 'My doctor chats');
        const intro = isDoctor
            ? t('تابع رسائل المرضى المرتبطين بمواعيدك ورد عليهم مباشرة.', 'Follow up with patients who booked appointments with you.')
            : t('كل محادثاتك مع الأطباء الذين حجزت لديهم في مكان واحد.', 'All conversations with doctors you booked with in one place.');

        const contactHtml = conversationsList.map(c => {
            const active = selected && Number(selected.peerId) === Number(c.peerId);
            const preview = c.lastMessage || t('ابدأ المحادثة', 'Start a conversation');
            return `<button class="chat-contact ${active ? 'is-active' : ''}" type="button" data-chat-peer="${esc(c.peerId)}">
                <span class="chat-contact-avatar">${esc((c.peerName || '؟').slice(0, 1))}</span>
                <span class="chat-contact-main"><strong>${esc(c.peerName)}</strong><small>${esc(preview)}</small></span>
                <span class="chat-contact-side"><time>${esc(formatTime(c.lastSentAt))}</time></span>
            </button>`;
        }).join('');

        const messageHtml = selected ? renderMessagesMarkup(currentMessages) : '';
        const chatPanel = selected ? `
            <header class="chat-conversation-head">
                <span class="chat-contact-avatar large">${esc((selected.peerName || '؟').slice(0, 1))}</span>
                <div class="chat-conversation-person"><strong>${esc(selected.peerName)}</strong><small>${t(isDoctor ? 'مريض مرتبط بموعد' : 'طبيب تم الحجز لديه', isDoctor ? 'Booked patient' : 'Booked doctor')}</small></div>
                <span class="chat-secure-label">${t('متصل بقاعدة البيانات', 'Synced with server')}</span>
            </header>
            <div class="chat-messages" id="chat-messages" aria-live="polite">${messageHtml}</div>
            <div class="chat-composer-tools">
                <button type="button" class="chat-tool-button" id="chat-record-button"><i data-lucide="mic"></i><span>${t('تسجيل صوتي', 'Record voice')}</span></button>
                <span id="chat-record-status" class="chat-record-status" aria-live="polite"></span>
            </div>
            <form class="chat-composer" id="chat-composer">
                <label class="visually-hidden" for="chat-message-input">${t('اكتب رسالتك', 'Type your message')}</label>
                <textarea id="chat-message-input" name="message" rows="1" maxlength="5000" placeholder="${t('اكتب رسالتك هنا...', 'Type your message here...')}"></textarea>
                <button type="submit" aria-label="${t('إرسال الرسالة', 'Send message')}"><span>${t('إرسال', 'Send')}</span><i data-lucide="send"></i></button>
            </form>` : `
            <div class="chat-empty-state chat-welcome"><span class="chat-welcome-icon"><i data-lucide="messages-square"></i></span>
                <h2>${t(isDoctor ? 'رسائلك مع المرضى هتظهر هنا' : 'ابدأ محادثة مع طبيبك', isDoctor ? 'Your patient messages will appear here' : 'Start a conversation with your doctor')}</h2>
                <p>${t(isDoctor ? 'بمجرد حجز أي مريض موعدًا معك، سيظهر هنا لتتمكن من محادثته.' : 'احجز موعدًا مع طبيب أولًا لتظهر محادثته هنا.', isDoctor ? 'Once a patient books an appointment with you, they will appear here.' : 'Book an appointment with a doctor first to unlock chat.')}</p>
                ${!isDoctor ? `<a class="chat-find-doctor" href="/Patient/find_doctor">${t('ابحث عن طبيب', 'Find a doctor')}</a>` : ''}
            </div>`;

        root.innerHTML = `
            <div class="page-header"><div><h1 class="page-title">${title}</h1><p class="page-subtitle">${intro}</p></div></div>
            <section class="chat-workspace" aria-label="${t('مساحة المحادثات', 'Chat workspace')}">
                <aside class="chat-sidebar-panel">
                    <div class="chat-panel-heading"><div><strong>${t('المحادثات', 'Conversations')}</strong><small>${conversationsList.length} ${t('محادثة', 'conversations')}</small></div><span class="chat-count-icon">${conversationsList.length}</span></div>
                    <div class="chat-contacts">${contactHtml || `<div class="chat-empty-contacts">${t('لا توجد محادثات متاحة بعد.', 'No conversations available yet.')}</div>`}</div>
                </aside>
                <section class="chat-conversation-panel">${chatPanel}</section>
            </section>`;

        $('.chat-contacts', root)?.addEventListener('click', e => {
            const button = e.target.closest('[data-chat-peer]');
            if (button) render(button.dataset.chatPeer);
        });

        const composer = $('#chat-composer', root);
        composer?.addEventListener('submit', async e => {
            e.preventDefault();
            const input = $('#chat-message-input', composer);
            const text = (input?.value || '').trim();
            if (!text || !selected) return;
            const submitBtn = composer.querySelector('button[type="submit"]');
            if (submitBtn) submitBtn.disabled = true;
            try {
                const token = await getAntiForgeryToken();
                const res = await fetch('/Chat/SendTextMessage', {
                    method: 'POST',
                    credentials: 'same-origin',
                    headers: {
                        'Content-Type': 'application/json',
                        'RequestVerificationToken': token
                    },
                    body: JSON.stringify({ receiverId: Number(selected.peerId), text })
                });
                if (!res.ok) throw new Error('Send failed');
                input.value = '';
                await refreshSelectedMessages();
                input.focus();
            } catch (_) {
                notify(t('تعذر إرسال الرسالة. حاول مرة أخرى.', 'Could not send message.'));
            } finally {
                if (submitBtn) submitBtn.disabled = false;
            }
        });

        $('#chat-record-button', root)?.addEventListener('click', toggleRecording);

        if (window.lucide) window.lucide.createIcons();
        scrollMessagesToBottom();
        startPolling();
    }

    function openChats(peerId = null) {
        if (peerId != null) selectedPeerId = Number(peerId);
        if (window.ShifaaTabs?.activate) {
            window.ShifaaTabs.activate('chats');
        } else {
            history.replaceState(null, '', '#chats');
            render(peerId);
        }
    }

    function init() {
        document.addEventListener('click', e => {
            const btn = e.target.closest('.js-open-patient-chat');
            if (!btn) return;
            e.preventDefault();
            openChats(btn.dataset.peerId || null);
        });

        if (location.hash === '#chats') render(selectedPeerId);

        window.addEventListener('beforeunload', () => {
            clearInterval(pollTimer);
            clearInterval(recordingTimer);
            activeStream?.getTracks().forEach(track => track.stop());
        });
    }

    window.ShifaaChat = {
        mount() {
            render(selectedPeerId);
        },
        openPeer(peerId) {
            openChats(peerId);
        },
        openConversation(id) {
            openChats(id);
        },
        refresh() {
            if (location.hash === '#chats') render(selectedPeerId);
        }
    };

    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', init, { once: true });
    else init();
})();
