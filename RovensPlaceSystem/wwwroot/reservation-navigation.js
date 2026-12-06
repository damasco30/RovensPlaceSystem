export function showForm(form) {
    focusSection(form);
}

export function showSection(id) {
    focusSection(document.getElementById(id));
}

function focusSection(section) {
    if (!section?.isConnected) return;

    section.querySelector("h2")?.focus({ preventScroll: true });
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

export function showDeskDialog(dialog) {
    if (!dialog?.isConnected || dialog.open) return;

    dialog.addEventListener("cancel", cancelDeskDialog);
    dialog.showModal();
}

function cancelDeskDialog(event) {
    event.preventDefault();
    event.currentTarget.querySelector("[data-desk-dialog-close]")?.click();
}

export function closeDeskDialog(dialog, focusTarget) {
    if (!dialog?.open) return;

    dialog.removeEventListener("cancel", cancelDeskDialog);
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
