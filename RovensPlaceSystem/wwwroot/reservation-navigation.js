export function showSection(id) {
    focusSection(document.getElementById(id));
}

function focusSection(section) {
    if (!section?.isConnected) return;

    section.querySelector("h1, h2")?.focus({ preventScroll: true });
    section.scrollIntoView({
        behavior: window.matchMedia("(prefers-reduced-motion: reduce)").matches ? "instant" : "smooth",
        block: "start"
    });
}

export function showNotice(dialog, focusTarget) {
    if (!dialog?.isConnected || dialog.open) return;

    dialog.addEventListener("close", () => {
        if (document.activeElement === document.body) {
            document.querySelector(focusTarget)?.focus();
        }
    }, { once: true });
    dialog.showModal();
}

export function closeDialog(dialog) {
    if (dialog?.open) dialog.close();
}

export function showDismissibleDialog(dialog) {
    if (!dialog?.isConnected || dialog.open) return;

    dialog.addEventListener("cancel", dismissWithEscape);
    dialog.showModal();
}

function dismissWithEscape(event) {
    event.preventDefault();
    event.currentTarget.querySelector("[data-dismiss-dialog]")?.click();
}

export function closeDismissibleDialog(dialog, focusTarget) {
    if (!dialog?.open) return;

    dialog.removeEventListener("cancel", dismissWithEscape);
    dialog.close();
    if (document.activeElement === document.body || dialog.contains(document.activeElement)) {
        document.querySelector(focusTarget)?.focus();
    }
}

const guestDraftKey = "rovensplace.reservation-draft";

export function saveGuestDraft(protectedDraft) {
    sessionStorage.setItem(guestDraftKey, protectedDraft);
}

export function takeGuestDraft() {
    const draft = sessionStorage.getItem(guestDraftKey);
    sessionStorage.removeItem(guestDraftKey);
    return draft;
}

export async function submitGuestFeedback(submission) {
    const tokenResponse = await fetch("/guest/feedback/token", { cache: "no-store" });
    if (tokenResponse.status === 429) return "Too many feedback submissions right now. Please try again shortly.";
    if (!tokenResponse.ok) throw new Error("Could not prepare the feedback form.");
    const { header, token } = await tokenResponse.json();
    if (!header || !token) throw new Error("Missing feedback form token.");

    const response = await fetch("/guest/feedback", {
        method: "POST",
        headers: { "Content-Type": "application/json", [header]: token },
        body: JSON.stringify(submission)
    });
    if (response.ok) return null;
    if (response.headers.get("Content-Type")?.includes("application/json")) {
        const result = await response.json();
        if (result.error) return result.error;
    }
    if (response.status === 429) return "Too many feedback submissions right now. Please try again shortly.";
    throw new Error("Could not save feedback.");
}
