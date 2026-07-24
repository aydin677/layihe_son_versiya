/**
 * check_email.js
 * Sayfa özel davranışlar:
 *  - data-lang-html attribute'larını innerHTML ile doldurur
 *    (<strong> gibi tag'lerin render edilmesi için gerekli)
 *  - Dil değişiminde otomatik günceller
 */

document.addEventListener("DOMContentLoaded", applyHtmlLang);

document.addEventListener("languageChanged", applyHtmlLang);

function applyHtmlLang() {
    const t = window.translations || {};

    document.querySelectorAll("[data-lang-html]").forEach(el => {
        const key  = el.getAttribute("data-lang-html");
        const text = t[key];
        if (text !== undefined) {
            el.innerHTML = text;
        }
    });
}
