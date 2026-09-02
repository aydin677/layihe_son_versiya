/**
 * Eiphorus Airlines — Chatbot Component
 * ========================================
 * Modes:
 *   "floating"   → Home page bottom-right widget
 *   "fullscreen" → 24/7 Support page full-screen chat
 *
 * All UI text loaded from:
 *   data/languages/{lang}/chat_bot/chat_bot_{lang}.json
 *
 * No hardcoded text — everything comes from translations.
 */

const CHAT_API = "http://localhost:5123/api/chat";

const AVATAR_SRC = new URL(
    "../../assets/images/services/24_7_support.jpeg",
    import.meta.url
).href;

// ─── State ────────────────────────────────────────────────────────────────────
let conversationId = null;
let isTyping       = false;

// Loaded chat translations (separate from page translations)
let chatT = {};

// Depth helper: chatbot.js lives at scripts/components/ — assets at root
// Language JSON lives at data/languages/{lang}/chat_bot/chat_bot_{lang}.json
// Relative from chatbot.js: ../../data/languages/...
const LANG_BASE = new URL("../../data/languages", import.meta.url).href;

// ─── Translation loader ───────────────────────────────────────────────────────
async function loadChatTranslations(lang) {
    const validLang = ["az", "en", "ru"].includes(lang) ? lang : "en";
    try {
        const url = `${LANG_BASE}/${validLang}/chat_bot/chat_bot_${validLang}.json`;
        const res = await fetch(url);
        if (!res.ok) throw new Error(`HTTP ${res.status}`);
        chatT = await res.json();
    } catch {
        // Fallback: inline English so chatbot is always functional
        chatT = {
            chat_title:          "Eiphorus AI",
            chat_status:         "● Online",
            chat_placeholder:    "Type a message…",
            chat_fs_title:       "Eiphorus AI Assistant",
            chat_fs_status:      "● Online — 24/7",
            chat_fs_placeholder: "Type your question…",
            chat_error:          "Sorry, something went wrong. Please try again.",
            chat_welcome:        "Hello! I'm the Eiphorus Airlines virtual assistant. ✈️ How can I assist you today?"
        };
    }
}

function t(key) {
    return chatT[key] ?? "";
}

// ─── Session ID ───────────────────────────────────────────────────────────────
function getSessionId() {
    let sid = sessionStorage.getItem("chat_session_id");
    if (!sid) {
        sid = crypto.randomUUID();
        sessionStorage.setItem("chat_session_id", sid);
    }
    return sid;
}

// ─── API ──────────────────────────────────────────────────────────────────────
async function sendToAPI(message) {
    const lang = localStorage.getItem("lang") || "en";

    const headers = { "Content-Type": "application/json" };
    const token   = localStorage.getItem("access_token");
    if (token) headers["Authorization"] = `Bearer ${token}`;

    const res = await fetch(CHAT_API, {
        method: "POST",
        headers,
        body:   JSON.stringify({
            message,
            sessionId:         getSessionId(),
            conversationId:    conversationId ?? null,
            preferredLanguage: lang
        })
    });

    if (!res.ok) throw new Error(`API ${res.status}`);

    const data = await res.json();
    conversationId = data.conversationId;
    return data.reply;
}

// ─── Message Renderer ─────────────────────────────────────────────────────────
function createMessageEl(role, text) {
    const wrap   = document.createElement("div");
    wrap.className = `chat-message chat-message--${role}`;

    if (role === "assistant") {
        const av = document.createElement("img");
        av.src = AVATAR_SRC; av.alt = "Eiphorus AI"; av.className = "chat-avatar";
        wrap.appendChild(av);
    }

    const bubble = document.createElement("div");
    bubble.className   = "chat-bubble";
    bubble.textContent = text;
    wrap.appendChild(bubble);
    return wrap;
}

function createTypingEl() {
    const wrap = document.createElement("div");
    wrap.className = "chat-message chat-message--assistant chat-typing";
    wrap.id = "chatTypingIndicator";

    const av = document.createElement("img");
    av.src = AVATAR_SRC; av.alt = "Eiphorus AI"; av.className = "chat-avatar";
    wrap.appendChild(av);

    const bubble = document.createElement("div");
    bubble.className = "chat-bubble chat-bubble--typing";
    bubble.innerHTML  = "<span></span><span></span><span></span>";
    wrap.appendChild(bubble);
    return wrap;
}

// ─── Send handler ─────────────────────────────────────────────────────────────
async function handleSend(messagesEl, inputEl) {
    const text = inputEl.value.trim();
    if (!text || isTyping) return;

    inputEl.value = "";
    isTyping      = true;

    messagesEl.appendChild(createMessageEl("user", text));

    const typingEl = createTypingEl();
    messagesEl.appendChild(typingEl);
    scrollToBottom(messagesEl);

    try {
        const reply = await sendToAPI(text);
        typingEl.remove();
        messagesEl.appendChild(createMessageEl("assistant", reply));
    } catch {
        typingEl.remove();
        messagesEl.appendChild(
            createMessageEl("assistant", t("chat_error"))
        );
    } finally {
        isTyping = false;
        scrollToBottom(messagesEl);
    }
}

function scrollToBottom(el) { el.scrollTop = el.scrollHeight; }

// ─── Welcome message ──────────────────────────────────────────────────────────
function appendWelcome(messagesEl) {
    messagesEl.appendChild(
        createMessageEl("assistant", t("chat_welcome"))
    );
}

// ─── FLOATING MODE ────────────────────────────────────────────────────────────
async function initFloating() {
    if (document.getElementById("eiChatWidget")) return;

    const lang = localStorage.getItem("lang") || "en";
    await loadChatTranslations(lang);

    const widget = document.createElement("div");
    widget.id        = "eiChatWidget";
    widget.className = "ei-chat-widget ei-chat-widget--closed";
    widget.innerHTML = `
        <button class="ei-chat-toggle" id="eiChatToggle" aria-label="${t("chat_title")}">
            <img src="${AVATAR_SRC}" alt="Chat" class="ei-chat-toggle-avatar">
            <span class="ei-chat-badge" id="eiChatBadge">1</span>
        </button>

        <div class="ei-chat-panel" id="eiChatPanel"
             role="dialog"
             aria-label="${t("chat_title")} Chat">

            <div class="ei-chat-header">
                <img src="${AVATAR_SRC}" alt="${t("chat_title")}" class="ei-chat-header-avatar">
                <div class="ei-chat-header-info">
                    <strong id="eiChatTitle">${t("chat_title")}</strong>
                    <span   id="eiChatStatus" class="ei-chat-status">${t("chat_status")}</span>
                </div>
                <button class="ei-chat-close" id="eiChatClose" aria-label="Close">✕</button>
            </div>

            <div class="ei-chat-messages" id="eiChatMessages"></div>

            <div class="ei-chat-input-row">
                <input
                    type="text"
                    id="eiChatInput"
                    class="ei-chat-input"
                    placeholder="${t("chat_placeholder")}"
                    autocomplete="off"
                    maxlength="500">
                <button class="ei-chat-send" id="eiChatSend" aria-label="Send">➤</button>
            </div>
        </div>`;

    document.body.appendChild(widget);

    const toggle     = widget.querySelector("#eiChatToggle");
    const closeBtn   = widget.querySelector("#eiChatClose");
    const messagesEl = widget.querySelector("#eiChatMessages");
    const inputEl    = widget.querySelector("#eiChatInput");
    const sendBtn    = widget.querySelector("#eiChatSend");
    const badge      = widget.querySelector("#eiChatBadge");
    let opened = false;

    toggle.addEventListener("click", () => {
        opened = !opened;
        widget.classList.toggle("ei-chat-widget--open",   opened);
        widget.classList.toggle("ei-chat-widget--closed", !opened);

        if (opened) {
            badge.style.display = "none";
            if (messagesEl.children.length === 0) appendWelcome(messagesEl);
            setTimeout(() => inputEl.focus(), 300);
        }
    });

    closeBtn.addEventListener("click", () => {
        opened = false;
        widget.classList.remove("ei-chat-widget--open");
        widget.classList.add("ei-chat-widget--closed");
        // Badge yenidən göstərilsin (əgər lazımdırsa)
        // Əvvəlki vəziyyətə qayıtmır, çünki istifadəçi artıq mesajı görmüşdür
    });

    sendBtn.addEventListener("click", () => handleSend(messagesEl, inputEl));

    inputEl.addEventListener("keydown", e => {
        if (e.key === "Enter" && !e.shiftKey) {
            e.preventDefault();
            handleSend(messagesEl, inputEl);
        }
    });

    // Re-apply translations when site language changes
    document.addEventListener("languageChanged", async () => {
        const newLang = localStorage.getItem("lang") || "en";
        await loadChatTranslations(newLang);

        const titleEl  = widget.querySelector("#eiChatTitle");
        const statusEl = widget.querySelector("#eiChatStatus");
        if (titleEl)  titleEl.textContent   = t("chat_title");
        if (statusEl) statusEl.textContent  = t("chat_status");
        inputEl.placeholder                 = t("chat_placeholder");

        // Update welcome message if it exists
        const firstMessage = messagesEl.querySelector(".chat-message--assistant .chat-bubble");
        if (firstMessage && messagesEl.children.length === 1) {
            firstMessage.textContent = t("chat_welcome");
        }
    });
}

// ─── FULLSCREEN MODE ──────────────────────────────────────────────────────────
async function initFullscreen(containerSelector) {
    const container = document.querySelector(containerSelector || "#chatContainer");
    if (!container) return;

    const lang = localStorage.getItem("lang") || "en";
    await loadChatTranslations(lang);

    container.innerHTML = `
        <div class="fs-chat" id="fsChatRoot">

            <div class="fs-chat-header">
                <img src="${AVATAR_SRC}" alt="${t("chat_fs_title")}" class="fs-chat-avatar">
                <div class="fs-chat-header-info">
                    <strong id="fsChatTitle">${t("chat_fs_title")}</strong>
                    <span   id="fsChatStatus" class="fs-chat-status">${t("chat_fs_status")}</span>
                </div>
            </div>

            <div class="fs-chat-messages" id="fsChatMessages"></div>

            <div class="fs-chat-input-row">
                <input
                    type="text"
                    id="fsChatInput"
                    class="fs-chat-input"
                    placeholder="${t("chat_fs_placeholder")}"
                    autocomplete="off"
                    maxlength="500">
                <button class="fs-chat-send" id="fsChatSend" aria-label="Send">➤</button>
            </div>
        </div>`;

    const messagesEl = container.querySelector("#fsChatMessages");
    const inputEl    = container.querySelector("#fsChatInput");
    const sendBtn    = container.querySelector("#fsChatSend");

    appendWelcome(messagesEl);

    sendBtn.addEventListener("click", () => handleSend(messagesEl, inputEl));

    inputEl.addEventListener("keydown", e => {
        if (e.key === "Enter" && !e.shiftKey) {
            e.preventDefault();
            handleSend(messagesEl, inputEl);
        }
    });

    // Re-apply translations when site language changes
    document.addEventListener("languageChanged", async () => {
        const newLang = localStorage.getItem("lang") || "en";
        await loadChatTranslations(newLang);

        const titleEl  = container.querySelector("#fsChatTitle");
        const statusEl = container.querySelector("#fsChatStatus");
        if (titleEl)  titleEl.textContent  = t("chat_fs_title");
        if (statusEl) statusEl.textContent = t("chat_fs_status");
        inputEl.placeholder                = t("chat_fs_placeholder");

        // Update welcome message if it exists
        const firstMessage = messagesEl.querySelector(".chat-message--assistant .chat-bubble");
        if (firstMessage && messagesEl.children.length === 1) {
            firstMessage.textContent = t("chat_welcome");
        }
    });
}

// ─── Public init ──────────────────────────────────────────────────────────────
export function initChatbot(mode, containerSelector) {
    if (mode === "fullscreen") {
        initFullscreen(containerSelector);
    } else {
        initFloating();
    }
}
