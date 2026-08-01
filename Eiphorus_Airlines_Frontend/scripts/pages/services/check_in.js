/* =========================
   ONLINE CHECK-IN PAGE
   ─────────────────────────────────────────────────────────────────────
   Flow:
     1. Read ?ref= from URL query string.
     2. No ref → show error panel.
     3. Fill the Booking Reference field (read-only) with the ref value.
     4. Validate eligibility via GET /api/bookings/{ref}.
     5. Show main panel (booking ref + policy + acceptance checkbox).
     6. Submit button is always enabled; clicking without ticking the checkbox
        shows an inline validation message (no browser alert, no disabled state).
     7. On confirmed submit → POST /api/bookings/{ref}/checkin.
     8. Show the success modal overlay (blurred background).

   The page does NOT re-display reservation details.
   Single source of truth: backend API only.
========================= */

/* =========================
   BACK BUTTON
========================= */
const backButton = document.getElementById("backButton");
if (backButton) {
    backButton.addEventListener("click", e => {
        e.preventDefault();
        history.back();
    });
}

/* =========================
   PANELS
========================= */
const errorPanel = document.getElementById("errorPanel");
const mainPanel  = document.getElementById("mainPanel");

function showMainOrError(which) {
    [errorPanel, mainPanel].forEach(p => {
        if (!p) return;
        p.classList.toggle("hidden", p.id !== which);
    });
}

/* =========================
   ERROR DISPLAY (eligibility / load failures)
========================= */
function showError(msgKey) {
    const t  = window.translations || {};
    const el = document.getElementById("errorMessage");
    if (el) el.textContent = t[msgKey] || msgKey;
    const link = document.querySelector("#errorPanel .ci-back-link");
    if (link) link.textContent = t.check_in_back_to_bookings || "Back to My Reservations";
    showMainOrError("errorPanel");
}

/* =========================
   SUCCESS MODAL
========================= */
function showSuccessModal() {
    const overlay = document.getElementById("ciSuccessOverlay");
    if (!overlay) return;
    syncModalText();
    overlay.classList.remove("hidden");
    document.body.style.overflow = "hidden";  // prevent background scroll
}

/** Keep modal text in sync with current language. */
function syncModalText() {
    const t = window.translations || {};
    const titleEl    = document.getElementById("ciSuccessTitle");
    const msgEl      = document.getElementById("ciSuccessMsg");
    const btnBooks   = document.getElementById("ciSuccessBtnBookings");
    const btnHome    = document.getElementById("ciSuccessBtnHome");
    if (titleEl)  titleEl.textContent  = t.check_in_success_title    || "Check-In Confirmed";
    if (msgEl)    msgEl.textContent    = t.check_in_success_message   || "Check-in completed successfully.";
    if (btnBooks) btnBooks.textContent = t.check_in_back_to_bookings  || "Back to My Reservations";
    if (btnHome)  btnHome.textContent  = t.check_in_success_home      || "Return to Home";
}

/* =========================
   SUBMIT BUTTON LABEL SYNC
========================= */
function syncSubmitLabel() {
    const t   = window.translations || {};
    const btn = document.getElementById("ciSubmitBtn");
    if (btn && !btn._processing) btn.textContent = t.check_in_submit || "Confirm Check-In";
}

/* =========================
   INLINE ACCEPT ERROR SYNC
========================= */
function syncAcceptError() {
    const t  = window.translations || {};
    const el = document.getElementById("ciAcceptError");
    if (el) el.textContent = t.check_in_accept_required || "You must accept the check-in terms first.";
}

/* =========================
   LANGUAGE CHANGE
========================= */
document.addEventListener("languageChanged", () => {
    syncSubmitLabel();
    syncModalText();
    syncAcceptError();
    const link = document.querySelector("#errorPanel .ci-back-link");
    if (link) {
        const t = window.translations || {};
        link.textContent = t.check_in_back_to_bookings || "Back to My Reservations";
    }
});

/* =========================
   MAIN INIT
========================= */
async function init() {
    // ── 1. Read booking reference from URL ───────────────────────────
    const params = new URLSearchParams(window.location.search);
    const ref    = decodeURIComponent(params.get("ref") || "").trim();

    if (!ref) {
        showError("check_in_no_ref");
        return;
    }

    // ── 2. Fill Booking Reference field (read-only) ──────────────────
    const refInput = document.getElementById("bookingRef");
    if (refInput) {
        refInput.value    = ref;
        refInput.readOnly = true;
    }

    // ── 3. Validate eligibility via backend ──────────────────────────
    let booking = null;
    try {
        if (!window.BookingsAPI) throw new Error("BookingsAPI not loaded");
        booking = await BookingsAPI.getByReference(ref);
    } catch (e) {
        console.error("[CheckIn] Failed to fetch booking:", e);
    }

    if (!booking) {
        showError("check_in_load_error");
        return;
    }

    const status = (booking.status || "").toLowerCase().replace(/[-_\s]/g, "");

    if (status === "checkedin") {
        showError("check_in_already_done");
        return;
    }
    if (status === "cancelled") {
        showError("check_in_not_eligible");
        return;
    }
    if (status !== "confirmed" && status !== "pending") {
        showError("check_in_not_eligible");
        return;
    }

    // ── 4. Show main panel ───────────────────────────────────────────
    showMainOrError("mainPanel");
    syncSubmitLabel();
    syncAcceptError();

    // ── 5. Wire submit button — validate checkbox on click ───────────
    const checkbox  = document.getElementById("ciAcceptCheckbox");
    const submitBtn = document.getElementById("ciSubmitBtn");
    const acceptErr = document.getElementById("ciAcceptError");
    const submitErr = document.getElementById("ciSubmitError");

    // Hide accept error whenever checkbox becomes checked
    if (checkbox && acceptErr) {
        checkbox.addEventListener("change", () => {
            if (checkbox.checked) acceptErr.classList.add("hidden");
        });
    }

    if (submitBtn) {
        submitBtn.addEventListener("click", async () => {
            const t = window.translations || {};

            // ── Checkbox validation ───────────────────────────────────
            if (!checkbox?.checked) {
                if (acceptErr) {
                    syncAcceptError();          // ensure text is current language
                    acceptErr.classList.remove("hidden");
                }
                return;
            }

            if (acceptErr)  acceptErr.classList.add("hidden");
            if (submitErr)  submitErr.classList.add("hidden");

            submitBtn.disabled    = true;
            submitBtn._processing = true;
            submitBtn.textContent = t.check_in_submitting || "Processing…";

            // ── Call backend ──────────────────────────────────────────
            try {
                const result = await BookingsAPI.checkIn(ref);

                if (result?.ok === false) {
                    submitBtn._processing = false;
                    submitBtn.disabled    = false;
                    syncSubmitLabel();
                    if (submitErr) {
                        submitErr.textContent = result.error
                            || t.check_in_load_error
                            || "Check-in failed. Please try again.";
                        submitErr.classList.remove("hidden");
                    }
                    return;
                }

                // ── Success: show modal overlay ───────────────────────
                showSuccessModal();

            } catch (err) {
                console.error("[CheckIn] Submit error:", err);
                submitBtn._processing = false;
                submitBtn.disabled    = false;
                syncSubmitLabel();
                if (submitErr) {
                    const t2 = window.translations || {};
                    submitErr.textContent = t2.check_in_load_error || "Check-in failed. Please try again.";
                    submitErr.classList.remove("hidden");
                }
            }
        });
    }
}

/* =========================
   BOOT — defer so language.js populates window.translations first
========================= */
document.addEventListener("DOMContentLoaded", () => {
    setTimeout(init, 0);
});
