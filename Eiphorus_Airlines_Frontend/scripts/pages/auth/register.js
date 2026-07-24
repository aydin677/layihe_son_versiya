/* ==========================================================
   Eiphorus Airlines — Register Page
   Tüm validation real-time çalışır.
   ========================================================== */

const API_BASE = "http://localhost:5123/api";

// ─── DOM refs ──────────────────────────────────────────────
const form            = document.getElementById("registerForm");
const video           = document.getElementById("registerVideo");
const goLogin         = document.getElementById("goLogin");
const password        = document.getElementById("password");
const confirmPassword = document.getElementById("confirmPassword");
const toggles         = document.querySelectorAll(".toggle-password");
const citizenship     = document.getElementById("citizenship");
const countryCode     = document.getElementById("countryCode");
const documentType    = document.getElementById("documentType");
const idCardType      = document.getElementById("idCardType");

// ─── Debounce helper ───────────────────────────────────────
function debounce(fn, ms) {
    let t;
    return (...args) => { clearTimeout(t); t = setTimeout(() => fn(...args), ms); };
}

// ─── t() shortcut ──────────────────────────────────────────
function t(key, fallback = "") {
    return window.translations?.[key] ?? fallback;
}

/* =========================
   INIT
========================= */
document.addEventListener("DOMContentLoaded", () => {
    initVideo();
    initPasswordToggle();
    initGoLogin();
    initDocumentLogic();
    initRealtimeValidation();
    initFormSubmit();
});

/* =========================
   VIDEO
========================= */
function initVideo() {
    if (!video) return;
    video.src = "../../assets/videos/hostess/register_1.mp4";
    video.muted = true;
    video.playsInline = true;
    video.play().catch(() => {});
    video.onended = () => { video.currentTime = video.duration; };
}

async function playVideo(src, callback) {
    if (!video) return callback?.();
    try {
        video.pause();
        video.src = src;
        await video.play();
        const fb = setTimeout(() => callback?.(), 6000);
        video.onended = () => { clearTimeout(fb); callback?.(); };
    } catch { callback?.(); }
}

/* =========================
   COUNTRIES LOAD
========================= */
async function loadCountries(lang = "az") {
    if (!citizenship || !countryCode) return;
    const prevC = citizenship.value;
    const prevP = countryCode.value;
    citizenship.innerHTML = "";
    countryCode.innerHTML = "";

    const files = { az: "countries_az.json", en: "countries_en.json", ru: "countries_ru.json" };
    const [namesRes, codesRes] = await Promise.all([
        fetch(`../../data/countries/${files[lang]}`),
        fetch(`../../data/countries/countries.json`)
    ]);
    const names = await namesRes.json();
    const codes = await codesRes.json();

    const phoneMap = {};
    codes.forEach(c => { phoneMap[c.code] = c.phone_code; });

    const mkPH = (text) => {
        const o = document.createElement("option");
        o.value = ""; o.disabled = true; o.selected = true;
        o.textContent = text;
        return o;
    };

    citizenship.appendChild(mkPH(t("citizenship", "Citizenship")));
    countryCode.appendChild(mkPH(t("country_code", "Country code")));

    Object.entries(names)
        .sort((a, b) => a[1].localeCompare(b[1], lang))
        .forEach(([code, name]) => {
            const o1 = document.createElement("option");
            o1.value = code; o1.textContent = name;
            citizenship.appendChild(o1);

            const o2 = document.createElement("option");
            o2.value = code;
            o2.textContent = `${phoneMap[code] || ""} - ${name}`;
            countryCode.appendChild(o2);
        });

    if (prevC) citizenship.value = prevC;
    if (prevP) countryCode.value  = prevP;

    // Vatandaşlık yüklendikten sonra belge tiplerini güncelle
    updateDocumentTypes();
}

/* =========================
   INLINE ERROR / OK HELPERS
========================= */
function setFieldError(id, msg) {
    const el = document.getElementById(id);
    if (!el) return;
    el.textContent = msg;
    el.className   = msg ? "field-error" : "";
}

function setFieldOk(id) { setFieldError(id, ""); }

function markInput(inputId, ok) {
    const el = document.getElementById(inputId);
    if (!el) return;
    el.classList.toggle("input-ok",    ok);
    el.classList.toggle("input-error", !ok);
}

/* =========================
   DOCUMENT RULES — Country-based configuration
   Her ülke kendi belge türlerini ve alanlarını tanımlar.
   Yeni ülke eklemek: sadece bu objeye bir giriş eklemek yeterli.
========================= */
const DOCUMENT_RULES = {
    // ── Azerbaijan ──────────────────────────────────────────
    AZ: {
        types: [
            { value: "passport",  labelKey: "passport"  },
            { value: "id_card",   labelKey: "id_card"   }
        ],
        passport: {
            fields: ["docNumberGroup", "expiryGroup"],
            docNumberLabelKey: "passport_number",
            docNumberPlaceholder: "passport_number",
            docNumberPattern: null   // any
        },
        id_card: {
            subtypes: [
                { value: "new", labelKey: "id_card_new" },
                { value: "old", labelKey: "id_card_old" }
            ],
            new: {
                fields: ["finGroup", "expiryGroup"],
                fin: { pattern: /^[A-Z0-9]{7}$/, errorKey: "error_fin_format" }
            },
            old: {
                fields: ["serialGroup", "expiryGroup"],
                serial: { pattern: /^[A-Z]{2}\d{7}$/, errorKey: "error_serial_format" }
            }
        }
    },
    // ── Turkey ──────────────────────────────────────────────
    TR: {
        types: [
            { value: "passport",         labelKey: "passport"        },
            { value: "national_id_tr",   labelKey: "national_id_tr"  }
        ],
        passport: {
            fields: ["docNumberGroup", "expiryGroup"],
            docNumberLabelKey: "passport_number",
            docNumberPattern: null
        },
        national_id_tr: {
            fields: ["docNumberGroup", "expiryGroup"],
            docNumberLabelKey: "doc_number_label",
            docNumberPattern: /^\d{11}$/
        }
    },
    // ── Germany ─────────────────────────────────────────────
    DE: {
        types: [
            { value: "passport",        labelKey: "passport"         },
            { value: "personalausweis", labelKey: "personalausweis"  }
        ],
        passport: {
            fields: ["docNumberGroup", "expiryGroup"],
            docNumberLabelKey: "passport_number",
            docNumberPattern: null
        },
        personalausweis: {
            fields: ["docNumberGroup", "expiryGroup"],
            docNumberLabelKey: "doc_number_label",
            docNumberPattern: null
        }
    },
    // ── France ──────────────────────────────────────────────
    FR: {
        types: [
            { value: "passport", labelKey: "passport" },
            { value: "id_card",  labelKey: "id_card"  }
        ],
        passport: {
            fields: ["docNumberGroup", "expiryGroup"],
            docNumberLabelKey: "passport_number",
            docNumberPattern: null
        },
        id_card: {
            fields: ["docNumberGroup", "expiryGroup"],
            docNumberLabelKey: "doc_number_label",
            docNumberPattern: null
        }
    },
    // ── United States ────────────────────────────────────────
    US: {
        types: [
            { value: "passport",      labelKey: "passport"      },
            { value: "state_id",      labelKey: "state_id"      },
            { value: "drivers_license", labelKey: "drivers_license" }
        ],
        passport: {
            fields: ["docNumberGroup", "expiryGroup"],
            docNumberLabelKey: "passport_number",
            docNumberPattern: null
        },
        state_id: {
            fields: ["docNumberGroup", "expiryGroup"],
            docNumberLabelKey: "doc_number_label",
            docNumberPattern: null
        },
        drivers_license: {
            fields: ["docNumberGroup", "expiryGroup"],
            docNumberLabelKey: "doc_number_label",
            docNumberPattern: null
        }
    },
    // ── Default (tüm diğer ülkeler) ────────────────────────
    DEFAULT: {
        types: [
            { value: "passport", labelKey: "passport" }
        ],
        passport: {
            fields: ["docNumberGroup", "expiryGroup"],
            docNumberLabelKey: "passport_number",
            docNumberPattern: null
        }
    }
};

/** Seçilen ülkeye ait kuralı döndürür; yoksa DEFAULT kullanır */
function getCountryRule() {
    const code = citizenship?.value?.toUpperCase() || "DEFAULT";
    return DOCUMENT_RULES[code] ?? DOCUMENT_RULES.DEFAULT;
}

/** citizenship değişince documentType seçeneklerini güncelle */
function updateDocumentTypes() {
    if (!documentType) return;
    const rule = getCountryRule();

    // Mevcut seçimi koru (mümkünse)
    const prev = documentType.value;
    documentType.innerHTML = "";

    const ph = document.createElement("option");
    ph.value = ""; ph.disabled = true; ph.selected = true;
    documentType.appendChild(ph);

    rule.types.forEach(({ value, labelKey }) => {
        const opt = document.createElement("option");
        opt.value = value;
        opt.setAttribute("data-lang", labelKey);
        opt.textContent = t(labelKey, labelKey);
        documentType.appendChild(opt);
    });

    // Önceki seçim hâlâ geçerliyse koru
    if (prev && rule.types.some(tp => tp.value === prev)) {
        documentType.value = prev;
    } else {
        documentType.value = "";
    }

    // Alanları sıfırla
    if (idCardType) idCardType.value = "";
    updateDocumentFields();
}

/* =========================
   AGE VALIDATION (18+)
========================= */
function validateAge() {
    const val = document.getElementById("birthDate")?.value;
    if (!val) return true; // required check HTML5'e bırakıldı
    const birth = new Date(val);
    const today = new Date();
    const age18 = new Date(birth.getFullYear() + 18, birth.getMonth(), birth.getDate());
    if (today < age18) {
        setFieldError("errorFormGlobal", t("error_age_minimum", "You must be at least 18 years old to register."));
        return false;
    }
    return true;
}

/* =========================
   DOCUMENT LOGIC
========================= */
function showEl(id) {
    const el = document.getElementById(id);
    if (el) el.style.display = "flex";   // flex-direction:column ile uyumlu
}
function hideEl(id) {
    const el = document.getElementById(id);
    if (el) el.style.display = "none";
}

function clearDocInputs() {
    ["finCode","serialNumber","documentNumber","expiryDate"].forEach(id => {
        const el = document.getElementById(id);
        if (el) {
            el.value = "";
            el.removeAttribute("required");
            el.classList.remove("input-ok","input-error");
            el.disabled = true;  // Disable until document type is selected
            el.placeholder = t("select_doc_type_first", "Select document type first");
        }
    });
    if (idCardType) {
        idCardType.value = "";
        idCardType.removeAttribute("required");
        idCardType.classList.remove("input-ok","input-error");
    }
    ["errorIdCardType","errorFin","errorSerial","errorDocNum","errorExpiry","errorDocDuplicate"]
        .forEach(id => setFieldOk(id));
}

function updateDocumentFields() {
    const type    = documentType?.value || "";
    const sub     = idCardType?.value   || "";
    const rule    = getCountryRule();
    const typeRule = rule[type];

    // Tümünü gizle ve temizle
    ["idCardTypeGroup","finGroup","serialGroup","docNumberGroup","expiryGroup"]
        .forEach(hideEl);
    clearDocInputs();

    if (!type || !typeRule) return;

    // Subtype selector (id_card with subtypes)
    if (typeRule.subtypes) {
        // Rebuild subtype options from rule
        const subSel = document.getElementById("idCardType");
        if (subSel) {
            subSel.innerHTML = "";
            const ph = document.createElement("option");
            ph.value = ""; ph.disabled = true; ph.selected = true;
            subSel.appendChild(ph);
            typeRule.subtypes.forEach(({ value, labelKey }) => {
                const opt = document.createElement("option");
                opt.value = value;
                opt.setAttribute("data-lang", labelKey);
                opt.textContent = t(labelKey, labelKey);
                subSel.appendChild(opt);
            });
            subSel.value = sub;
        }
        showEl("idCardTypeGroup");
        document.getElementById("idCardType")?.setAttribute("required", "");

        const subRule = typeRule[sub];
        if (sub && subRule) {
            subRule.fields.forEach(showEl);
            // Enable and set placeholders
            if (subRule.fin) {
                const finEl = document.getElementById("finCode");
                if (finEl) {
                    finEl.setAttribute("required", "");
                    finEl.disabled = false;
                    finEl.placeholder = t("fin_code", "FIN Code");
                }
            }
            if (subRule.serial) {
                const serEl = document.getElementById("serialNumber");
                if (serEl) {
                    serEl.setAttribute("required", "");
                    serEl.disabled = false;
                    serEl.placeholder = t("serial_number", "Serial Number");
                }
            }
            const expEl = document.getElementById("expiryDate");
            if (expEl) {
                expEl.setAttribute("required", "");
                expEl.disabled = false;
            }
        }

    } else {
        // Simple doc type (passport, national_id, etc.)
        const lbl = document.getElementById("docNumberLabel");
        if (lbl) {
            lbl.setAttribute("data-lang", typeRule.docNumberLabelKey);
            lbl.textContent = t(typeRule.docNumberLabelKey, "Document number");
        }
        const inp = document.getElementById("documentNumber");
        if (inp) {
            inp.placeholder = t(typeRule.docNumberLabelKey, "Document number");
            inp.setAttribute("required", "");
            inp.disabled = false;  // Enable the input
        }

        typeRule.fields.forEach(showEl);
        const expEl = document.getElementById("expiryDate");
        if (expEl) {
            expEl.setAttribute("required", "");
            expEl.disabled = false;
        }
    }
}

function initDocumentLogic() {
    // citizenship değişince document type seçeneklerini güncelle
    citizenship?.addEventListener("change", () => {
        if (idCardType) idCardType.value = "";
        updateDocumentTypes();
    });

    documentType?.addEventListener("change", () => {
        if (idCardType) idCardType.value = "";
        updateDocumentFields();
    });
    idCardType?.addEventListener("change", updateDocumentFields);
}

/* =========================
   PASSWORD RULES
========================= */
const SPECIAL_RE = /[!@#$%^&*()\-_+=]/;
const RULES = [
    { id: "rule-length",  test: (v) => v.length >= 8 },
    { id: "rule-upper",   test: (v) => /[A-Z]/.test(v) },
    { id: "rule-lower",   test: (v) => /[a-z]/.test(v) },
    { id: "rule-digit",   test: (v) => /\d/.test(v) },
    { id: "rule-special", test: (v) => SPECIAL_RE.test(v) }
];

function updatePasswordRules(val) {
    RULES.forEach(rule => {
        const li = document.getElementById(rule.id);
        if (!li) return;
        const pass = rule.test(val);
        li.classList.toggle("rule-pass", pass);
        li.classList.toggle("rule-fail", val.length > 0 && !pass);
        // ☐ / ✓ prefix
        const icon = pass ? "✓" : "☐";
        const span = li.querySelector("span");
        if (span) li.innerHTML = `${icon} <span ${span.getAttribute("data-lang") ? `data-lang="${span.getAttribute("data-lang")}"` : ""}>${span.textContent}</span>`;
    });
}

function allRulesPass(val) {
    return RULES.every(rule => rule.test(val));
}

/* =========================
   DUPLICATE CHECK (debounced)
========================= */
const checkEmail = debounce(async (val) => {
    if (!val || !val.includes("@")) return;
    try {
        const res  = await fetch(`${API_BASE}/auth/check-email?email=${encodeURIComponent(val)}`);
        const data = await res.json();
        if (data.taken) {
            setFieldError("errorEmail", t("error_email_duplicate","This email is already registered."));
            markInput("email", false);
        } else {
            setFieldOk("errorEmail");
            markInput("email", true);
        }
    } catch { /* network — sessiz geç */ }
}, 600);

const checkPhone = debounce(async (val) => {
    const digits = val.replace(/\D/g, "");
    if (digits.length < 7) return;
    try {
        const res  = await fetch(`${API_BASE}/auth/check-phone?phone=${encodeURIComponent(val)}`);
        const data = await res.json();
        if (data.taken) {
            setFieldError("errorPhone", t("error_phone_duplicate","This phone number is already registered."));
            markInput("phone", false);
        } else {
            setFieldOk("errorPhone");
            markInput("phone", true);
        }
    } catch { }
}, 600);

const checkDocument = debounce(async (val) => {
    if (!val || val.length < 4) return;
    try {
        const res  = await fetch(`${API_BASE}/auth/check-document?number=${encodeURIComponent(val)}`);
        const data = await res.json();
        if (data.taken) {
            setFieldError("errorDocDuplicate", t("error_doc_duplicate","An account with this document already exists."));
        } else {
            setFieldOk("errorDocDuplicate");
        }
    } catch { }
}, 600);

/* =========================
   REAL-TIME VALIDATION
========================= */
function initRealtimeValidation() {

    // ── Password rules
    password?.addEventListener("input", () => {
        updatePasswordRules(password.value);
        if (confirmPassword.value) validatePasswordMatch();
    });

    // ── Confirm password match
    confirmPassword?.addEventListener("input",  validatePasswordMatch);
    confirmPassword?.addEventListener("blur",   validatePasswordMatch);

    // ── Email
    const emailInp = document.getElementById("email");
    emailInp?.addEventListener("input", () => {
        const val = emailInp.value.trim();
        if (!val) { setFieldOk("errorEmail"); return; }
        if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(val)) {
            setFieldError("errorEmail", t("error_email_format","Please enter a valid email."));
            markInput("email", false);
            return;
        }
        setFieldOk("errorEmail");
        checkEmail(val);
    });
    emailInp?.addEventListener("blur", () => {
        if (emailInp.value.trim()) checkEmail(emailInp.value.trim());
    });

    // ── Phone
    const phoneInp = document.getElementById("phone");
    phoneInp?.addEventListener("input", () => {
        // Auto-format
        formatPhoneNumber(phoneInp);

        const val = phoneInp.value.trim();
        if (!val) { setFieldOk("errorPhone"); return; }
        const digits = val.replace(/\D/g, "");
        if (digits.length < 7) {
            setFieldError("errorPhone", t("error_phone_format","Please enter a valid phone number."));
            markInput("phone", false);
            return;
        }
        setFieldOk("errorPhone");
        checkPhone(val);
    });
    phoneInp?.addEventListener("blur", () => {
        if (phoneInp.value.trim()) checkPhone(phoneInp.value.trim());
    });

    // ── Document fields (FIN, Serial, Document Number, Passport Number)
    const docTriggers = ["finCode","serialNumber","documentNumber"];
    docTriggers.forEach(id => {
        const el = document.getElementById(id);
        el?.addEventListener("input",  () => { if (el.value.trim().length >= 4) checkDocument(buildDocNumber()); });
        el?.addEventListener("blur",   () => { if (el.value.trim()) checkDocument(buildDocNumber()); });
    });
}

function validatePasswordMatch() {
    if (!confirmPassword.value) { setFieldOk("errorPasswordMatch"); return; }
    if (password.value !== confirmPassword.value) {
        setFieldError("errorPasswordMatch", t("passwords_do_not_match","Passwords do not match."));
        markInput("confirmPassword", false);
    } else {
        setFieldOk("errorPasswordMatch");
        markInput("confirmPassword", true);
    }
}

/* =========================
   PHONE AUTO-FORMAT
   Ülke koduna göre yazarken formatla.
========================= */

// Format kuralları: ülke kodu → { len, pattern }
// pattern: X = rakam, diğerleri ayraç
const PHONE_FORMATS = {
    AZ: { len: 9,  pattern: "XXX-XXX-XX-XX" },  // 050-825-20-92 (9 rakam)
    TR: { len: 10, pattern: "XXX-XXX-XXXX"  },  // 530-123-4567
    RU: { len: 10, pattern: "XXX-XXX-XX-XX" },  // 912-345-67-89
    US: { len: 10, pattern: "(XXX) XXX-XXXX" }, // (555) 123-4567
    GB: { len: 10, pattern: "XXXX-XXXXXX"   },  // 7911-123456
    DE: { len: 10, pattern: "XXXX-XXXXXX"   },
};

function formatPhoneNumber(input) {
    const selectedCountry = countryCode?.value?.toUpperCase() || "";
    const fmt = PHONE_FORMATS[selectedCountry];

    // Format kuralı yoksa sadece rakamları tut
    if (!fmt) {
        // Non-digit characters'ı kaldır, daha temiz görünüm
        const digits = input.value.replace(/\D/g, "").slice(0, 15);
        input.value = digits;
        return;
    }

    // Mevcut rakamları al
    const digits = input.value.replace(/\D/g, "").slice(0, fmt.len);
    if (!digits) { input.value = ""; return; }

    // Pattern'e göre formatla
    let result = "";
    let di = 0;  // digit index
    for (let i = 0; i < fmt.pattern.length && di < digits.length; i++) {
        if (fmt.pattern[i] === "X") {
            result += digits[di++];
        } else {
            result += fmt.pattern[i];
        }
    }
    input.value = result;
}

function buildDocNumber() {
    const type    = documentType?.value || "";
    const sub     = idCardType?.value   || "";
    const rule    = getCountryRule();
    const typeRule = rule[type];

    if (!typeRule) return "";

    // Subtype-based (e.g. AZ id_card)
    if (typeRule.subtypes) {
        const subRule = typeRule[sub];
        if (!subRule) return "";
        if (subRule.fin)    return document.getElementById("finCode")?.value.trim()     || "";
        if (subRule.serial) return document.getElementById("serialNumber")?.value.trim() || "";
    }

    // Simple (passport, etc.)
    return document.getElementById("documentNumber")?.value.trim() || "";
}

/* =========================
   PASSWORD TOGGLE
========================= */
function initPasswordToggle() {
    toggles.forEach(toggle => {
        const icon = toggle.querySelector("img");
        toggle.addEventListener("click", () => {
            const inp = toggle.previousElementSibling;
            if (!inp) return;
            inp.type = inp.type === "password" ? "text" : "password";
            icon.src = inp.type === "password"
                ? "../../assets/images/icons/eye.svg"
                : "../../assets/images/icons/eye-closed.svg";
        });
    });
}

/* =========================
   GO LOGIN
========================= */
function initGoLogin() {
    goLogin?.addEventListener("click", e => {
        e.preventDefault();
        playVideo("../../assets/videos/hostess/register_2.mp4",
            () => window.location.href = "back_to_sign_in.html");
    });
}

/* =========================
   FULL VALIDATION (submit)
========================= */
function runFullValidation() {
    let ok = true;

    // ── Age check (18+)
    if (!validateAge()) return false;

    // Password rules
    if (!allRulesPass(password.value)) {
        setFieldError("rule-special", t("error_password_rules","Password must meet all requirements."));
        updatePasswordRules(password.value);
        ok = false;
    }

    // Password match
    if (password.value !== confirmPassword.value) {
        setFieldError("errorPasswordMatch", t("passwords_do_not_match","Passwords do not match."));
        markInput("confirmPassword", false);
        ok = false;
    }

    // Document fields
    const type    = documentType?.value || "";
    const sub     = idCardType?.value   || "";
    const rule    = getCountryRule();
    const typeRule = rule[type];

    if (!type) {
        setFieldError("errorFormGlobal", t("error_doc_type_required","Please select a document type."));
        ok = false;
    }

    if (type && typeRule) {
        if (typeRule.subtypes) {
            // Subtype required
            if (!sub) {
                setFieldError("errorIdCardType", t("error_id_card_type_required","Please select the identity card type."));
                ok = false;
            }
            const subRule = typeRule[sub];
            if (sub && subRule) {
                // FIN format
                if (subRule.fin) {
                    const fin = document.getElementById("finCode")?.value.trim() || "";
                    if (!fin) {
                        setFieldError("errorFin", t("error_fin_required","FIN code is required.")); ok = false;
                    } else if (!subRule.fin.pattern.test(fin)) {
                        setFieldError("errorFin", t("error_fin_format","FIN must be exactly 7 uppercase letters/numbers.")); ok = false;
                    }
                }
                // Serial format
                if (subRule.serial) {
                    const ser = document.getElementById("serialNumber")?.value.trim() || "";
                    if (!ser) {
                        setFieldError("errorSerial", t("error_serial_required","Serial number is required.")); ok = false;
                    } else if (!subRule.serial.pattern.test(ser)) {
                        setFieldError("errorSerial", t("error_serial_format","Format: AA1234567")); ok = false;
                    }
                }
            }
        } else {
            // Simple type — docNumber required
            if (!document.getElementById("documentNumber")?.value.trim()) {
                setFieldError("errorDocNum", t("error_docnum_required","Document number is required.")); ok = false;
            } else if (typeRule.docNumberPattern) {
                const val = document.getElementById("documentNumber").value.trim();
                if (!typeRule.docNumberPattern.test(val)) {
                    setFieldError("errorDocNum", t("error_docnum_format","Invalid document number format.")); ok = false;
                }
            }
        }

        // ── Expiry date: validate using server-side UTC comparison
        const expiryVal = document.getElementById("expiryDate")?.value;
        if (!expiryVal) {
            setFieldError("errorExpiry", t("error_expiry_required","Expiry date is required.")); ok = false;
        } else {
            // Compare against today (UTC) — we use the same logic as server DateTime.UtcNow
            const today   = new Date();
            const todayUTC = new Date(Date.UTC(today.getUTCFullYear(), today.getUTCMonth(), today.getUTCDate()));
            const expiry  = new Date(expiryVal + "T00:00:00Z");
            if (expiry < todayUTC) {
                setFieldError("errorExpiry", t("error_doc_expired","Your document has expired. Please use a valid document."));
                ok = false;
            }
        }
    }

    // Visible duplicate/format errors block submit
    if (document.getElementById("errorEmail")?.textContent)        ok = false;
    if (document.getElementById("errorPhone")?.textContent)        ok = false;
    if (document.getElementById("errorDocDuplicate")?.textContent) ok = false;

    return ok;
}

/* =========================
   SUCCESS OVERLAY
========================= */
function showSuccessOverlay(participantNumber, fullName) {
    document.getElementById("registerSuccess")?.remove();

    const overlay = document.createElement("div");
    overlay.id = "registerSuccess";
    overlay.style.cssText = "position:fixed;inset:0;background:rgba(0,0,0,.75);display:flex;align-items:center;justify-content:center;z-index:9999;padding:20px;";

    overlay.innerHTML = `
        <div style="background:#fff;border-radius:16px;padding:40px 32px;max-width:420px;width:100%;text-align:center;box-shadow:0 8px 40px rgba(0,0,0,.3);">
            <div style="font-size:48px;margin-bottom:12px;">🎉</div>
            <h2 style="margin:0 0 8px;color:#1a3c6e;font-size:22px;">${t("register_success_title","Welcome")}, ${fullName}!</h2>
            <p style="color:#555;margin:0 0 24px;font-size:14px;">${t("register_success_desc","Your account has been created successfully.")}</p>
            <div style="background:#f0f4ff;border:2px dashed #1a3c6e;border-radius:10px;padding:16px;margin-bottom:24px;">
                <p style="margin:0 0 6px;font-size:12px;color:#666;text-transform:uppercase;letter-spacing:.5px;">${t("participant_code_label","Your Member / Participant Code")}</p>
                <p id="participantCodeDisplay" style="margin:0;font-size:26px;font-weight:700;color:#1a3c6e;letter-spacing:2px;">${participantNumber}</p>
                <p style="margin:8px 0 0;font-size:12px;color:#e63946;">⚠ ${t("participant_code_warning","Save this code — you will use it to log in.")}</p>
            </div>
            <button id="copyCodeBtn" style="background:#f0f4ff;border:1px solid #1a3c6e;color:#1a3c6e;padding:8px 20px;border-radius:8px;cursor:pointer;font-size:13px;margin-bottom:12px;margin-right:8px;">📋 ${t("copy_code","Copy Code")}</button>
            <button id="goToLoginBtn" style="background:#1a3c6e;border:none;color:#fff;padding:10px 24px;border-radius:8px;cursor:pointer;font-size:14px;font-weight:600;">${t("go_to_login","Go to Login")} →</button>
        </div>`;

    document.body.appendChild(overlay);

    document.getElementById("copyCodeBtn").addEventListener("click", () => {
        navigator.clipboard.writeText(participantNumber).then(() => {
            document.getElementById("copyCodeBtn").textContent = `✓ ${t("copied","Copied!")}`;
        });
    });
    document.getElementById("goToLoginBtn").addEventListener("click", () => {
        playVideo("../../assets/videos/hostess/register_2.mp4",
            () => window.location.href = "back_to_sign_in.html");
    });
}

/* =========================
   FORM SUBMIT
========================= */
function initFormSubmit() {
    if (!form) return;

    form.addEventListener("submit", async e => {
        e.preventDefault();

        if (!runFullValidation()) return;  // frontend validation geçmezse API çağırma

        const submitBtn = form.querySelector("button[type=submit]");
        const origText  = submitBtn.textContent;
        submitBtn.disabled    = true;
        submitBtn.textContent = "…";

        const docTypeVal    = documentType?.value || "";
        const idSubVal      = idCardType?.value   || "";
        // Backend expects "Passport" or "IdCard" — map from rule
        const hasSubtypes   = getCountryRule()[docTypeVal]?.subtypes != null;
        const backendDocType = docTypeVal === "passport" ? "Passport"
                             : hasSubtypes               ? "IdCard"
                             : "Passport"; // fallback

        try {
            const payload = {
                firstName:       document.getElementById("firstName").value.trim(),
                lastName:        document.getElementById("lastName").value.trim(),
                birthDate:       document.getElementById("birthDate").value,
                gender:          document.getElementById("gender").value,
                documentType:    backendDocType,
                documentNumber:  buildDocNumber(),
                expiryDate:      document.getElementById("expiryDate")?.value || "",
                citizenship:     citizenship.value,
                countryCode:     countryCode.value,
                phone:           document.getElementById("phone").value.trim(),
                email:           document.getElementById("email").value.trim(),
                password:        password.value,
                confirmPassword: confirmPassword.value
            };

            const res  = await fetch(`${API_BASE}/auth/register`, {
                method:  "POST",
                headers: { "Content-Type": "application/json" },
                body:    JSON.stringify(payload)
            });
            const data = await res.json();

            if (!res.ok) {
                setFieldError("errorFormGlobal", data.message || t("register_error","Registration failed."));
                return;
            }

            setFieldOk("errorFormGlobal");
            localStorage.setItem("access_token",  data.token);
            localStorage.setItem("refresh_token", data.refreshToken);
            localStorage.setItem("token_expires", data.expiresAt);
            localStorage.setItem("current_user",  JSON.stringify({
                participantNumber: data.participantNumber,
                fullName:          data.fullName,
                email:             data.email
            }));

            showSuccessOverlay(data.participantNumber, data.fullName);

        } catch {
            setFieldError("errorFormGlobal", t("network_error","Network error. Please check your connection."));
        } finally {
            submitBtn.disabled    = false;
            submitBtn.textContent = origText;
        }
    });
}
