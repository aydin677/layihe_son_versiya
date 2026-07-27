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
const phoneCountryCode = document.getElementById("phoneCountryCode");
const phonePrefix      = document.getElementById("phonePrefix");
const phonePrefixGroup = document.getElementById("phonePrefixGroup");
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
document.addEventListener("DOMContentLoaded", async () => {
    // Load document rules and phone validation config first
    await Promise.all([loadDocumentRules(), loadPhoneValidation(), loadDocInputRules()]);

    // If returning from email verification, show success card instead of form
    if (new URLSearchParams(window.location.search).get("verified") === "1") {
        // language.js may have already fired languageChanged before Promise.all resolved.
        // Check if translations are already available; if so call immediately.
        if (window.translations && Object.keys(window.translations).length > 0) {
            showPostVerificationCard();
        } else {
            // Translations not ready yet — wait for the event once
            const showOnce = () => {
                showPostVerificationCard();
                document.removeEventListener("languageChanged", showOnce);
            };
            document.addEventListener("languageChanged", showOnce);
        }
        return; // skip form init
    }

    initVideo();
    initPasswordToggle();
    initGoLogin();
    initDocumentLogic();
    initPhoneLogic();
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
    if (!citizenship) return;
    const prevC = citizenship.value;
    citizenship.innerHTML = "";

    const files = { az: "countries_az.json", en: "countries_en.json", ru: "countries_ru.json" };
    const namesRes = await fetch(`../../data/config/${files[lang]}`);
    const names = await namesRes.json();

    const mkPH = (text) => {
        const o = document.createElement("option");
        o.value = ""; o.disabled = true; o.selected = true;
        o.textContent = text;
        return o;
    };

    citizenship.appendChild(mkPH(t("citizenship", "Citizenship")));

    Object.entries(names)
        .sort((a, b) => a[1].localeCompare(b[1], lang))
        .forEach(([code, name]) => {
            const o1 = document.createElement("option");
            o1.value = code; o1.textContent = name;
            citizenship.appendChild(o1);
        });

    if (prevC) citizenship.value = prevC;

    // Vatandaşlık yüklendikten sonra belge tiplerini güncelle
    updateDocumentTypes();
    
    // Load phone country codes
    await loadPhoneCountryCodes(lang);
}

/* =========================
   PHONE COUNTRY CODES LOAD
========================= */
async function loadPhoneCountryCodes(lang = "az") {
    if (!phoneCountryCode) return;
    
    const prevCode = phoneCountryCode.value;
    phoneCountryCode.innerHTML = "";

    const files = { az: "countries_az.json", en: "countries_en.json", ru: "countries_ru.json" };
    const [namesRes, codesRes] = await Promise.all([
        fetch(`../../data/config/${files[lang]}`),
        fetch(`../../data/config/countries.json`)
    ]);
    const names = await namesRes.json();
    const codes = await codesRes.json();
    PHONE_CODES = codes; // cache globally for callingCode lookup

    const mkPH = (text) => {
        const o = document.createElement("option");
        o.value = ""; o.disabled = true; o.selected = true;
        o.textContent = text;
        return o;
    };

    phoneCountryCode.appendChild(mkPH(t("phone_country_code", "Phone country code")));

    // Sort by country name
    const sortedEntries = Object.entries(names)
        .map(([code, name]) => {
            const countryData = codes.find(c => c.code === code);
            return {
                code,
                name,
                phoneCode: countryData ? countryData.phone_code : null
            };
        })
        .filter(item => item.phoneCode) // Only countries with phone codes
        .sort((a, b) => a.name.localeCompare(b.name, lang));

    sortedEntries.forEach(({ code, name, phoneCode }) => {
        const opt = document.createElement("option");
        opt.value = code;
        opt.textContent = `${phoneCode} - ${name}`;
        phoneCountryCode.appendChild(opt);
    });

    if (prevCode) phoneCountryCode.value = prevCode;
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
   Loaded dynamically from JSON file.
   Scalable architecture: new countries can be added to document_rules.json
========================= */
let DOCUMENT_RULES   = null;
let PHONE_VALIDATION = null;   // loaded from phone_validation.json
let DOC_INPUT_RULES  = null;   // loaded from doc_input_rules.json
let PHONE_CODES      = null;   // loaded from countries.json — array of {code, phone_code}

/** Load document number input rules from JSON configuration file */
async function loadDocInputRules() {
    try {
        const response = await fetch("../../data/config/doc_input_rules.json");
        DOC_INPUT_RULES = await response.json();
        return true;
    } catch (error) {
        console.error("Failed to load doc input rules:", error);
        DOC_INPUT_RULES = null;
        return false;
    }
}

/**
 * Resolve the input sanitization rule for the currently selected
 * citizenship + document type.
 *
 * Resolution order:
 *   1. countries[citizenship][docType]  — country + docType specific
 *   2. countries[citizenship]["passport"] — country-specific passport fallback
 *   3. top-level "passport"             — universal passport rule
 *   4. top-level "identityCard"         — universal identity card fallback
 *
 * Returns null only when DOC_INPUT_RULES failed to load.
 * AZ is intentionally absent from the config — its FIN/serial
 * logic is already handled separately; this function returns null
 * for AZ so the existing handlers remain in full control.
 */
function getDocInputRule() {
    if (!DOC_INPUT_RULES) return null;

    const country    = citizenship?.value?.toUpperCase() || "";
    const docType    = documentType?.value || "";
    const isPassport = docType === "passport";

    // AZ identity card uses FIN/serial inputs — not #documentNumber.
    // Only skip AZ when it is NOT a passport; passport is handled here.
    if (country === "AZ" && !isPassport) return null;

    const countryRules = DOC_INPUT_RULES.countries?.[country];

    // 1. Country + docType specific
    if (countryRules && countryRules[docType]) {
        return countryRules[docType];
    }

    // 2. Country-specific passport fallback
    if (isPassport && countryRules && countryRules["passport"]) {
        return countryRules["passport"];
    }

    // 3. Universal passport rule
    if (isPassport) {
        return DOC_INPUT_RULES.passport ?? null;
    }

    // 4. Universal identity card fallback
    return DOC_INPUT_RULES.identityCard ?? null;
}

/** Load phone validation rules from JSON configuration file */
async function loadPhoneValidation() {
    try {
        const response = await fetch("../../data/config/phone_validation.json");
        const data     = await response.json();
        PHONE_VALIDATION = data.rules;
        return true;
    } catch (error) {
        console.error("Failed to load phone validation rules:", error);
        PHONE_VALIDATION = {
            DEFAULT: { minLength: 5, maxLength: 15, format: null, prefixes: null }
        };
        return false;
    }
}

/** Load document rules from JSON configuration file */
async function loadDocumentRules() {
    try {
        const response = await fetch("../../data/config/document_rules.json");
        const data = await response.json();
        DOCUMENT_RULES = data.rules;
        
        // Convert string patterns to RegExp objects
        Object.keys(DOCUMENT_RULES).forEach(country => {
            const countryRules = DOCUMENT_RULES[country];
            Object.keys(countryRules).forEach(docType => {
                if (docType === 'types') return;
                
                const docRule = countryRules[docType];
                
                // Convert pattern strings to RegExp for simple doc types
                if (docRule.docNumberPattern && typeof docRule.docNumberPattern === 'string') {
                    docRule.docNumberPattern = new RegExp(docRule.docNumberPattern);
                }
                
                // Handle subtypes (e.g., Azerbaijan ID card new/old)
                if (docRule.subtypes) {
                    Object.keys(docRule).forEach(subtype => {
                        if (subtype === 'subtypes') return;
                        
                        const subRule = docRule[subtype];
                        if (subRule && subRule.fin && typeof subRule.fin.pattern === 'string') {
                            subRule.fin.pattern = new RegExp(subRule.fin.pattern);
                        }
                        if (subRule && subRule.serial && typeof subRule.serial.pattern === 'string') {
                            subRule.serial.pattern = new RegExp(subRule.serial.pattern);
                        }
                    });
                }
            });
        });
        
        return true;
    } catch (error) {
        console.error("Failed to load document rules:", error);
        // Fallback to minimal default
        DOCUMENT_RULES = {
            DEFAULT: {
                types: [{ value: "passport", labelKey: "passport" }],
                passport: {
                    fields: ["docNumberGroup", "expiryGroup"],
                    docNumberLabelKey: "passport_number",
                    docNumberPattern: null
                }
            }
        };
        return false;
    }
}

/** Seçilen ülkeye ait kuralı döndürür; yoksa DEFAULT kullanır */
function getCountryRule() {
    // Ensure rules are loaded
    if (!DOCUMENT_RULES) {
        console.warn("Document rules not loaded yet");
        return {
            types: [{ value: "passport", labelKey: "passport" }],
            passport: {
                fields: ["docNumberGroup", "expiryGroup"],
                docNumberLabelKey: "passport_number",
                docNumberPattern: null
            }
        };
    }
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
    
    // Only populate document types if citizenship is selected
    if (citizenship?.value) {
        // Set localized placeholder
        ph.textContent = t("document_type", "Document type");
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
    } else {
        // Set placeholder indicating citizenship must be selected first
        ph.textContent = t("select_citizenship_first_placeholder", t("document_type", "Document type"));
        documentType.appendChild(ph);
    }

    // Alanları sıfırla
    if (idCardType) idCardType.value = "";
    updateDocumentFields();
}

/** Prevent document type interaction if citizenship not selected */
function validateCitizenshipBeforeDocType(e) {
    if (!citizenship?.value) {
        e.preventDefault();
        e.stopPropagation();
        
        // Show error message
        setFieldError("errorDocumentType", t("error_select_citizenship_first", "Please select your nationality/country first."));
        
        // Focus citizenship field
        citizenship?.focus();
        
        // Clear error after 3 seconds
        setTimeout(() => {
            setFieldOk("errorDocumentType");
        }, 3000);
        
        return false;
    }
    // Clear any existing error
    setFieldOk("errorDocumentType");
    return true;
}

/* =========================
   AGE VALIDATION (18+)
   Uses server UTC time for accurate validation.
   Users who turn exactly 18 today are allowed to register.
========================= */
async function validateAge(errorTarget = "errorFormGlobal") {
    const val = document.getElementById("birthDate")?.value;
    if (!val) {
        setFieldOk(errorTarget);
        return true; // required check HTML5'e bırakıldı
    }
    
    try {
        // Fetch server UTC time
        const response = await fetch(`${API_BASE}/diagnostics/server-time`);
        if (!response.ok) {
            console.warn("Could not fetch server time, using client time as fallback");
            return validateAgeClientSide(val, errorTarget);
        }
        
        const data = await response.json();
        const serverDate = new Date(data.utcNow);
        
        // Parse birth date as UTC
        const birthDate = new Date(val + "T00:00:00Z");
        
        // Calculate 18th birthday
        const age18Date = new Date(Date.UTC(
            birthDate.getUTCFullYear() + 18,
            birthDate.getUTCMonth(),
            birthDate.getUTCDate()
        ));
        
        // User must have turned 18 by today (inclusive)
        if (serverDate < age18Date) {
            setFieldError(errorTarget, t("error_age_minimum", "You must be at least 18 years old to register."));
            markInput("birthDate", false);
            return false;
        }
        
        setFieldOk(errorTarget);
        markInput("birthDate", true);
        return true;
    } catch (error) {
        console.error("Age validation error:", error);
        // Fallback to client-side validation
        return validateAgeClientSide(val, errorTarget);
    }
}

/** Fallback age validation using client time */
function validateAgeClientSide(birthDateStr, errorTarget = "errorFormGlobal") {
    const birth = new Date(birthDateStr + "T00:00:00Z");
    const today = new Date();
    const todayUTC = new Date(Date.UTC(today.getUTCFullYear(), today.getUTCMonth(), today.getUTCDate()));
    
    const age18 = new Date(Date.UTC(
        birth.getUTCFullYear() + 18,
        birth.getUTCMonth(),
        birth.getUTCDate()
    ));
    
    if (todayUTC < age18) {
        setFieldError(errorTarget, t("error_age_minimum", "You must be at least 18 years old to register."));
        markInput("birthDate", false);
        return false;
    }
    
    setFieldOk(errorTarget);
    markInput("birthDate", true);
    return true;
}

/* =========================
   EXPIRY DATE VALIDATION
   Aviation rule: document must be valid for at least 6 months
   after the departure date. Falls back to today when no booking
   context is available (direct registration flow).
========================= */
function validateExpiryDate(errorTarget = "errorExpiry") {
    const expiryVal = document.getElementById("expiryDate")?.value;

    // Guard: no doc type selected
    if (!documentType?.value) {
        setFieldError(errorTarget, t("error_expiry_no_doc_type",
            "Please select a document type before entering the expiry date."));
        markInput("expiryDate", false);
        return false;
    }

    if (!expiryVal) {
        setFieldOk(errorTarget);
        return true; // required check handled separately
    }

    // Determine reference date: departure date from booking context, or today
    let referenceDate;
    try {
        const booking = JSON.parse(sessionStorage.getItem("bookingData") || "{}");
        referenceDate = booking?.departureDate
            ? new Date(booking.departureDate + "T00:00:00Z")
            : null;
    } catch {
        referenceDate = null;
    }
    if (!referenceDate || isNaN(referenceDate.getTime())) {
        const now = new Date();
        referenceDate = new Date(Date.UTC(now.getUTCFullYear(), now.getUTCMonth(), now.getUTCDate()));
    }

    // Minimum valid expiry: reference date + 6 months
    const minExpiry = new Date(Date.UTC(
        referenceDate.getUTCFullYear(),
        referenceDate.getUTCMonth() + 6,   // Date handles month overflow automatically
        referenceDate.getUTCDate()
    ));

    const expiry = new Date(expiryVal + "T00:00:00Z");

    if (expiry < minExpiry) {
        setFieldError(errorTarget, t("error_expiry_6months",
            "The document must be valid for at least 6 months after the departure date."));
        markInput("expiryDate", false);
        return false;
    }

    setFieldOk(errorTarget);
    markInput("expiryDate", true);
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
            ph.textContent = t("id_card_type", "Identity card type");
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
            // Prefer placeholder from doc_input_rules, fall back to label text
            const inputRule = getDocInputRule();
            inp.placeholder = (inputRule?.placeholder)
                ? inputRule.placeholder
                : t(typeRule.docNumberLabelKey, "Document number");
            inp.setAttribute("required", "");
            inp.disabled = false;
            inp.value = "";
            inp.classList.remove("input-ok", "input-error");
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
        setFieldOk("errorDocumentType"); // Clear any validation error
        updateDocumentTypes();
    });

    // Prevent document type interaction if citizenship not selected
    documentType?.addEventListener("mousedown", validateCitizenshipBeforeDocType);
    documentType?.addEventListener("focus", validateCitizenshipBeforeDocType);
    documentType?.addEventListener("click", validateCitizenshipBeforeDocType);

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
    // val is already the national number (prefix+subscriber).
    // Prepend the calling code so the backend compares full international numbers.
    const callingCode    = getCallingCode();
    const internationalNum = callingCode ? `${callingCode}${val.replace(/\D/g, "")}` : val;
    const digits = internationalNum.replace(/[^+0-9]/g, "");
    if (digits.length < 7) return;
    try {
        const res  = await fetch(`${API_BASE}/auth/check-phone?phone=${encodeURIComponent(internationalNum)}`);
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

    // ── Birth Date - age validation
    const birthDateInp = document.getElementById("birthDate");
    birthDateInp?.addEventListener("change", async () => {
        await validateAge("errorBirthDate");
    });
    birthDateInp?.addEventListener("blur", async () => {
        if (birthDateInp.value) {
            await validateAge("errorBirthDate");
        }
    });

    // ── Expiry Date — doc-type guard + 6-month aviation rule (real-time)
    const expiryInp = document.getElementById("expiryDate");
    expiryInp?.addEventListener("mousedown", (e) => {
        // Block picker open if no document type selected yet
        if (!documentType?.value) {
            e.preventDefault();
            setFieldError("errorExpiry", t("error_expiry_no_doc_type",
                "Please select a document type before entering the expiry date."));
            documentType?.focus();
            setTimeout(() => setFieldOk("errorExpiry"), 3500);
        }
    });
    expiryInp?.addEventListener("change", () => {
        validateExpiryDate("errorExpiry");
    });

    // ── First Name - letters only (Latin + Azerbaijani)
    const firstNameInp = document.getElementById("firstName");
    firstNameInp?.addEventListener("input", () => {
        const val = firstNameInp.value;
        // Explicit allowlist: Latin a-z A-Z, Azerbaijani special chars, spaces
        // Ə ə  Ö ö  Ü ü  Ğ ğ  Ç ç  Ş ş  İ i  ı (dotless-i)
        const allowed = /^[a-zA-ZƏəÖöÜüĞğÇçŞşİı\s]*$/;

        if (val && !allowed.test(val)) {
            firstNameInp.value = val.replace(/[^a-zA-ZƏəÖöÜüĞğÇçŞşİı\s]/g, "");
            setFieldError("errorFirstName", t("error_name_letters_only", "Only letters are allowed."));
            markInput("firstName", false);
        } else {
            setFieldOk("errorFirstName");
            if (val.trim()) markInput("firstName", true);
        }
    });

    // ── Last Name - letters only (Latin + Azerbaijani)
    const lastNameInp = document.getElementById("lastName");
    lastNameInp?.addEventListener("input", () => {
        const val = lastNameInp.value;
        const allowed = /^[a-zA-ZƏəÖöÜüĞğÇçŞşİı\s]*$/;

        if (val && !allowed.test(val)) {
            lastNameInp.value = val.replace(/[^a-zA-ZƏəÖöÜüĞğÇçŞşİı\s]/g, "");
            setFieldError("errorLastName", t("error_name_letters_only", "Only letters are allowed."));
            markInput("lastName", false);
        } else {
            setFieldOk("errorLastName");
            if (val.trim()) markInput("lastName", true);
        }
    });

    // ── Password rules + confirm password gate
    password?.addEventListener("input", () => {
        updatePasswordRules(password.value);

        const allPass = allRulesPass(password.value);

        if (allPass) {
            // All rules satisfied — unlock confirm password
            if (confirmPassword.hasAttribute("readonly")) {
                confirmPassword.removeAttribute("readonly");
                // Clear prerequisite warning only
                const errEl = document.getElementById("errorPasswordMatch");
                if (errEl?.dataset.prereq === "1") setFieldOk("errorPasswordMatch");
            }
            // Re-validate match if user already typed something
            if (confirmPassword.value) validatePasswordMatch();
        } else {
            // Rules no longer satisfied — lock and clear confirm password
            confirmPassword.setAttribute("readonly", "");
            confirmPassword.value = "";
            confirmPassword.classList.remove("input-ok", "input-error");
            setFieldOk("errorPasswordMatch");
        }
    });

    // ── Confirm password — prerequisite guard + match validation
    confirmPassword?.addEventListener("focus", () => {
        // If password rules are not yet met, show prerequisite warning
        if (!allRulesPass(password.value)) {
            const errEl = document.getElementById("errorPasswordMatch");
            const msg = t("error_confirm_password_prerequisite",
                "Please complete your first password before continuing.");
            setFieldError("errorPasswordMatch", msg);
            // Tag so we can clear it selectively when password becomes valid
            if (errEl) errEl.dataset.prereq = "1";
            // Defer focus redirect 3s so the user can read the message first
            setTimeout(() => password?.focus(), 3000);
        }
    });
    confirmPassword?.addEventListener("input", () => {
        // Strip the prereq tag once the user is legitimately typing
        const errEl = document.getElementById("errorPasswordMatch");
        if (errEl) delete errEl.dataset.prereq;
        validatePasswordMatch();
    });
    confirmPassword?.addEventListener("blur", validatePasswordMatch);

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
        // Guard: country code must be selected
        if (!phoneCountryCode?.value) {
            phoneInp.value = "";
            setFieldError("errorPhone", t("error_select_phone_code_first",
                "Please select a country calling code first."));
            phoneCountryCode?.focus();
            return;
        }

        // Guard: prefix must be selected when required
        const rule = getPhoneRule();
        if (rule.prefixRequired && !phonePrefix?.value) {
            phoneInp.value = "";
            setFieldError("errorPhonePrefix", t("error_phone_prefix_required",
                "Please select a phone prefix."));
            phonePrefix?.focus();
            return;
        }

        // Strip non-digits, apply format mask (subscriber-only when prefix is separate)
        formatPhoneNumber(phoneInp);

        const val = phoneInp.value.trim();
        if (!val) { setFieldOk("errorPhone"); markInput("phone", false); return; }

        // Validate subscriber length (and full-number prefix when no selector)
        const errorKey = validatePhoneValue(val);
        if (errorKey) {
            setFieldError("errorPhone", t(errorKey, t("error_phone_format",
                "Please enter a valid phone number.")));
            markInput("phone", false);
            return;
        }

        setFieldOk("errorPhone");
        markInput("phone", true);
        checkPhone(buildFullPhoneNumber());
    });
    phoneInp?.addEventListener("blur", () => {
        const val = phoneInp?.value.trim();
        if (!val) return;
        const errorKey = validatePhoneValue(val);
        if (errorKey) {
            setFieldError("errorPhone", t(errorKey, t("error_phone_format",
                "Please enter a valid phone number.")));
            markInput("phone", false);
        } else {
            checkPhone(buildFullPhoneNumber());
        }
    });

    // ── Document fields (FIN, Serial) — duplicate-check on keystroke
    const docTriggers = ["finCode","serialNumber"];
    docTriggers.forEach(id => {
        const el = document.getElementById(id);
        el?.addEventListener("input",  () => { if (el.value.trim().length >= 4) checkDocument(buildDocNumber()); });
        el?.addEventListener("blur",   () => { if (el.value.trim()) checkDocument(buildDocNumber()); });
    });

    // ── Document Number — sanitize, auto-uppercase, progressive validation
    // Reads rules from doc_input_rules.json dynamically.
    // AZ FIN/serial inputs are separate and unaffected.
    const docNumInp = document.getElementById("documentNumber");
    docNumInp?.addEventListener("input", () => {
        const rule = getDocInputRule();

        if (!rule) {
            // No rule (AZ id_card handled by FIN/serial, or config not loaded)
            if (docNumInp.value.trim().length >= 4) checkDocument(buildDocNumber());
            return;
        }

        const cursor = docNumInp.selectionStart;
        let val = docNumInp.value;

        // 1. Auto-uppercase before filtering so keepPattern matches correctly
        if (rule.autoUppercase) val = val.toUpperCase();

        // 2. Whitelist filter: keep only characters that match keepPattern
        const keepRegex = new RegExp(rule.keepPattern);
        const filtered  = val.split("").filter(ch => keepRegex.test(ch)).join("");

        // 3. Cap at maxLength
        const capped = filtered.slice(0, rule.maxLength);

        // 4. Progressive prefix validation — if the current value is not a valid
        //    prefix of the final format, strip back to the last valid state.
        //    prefixPattern covers all valid partial inputs, e.g. ^P[0-9]{0,8}$
        let safe = capped;
        if (rule.prefixPattern && safe.length > 0) {
            const prefixRe = new RegExp(rule.prefixPattern);
            if (!prefixRe.test(safe)) {
                // Walk back one char at a time until we find a valid prefix
                // (handles paste of multi-char invalid sequences)
                while (safe.length > 0 && !prefixRe.test(safe)) {
                    safe = safe.slice(0, -1);
                }
            }
        }

        if (docNumInp.value !== safe) {
            docNumInp.value = safe;
            const newPos = Math.min(cursor, safe.length);
            docNumInp.setSelectionRange(newPos, newPos);
        }

        if (!safe) {
            setFieldOk("errorDocNum");
            markInput("documentNumber", false);
            return;
        }

        // 5. Show feedback — only mark complete when full length reached
        if (safe.length < rule.minLength) {
            // Still typing — clear error silently so user can keep going
            setFieldOk("errorDocNum");
            markInput("documentNumber", false);
            return;
        }

        // Full length reached — run exactPattern check immediately
        if (rule.exactPattern && !new RegExp(rule.exactPattern).test(safe)) {
            const errKey = rule.errorExactKey ?? "error_docnum_format";
            setFieldError("errorDocNum", t(errKey, "Invalid document number format."));
            markInput("documentNumber", false);
            return;
        }

        setFieldOk("errorDocNum");
        markInput("documentNumber", true);
        checkDocument(buildDocNumber());
    });

    docNumInp?.addEventListener("blur", () => {
        const val = docNumInp.value.trim();
        if (!val) return;
        const rule = getDocInputRule();
        if (rule && val.length < rule.minLength) {
            setFieldError("errorDocNum", t("error_docnum_too_short", "Document number is too short."));
            markInput("documentNumber", false);
            return;
        }
        if (rule && val.length > rule.maxLength) {
            setFieldError("errorDocNum", t("error_docnum_too_long", "Document number is too long."));
            markInput("documentNumber", false);
            return;
        }
        // exactPattern check (e.g. AZ passport must match ^P[0-9]{8}$)
        if (rule?.exactPattern && !new RegExp(rule.exactPattern).test(val)) {
            const errKey = rule.errorExactKey ?? "error_docnum_format";
            setFieldError("errorDocNum", t(errKey, "Invalid document number format."));
            markInput("documentNumber", false);
            return;
        }
        setFieldOk("errorDocNum");
        markInput("documentNumber", true);
        checkDocument(buildDocNumber());
    });

    // ── FIN Code — A-Z and 0-9 only, auto-uppercase, max 7 chars
    // Azerbaijani letters (Ə, Ö, Ş, etc.) and symbols are stripped immediately.
    const finInp = document.getElementById("finCode");
    finInp?.addEventListener("input", () => {
        const cursor = finInp.selectionStart;
        const cleaned = finInp.value
            .toUpperCase()                   // uppercase first
            .replace(/[^A-Z0-9]/g, "")       // strip anything not A-Z or 0-9
            .slice(0, 7);                    // max 7 characters

        if (finInp.value !== cleaned) {
            finInp.value = cleaned;
            const newPos = Math.min(cursor, cleaned.length);
            finInp.setSelectionRange(newPos, newPos);
        }

        if (!cleaned) {
            setFieldOk("errorFin");
            return;
        }

        // Only validate once all 7 chars are typed
        if (cleaned.length < 7) {
            setFieldOk("errorFin");
            markInput("finCode", false);
            return;
        }

        const rule    = getCountryRule();
        const subRule = rule["id_card"]?.[idCardType?.value];
        if (subRule?.fin) {
            // Check composition first: must have at least one letter AND one digit
            const hasLetter = /[A-Z]/.test(cleaned);
            const hasDigit  = /[0-9]/.test(cleaned);
            if (!hasLetter || !hasDigit) {
                const errKey = subRule.fin.mixedErrorKey ?? "error_fin_mixed_required";
                setFieldError("errorFin", t(errKey, "FIN code must contain both letters and numbers."));
                markInput("finCode", false);
            } else if (!subRule.fin.pattern.test(cleaned)) {
                setFieldError("errorFin", t(subRule.fin.errorKey, "FIN must be exactly 7 uppercase letters/numbers."));
                markInput("finCode", false);
            } else {
                setFieldOk("errorFin");
                markInput("finCode", true);
            }
        }
    });

    // ── Serial Number — first 2 chars letters (uppercased), next 7 chars digits
    // Format: AA1234567
    const serialInp = document.getElementById("serialNumber");
    serialInp?.addEventListener("input", () => {
        const cursor = serialInp.selectionStart;
        const raw    = serialInp.value.toUpperCase();

        // Build cleaned value: positions 0-1 → letters only, positions 2-8 → digits only
        let cleaned = "";
        let letterCount = 0;
        let digitCount  = 0;

        for (const ch of raw) {
            if (cleaned.length >= 9) break;
            if (cleaned.length < 2) {
                // First two positions: English letters only
                if (/[A-Z]/.test(ch)) { cleaned += ch; letterCount++; }
                // Skip non-letters silently (including Azerbaijani chars, digits, symbols)
            } else {
                // Positions 2-8: digits only
                if (/[0-9]/.test(ch)) { cleaned += ch; digitCount++; }
            }
        }

        if (serialInp.value !== cleaned) {
            serialInp.value = cleaned;
            const newPos = Math.min(cursor, cleaned.length);
            serialInp.setSelectionRange(newPos, newPos);
        }

        if (!cleaned) {
            setFieldOk("errorSerial");
            return;
        }

        const rule    = getCountryRule();
        const subRule = rule["id_card"]?.[idCardType?.value];
        if (subRule?.serial && !subRule.serial.pattern.test(cleaned)) {
            setFieldError("errorSerial", t("error_serial_format", "Format: AA1234567 (2 letters + 7 digits)."));
            markInput("serialNumber", false);
        } else if (subRule?.serial) {
            setFieldOk("errorSerial");
            markInput("serialNumber", true);
        }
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
   PHONE VALIDATION — config-driven
   Reads from phone_validation.json.
   Country calling code is a SEPARATE field — never included here.
   When prefixRequired=true the prefix selector (#phonePrefix) is shown;
   the phone input (#phone) then accepts ONLY the subscriber digits.
========================= */

/** Return the validation rule for the currently selected phone country. */
function getPhoneRule() {
    if (!PHONE_VALIDATION) return { minLength: 5, maxLength: 15, format: null, prefixes: null, prefixRequired: false };
    const code = phoneCountryCode?.value?.toUpperCase() || "DEFAULT";
    return PHONE_VALIDATION[code] ?? PHONE_VALIDATION.DEFAULT;
}

/**
 * Populate and show/hide the prefix selector based on the country rule.
 * Called whenever phoneCountryCode changes.
 */
function updatePrefixSelector() {
    const rule = getPhoneRule();

    if (rule.prefixRequired && rule.prefixes?.length) {
        // Build prefix options
        if (phonePrefix) {
            phonePrefix.innerHTML = "";
            const ph = document.createElement("option");
            ph.value = ""; ph.disabled = true; ph.selected = true;
            ph.setAttribute("data-lang", "phone_prefix");
            ph.textContent = t("phone_prefix", "Phone prefix");
            phonePrefix.appendChild(ph);

            rule.prefixes.forEach(p => {
                const opt = document.createElement("option");
                opt.value = p;
                opt.textContent = p;
                phonePrefix.appendChild(opt);
            });
        }
        if (phonePrefixGroup) phonePrefixGroup.style.display = "";
    } else {
        // Hide and reset prefix selector
        if (phonePrefix)      phonePrefix.innerHTML = "";
        if (phonePrefixGroup) phonePrefixGroup.style.display = "none";
    }
}

/**
 * Apply the subscriber-number format mask to the phone input while typing.
 * When prefixRequired=true  → masks against subscriberFormat / subscriberLength.
 * When prefixRequired=false → masks against the full national format.
 * Only digits pass through; letters and symbols are stripped automatically.
 * Separators are emitted only when a following digit exists (no trailing chars).
 */
function formatPhoneNumber(input) {
    const rule = getPhoneRule();

    // Decide which format and max-length to use
    const useSubscriber = rule.prefixRequired && rule.subscriberLength;
    const fmt    = useSubscriber ? rule.subscriberFormat : rule.format;
    const maxLen = useSubscriber ? rule.subscriberLength : (rule.maxLength ?? 15);

    const digits = input.value.replace(/\D/g, "").slice(0, maxLen);
    if (!digits) { input.value = ""; return; }

    if (!fmt) { input.value = digits; return; }

    let result = "", digitIndex = 0;
    for (let i = 0; i < fmt.length && digitIndex < digits.length; i++) {
        const ch = fmt[i];
        if (ch === "X") {
            result += digits[digitIndex++];
        } else {
            if (digitIndex < digits.length) result += ch;
        }
    }
    input.value = result;
}

/**
 * Validate the phone input value.
 * When prefixRequired=true  → validates subscriber digits only (prefix checked separately).
 * When prefixRequired=false → validates full national number including length + optional prefix.
 * Returns a localization error key string, or null when valid.
 */
function validatePhoneValue(value) {
    const rule   = getPhoneRule();
    const digits = value.replace(/\D/g, "");

    if (rule.prefixRequired) {
        // Subscriber-only validation
        const expected = rule.subscriberLength ?? (rule.maxLength - (rule.prefixLength ?? 0));
        if (digits.length < expected) return "error_phone_too_short";
        if (digits.length > expected) return "error_phone_too_long";
    } else {
        // Full national number validation
        if (digits.length < (rule.minLength ?? 1))  return "error_phone_too_short";
        if (digits.length > (rule.maxLength ?? 15)) return "error_phone_too_long";

        // Prefix embedded in national number (no separate selector)
        if (rule.prefixes?.length && rule.prefixLength) {
            const typed = digits.slice(0, rule.prefixLength);
            if (digits.length >= rule.prefixLength && !rule.prefixes.includes(typed)) {
                return rule.errorPrefixKey ?? "error_phone_invalid_prefix";
            }
        }
    }

    return null;
}

/** Update the phone input placeholder and maxlength based on current country + prefix state. */
function updatePhonePlaceholder() {
    const phoneInput = document.getElementById("phone");
    if (!phoneInput) return;

    const rule = getPhoneRule();
    const useSubscriber = rule.prefixRequired && rule.subscriberLength;

    if (rule.placeholder) {
        phoneInput.placeholder = rule.placeholder;
    } else {
        const fmt = useSubscriber ? rule.subscriberFormat : rule.format;
        phoneInput.placeholder = fmt ? fmt.replace(/X/g, "0") : t("phone", "Phone number");
    }

    const fmt    = useSubscriber ? rule.subscriberFormat : rule.format;
    const maxLen = useSubscriber ? rule.subscriberLength : (rule.maxLength ?? 15);
    phoneInput.setAttribute("maxlength", fmt ? String(fmt.length) : String(maxLen));
}

/** Guard: show error and refocus country code if phone country not yet selected. */
function validatePhoneCountryCodeBeforeInput(e) {
    if (!phoneCountryCode?.value) {
        e.preventDefault();
        e.stopPropagation();
        setFieldError("errorPhone", t("error_select_phone_code_first",
            "Please select a country calling code first."));
        phoneCountryCode?.focus();
        setTimeout(() => setFieldOk("errorPhone"), 3000);
        return false;
    }
    setFieldOk("errorPhone");
    return true;
}

/* =========================
   PHONE LOGIC INIT
========================= */
function initPhoneLogic() {
    const phoneInput = document.getElementById("phone");

    // ── Country code changes → reset prefix + subscriber input, update UI ──
    phoneCountryCode?.addEventListener("change", () => {
        // Reset subscriber input
        if (phoneInput) { phoneInput.value = ""; }
        // Reset prefix selector
        if (phonePrefix) { phonePrefix.value = ""; }
        setFieldOk("errorPhoneCountryCode");
        setFieldOk("errorPhonePrefix");
        setFieldOk("errorPhone");
        markInput("phone", false);

        // Show/hide prefix selector and update placeholder
        updatePrefixSelector();
        updatePhonePlaceholder();
    });

    // ── Prefix changes → clear subscriber, update placeholder ──────────────
    phonePrefix?.addEventListener("change", () => {
        if (phoneInput) { phoneInput.value = ""; }
        setFieldOk("errorPhonePrefix");
        setFieldOk("errorPhone");
        markInput("phone", false);
        updatePhonePlaceholder();
        phoneInput?.focus();
    });

    // ── Guard: phone input requires country code selected ───────────────────
    phoneInput?.addEventListener("focus",     validatePhoneCountryCodeBeforeInput);
    phoneInput?.addEventListener("mousedown", validatePhoneCountryCodeBeforeInput);
    phoneInput?.addEventListener("click",     validatePhoneCountryCodeBeforeInput);
    phoneInput?.addEventListener("keydown", (e) => {
        if (!phoneCountryCode?.value) {
            e.preventDefault();
            setFieldError("errorPhone", t("error_select_phone_code_first",
                "Please select a country calling code first."));
            phoneCountryCode?.focus();
            return;
        }
        // When prefix is required, also guard against missing prefix
        const rule = getPhoneRule();
        if (rule.prefixRequired && !phonePrefix?.value) {
            e.preventDefault();
            setFieldError("errorPhonePrefix", t("error_phone_prefix_required",
                "Please select a phone prefix."));
            phonePrefix?.focus();
        }
    });

    // Set initial placeholder
    if (phoneInput) phoneInput.placeholder = t("phone", "Phone number");
}

/**
 * Return the international calling code (e.g. "+994") for the currently
 * selected phone country code ISO value (e.g. "AZ").
 * Falls back to empty string when PHONE_CODES is not yet loaded.
 */
function getCallingCode() {
    if (!PHONE_CODES || !phoneCountryCode?.value) return "";
    const entry = PHONE_CODES.find(c => c.code === phoneCountryCode.value.toUpperCase());
    return entry?.phone_code ?? "";
}

/**
 * Build the full national phone number string to send to the backend.
 * When prefix is separate: prefix digits + subscriber digits (no separators).
 * When no prefix selector: subscriber digits only (no separators).
 */
function buildFullPhoneNumber() {
    const rule       = getPhoneRule();
    const subscriber = document.getElementById("phone")?.value.replace(/\D/g, "") || "";
    if (rule.prefixRequired && phonePrefix?.value) {
        return phonePrefix.value + subscriber;
    }
    return subscriber;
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
async function runFullValidation() {
    let ok = true;

    // ── Age check (18+) - now async with server time
    if (!(await validateAge())) return false;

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
                    } else {
                        const hasLetter = /[A-Z]/.test(fin);
                        const hasDigit  = /[0-9]/.test(fin);
                        if (!hasLetter || !hasDigit) {
                            const mixedKey = subRule.fin.mixedErrorKey ?? "error_fin_mixed_required";
                            setFieldError("errorFin", t(mixedKey, "FIN code must contain both letters and numbers.")); ok = false;
                        } else if (!subRule.fin.pattern.test(fin)) {
                            setFieldError("errorFin", t("error_fin_format","FIN must be exactly 7 uppercase letters/numbers.")); ok = false;
                        }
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
            } else {
                const docVal = document.getElementById("documentNumber").value.trim();
                // document_rules.json pattern check (existing)
                if (typeRule.docNumberPattern && !typeRule.docNumberPattern.test(docVal)) {
                    setFieldError("errorDocNum", t("error_docnum_format","Invalid document number format.")); ok = false;
                }
                // doc_input_rules.json exactPattern check (e.g. AZ passport ^P[0-9]{8}$)
                const inputRule = getDocInputRule();
                if (inputRule?.exactPattern && !new RegExp(inputRule.exactPattern).test(docVal)) {
                    const errKey = inputRule.errorExactKey ?? "error_docnum_format";
                    setFieldError("errorDocNum", t(errKey, "Invalid document number format.")); ok = false;
                }
            }
        }

        // ── Expiry date: 6-month aviation rule
        const expiryVal = document.getElementById("expiryDate")?.value;
        if (!expiryVal) {
            setFieldError("errorExpiry", t("error_expiry_required", "Expiry date is required."));
            ok = false;
        } else if (!validateExpiryDate("errorExpiry")) {
            ok = false;
        }
    }

    // Phone country code check
    if (!phoneCountryCode?.value) {
        setFieldError("errorPhoneCountryCode", t("error_select_phone_code_first",
            "Please select a phone country code first."));
        ok = false;
    } else {
        const rule = getPhoneRule();

        // Prefix required but not selected
        if (rule.prefixRequired && !phonePrefix?.value) {
            setFieldError("errorPhonePrefix", t("error_phone_prefix_required",
                "Please select a phone prefix."));
            ok = false;
        }

        // Subscriber number validation
        const phoneVal = document.getElementById("phone")?.value.trim() || "";
        if (!phoneVal) {
            setFieldError("errorPhone", t("fill_all_fields", "Please fill all fields."));
            ok = false;
        } else {
            const phoneErrKey = validatePhoneValue(phoneVal);
            if (phoneErrKey) {
                setFieldError("errorPhone", t(phoneErrKey, t("error_phone_format",
                    "Please enter a valid phone number.")));
                markInput("phone", false);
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
   EMAIL SENT WAITING CARD
   Shown inline on register.html after successful registration.
   No navigation — user stays on the same page.
========================= */
function showEmailSentCard(email) {
    // Hide the registration form, keep .register-card visible
    const registerForm = document.getElementById("registerForm");
    if (registerForm) registerForm.style.display = "none";

    const card = document.getElementById("emailSentCard");
    if (!card) return;
    card.style.display = "flex";

    // Show the email address
    const emailEl = document.getElementById("emailSentDisplay");
    if (emailEl) emailEl.textContent = email || "";

    // Resend button
    const resendBtn = document.getElementById("resendVerifyBtn");
    const resendMsg = document.getElementById("resendVerifyMsg");
    if (resendBtn) {
        resendBtn.addEventListener("click", async () => {
            if (!email) return;
            const origText = resendBtn.textContent;
            resendBtn.disabled = true;
            resendBtn.textContent = "…";
            try {
                const res = await fetch(`${API_BASE}/auth/resend-verification`, {
                    method:  "POST",
                    headers: { "Content-Type": "application/json" },
                    body:    JSON.stringify({ email })
                });
                if (res.ok) {
                    if (resendMsg) {
                        resendMsg.textContent = t("verify_email_resent", "✓ Email Sent!");
                        resendMsg.style.color = "#22a36a";
                        setTimeout(() => { resendMsg.textContent = ""; }, 3500);
                    }
                    setTimeout(() => {
                        resendBtn.textContent = origText;
                        resendBtn.disabled = false;
                    }, 3500);
                } else {
                    resendBtn.textContent = origText;
                    resendBtn.disabled = false;
                }
            } catch {
                resendBtn.textContent = origText;
                resendBtn.disabled = false;
            }
        });
    }
}

/* =========================
   POST-VERIFICATION CARD
   Shown when user returns to register.html?verified=1
   after clicking the email verification link.
========================= */
function showPostVerificationCard() {
    const ctx = (() => {
        try { return JSON.parse(localStorage.getItem("registrationContext") || "null"); }
        catch { return null; }
    })();

    // Keep .register-card visible — it is the parent container of #postVerificationCard.
    // Only hide the registration form, the email-sent waiting card, and the switch-text link
    // so the layout remains intact and the success card has real dimensions.
    const registerForm   = document.getElementById("registerForm");
    const emailSentCard  = document.getElementById("emailSentCard");
    const switchText     = document.querySelector(".register-card .switch-text");
    if (registerForm)  registerForm.style.display  = "none";
    if (emailSentCard) emailSentCard.style.display  = "none";
    if (switchText)    switchText.style.display     = "none";

    // Play register_1.mp4 on the left side as welcome/success video
    if (video) {
        video.src = "../../assets/videos/hostess/register_1.mp4";
        video.muted = true;
        video.playsInline = true;
        video.play().catch(() => {});
        video.onended = () => { video.pause(); video.currentTime = video.duration; };
    }

    const card = document.getElementById("postVerificationCard");
    if (!card) return;
    card.style.display = "flex";

    // If context was lost (different browser / cleared storage),
    // show a minimal success card with Sign In button but no participant code.
    if (!ctx) {
        const codeEl = document.getElementById("postVerifCode");
        if (codeEl) {
            codeEl.textContent = "—";
            codeEl.style.fontSize = "14px";
            codeEl.style.color = "#666";
        }
        // Hide copy button since we have no code
        const copyBtn = document.getElementById("postVerifCopyBtn");
        if (copyBtn) copyBtn.style.display = "none";

        // Show Sign In button
        const actionBtn = document.getElementById("postVerifActionBtn");
        if (actionBtn) {
            actionBtn.setAttribute("data-lang", "sign_in");
            actionBtn.textContent = t("sign_in", "Sign In");
            actionBtn.addEventListener("click", () => {
                window.location.href =
                    "http://127.0.0.1:5500/Eiphorus_Airlines_Frontend/pages/auth/back_to_sign_in.html";
            });
        }
        return;
    }

    // Populate participant code
    const codeEl = document.getElementById("postVerifCode");
    if (codeEl) codeEl.textContent = ctx.participantNumber || "";

    // Copy button
    const copyBtn = document.getElementById("postVerifCopyBtn");
    copyBtn?.addEventListener("click", () => {
        navigator.clipboard.writeText(ctx.participantNumber || "").then(() => {
            copyBtn.textContent = `✓ ${t("copied", "Copied!")}`;
            setTimeout(() => {
                copyBtn.textContent = `📋 ${t("copy_code", "Copy Code")}`;
            }, 2000);
        });
    });

    // Context-aware action button
    const actionBtn = document.getElementById("postVerifActionBtn");
    if (actionBtn) {
        if (ctx.fromSelectFlight) {
            actionBtn.setAttribute("data-lang", "register_continue_booking");
            actionBtn.textContent = t("register_continue_booking", "Continue Flight Reservation");
            actionBtn.addEventListener("click", () => {
                // Restore booking from pending if still present
                const pending = localStorage.getItem("pendingBooking");
                if (pending) {
                    localStorage.setItem("selectedBooking", pending);
                    localStorage.removeItem("pendingBooking");
                }

                // ── Seat selection guard ──────────────────────────────
                // Validate that booking data exists and has the required
                // fields before navigating. If corrupted/missing, send
                // the user back to flight search with a warning.
                const selectedBooking = (() => {
                    try { return JSON.parse(localStorage.getItem("selectedBooking") || "null"); }
                    catch { return null; }
                })();

                const hasRequiredData = selectedBooking &&
                    selectedBooking.flightId &&
                    selectedBooking.flightNumber &&
                    selectedBooking.departureAirport &&
                    selectedBooking.arrivalAirport;

                if (!hasRequiredData) {
                    // Booking state lost — redirect to flight search
                    localStorage.removeItem("registrationContext");
                    localStorage.removeItem("verificationContext");
                    const bookingData = sessionStorage.getItem("bookingData");
                    playVideo("../../assets/videos/hostess/register_2.mp4", () => {
                        window.location.href = bookingData
                            ? "http://127.0.0.1:5500/Eiphorus_Airlines_Frontend/pages/flight_booking/flight_booking.html"
                            : "http://127.0.0.1:5500/Eiphorus_Airlines_Frontend/pages/home/home.html";
                    });
                    return;
                }

                localStorage.removeItem("registrationContext");
                localStorage.removeItem("verificationContext");
                playVideo("../../assets/videos/hostess/register_2.mp4", () => {
                    window.location.href = ctx.returnUrl ||
                        "http://127.0.0.1:5500/Eiphorus_Airlines_Frontend/pages/services/seat_selection.html";
                });
            });
        } else {
            actionBtn.setAttribute("data-lang", "sign_in");
            actionBtn.textContent = t("sign_in", "Sign In");
            actionBtn.addEventListener("click", () => {
                localStorage.removeItem("registrationContext");
                localStorage.removeItem("verificationContext");
                playVideo("../../assets/videos/hostess/register_2.mp4",
                    () => {
                        window.location.href =
                            "http://127.0.0.1:5500/Eiphorus_Airlines_Frontend/pages/auth/back_to_sign_in.html";
                    });
            });
        }
    }
}

/* =========================
   FORM SUBMIT
========================= */
function initFormSubmit() {
    if (!form) return;

    form.addEventListener("submit", async e => {
        e.preventDefault();

        if (!(await runFullValidation())) return;

        const submitBtn = form.querySelector("button[type=submit]");
        const origText  = submitBtn.textContent;
        submitBtn.disabled    = true;
        submitBtn.textContent = "…";

        const docTypeVal    = documentType?.value || "";
        const idSubVal      = idCardType?.value   || "";
        const hasSubtypes   = getCountryRule()[docTypeVal]?.subtypes != null;
        const backendDocType = docTypeVal === "passport" ? "Passport"
                             : hasSubtypes               ? "IdCard"
                             : "Passport";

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
                countryCode:     phoneCountryCode.value,
                callingCode:     getCallingCode(),
                phone:           buildFullPhoneNumber(),
                email:           document.getElementById("email").value.trim(),
                password:        password.value,
                confirmPassword: confirmPassword.value,
                language:        localStorage.getItem("lang") || "en"
            };

            // ── Check if user came from Select Flight flow ────────────────
            const params = new URLSearchParams(window.location.search);
            const returnUrl = params.get("returnUrl");
            const fromSelectFlight = !!returnUrl || !!localStorage.getItem("pendingBooking");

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

            // ── Save registration context for post-verification flow ────────
            // Always store participantNumber so the success card can display it
            // after the user clicks the verification link and returns to register.html.
            const registrationContext = {
                fromSelectFlight: !!fromSelectFlight,
                participantNumber: data.participantNumber,
                fullName: `${payload.firstName} ${payload.lastName}`,
                email: payload.email,
                lang: localStorage.getItem("lang") || "az",
                returnUrl: fromSelectFlight
                    ? "http://127.0.0.1:5500/Eiphorus_Airlines_Frontend/pages/services/seat_selection.html"
                    : null
            };
            localStorage.setItem("registrationContext", JSON.stringify(registrationContext));

            // Keep verificationContext for backward compat with confirm_email.js auto-login
            if (fromSelectFlight) {
                localStorage.setItem("verificationContext", JSON.stringify({
                    fromSelectFlight: true,
                    returnUrl: returnUrl || "../services/seat_selection.html",
                    email: payload.email
                }));
            }

            // Navigate to verify_email waiting page in the same tab.
            // registrationContext is already saved in localStorage above,
            // so it survives the navigation and is available when the user
            // returns to register.html?verified=1 after clicking the email link.
            window.location.href =
                `http://127.0.0.1:5500/Eiphorus_Airlines_Frontend/pages/auth/verify_email.html?email=${encodeURIComponent(payload.email)}`;

        } catch {
            setFieldError("errorFormGlobal", t("network_error","Network error. Please check your connection."));
        } finally {
            submitBtn.disabled    = false;
            submitBtn.textContent = origText;
        }
    });
}
