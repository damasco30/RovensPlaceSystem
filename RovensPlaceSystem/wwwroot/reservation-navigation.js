export function showForm(form) {
    if (!form?.isConnected) return;

    form.querySelector("h2")?.focus({ preventScroll: true });
    form.scrollIntoView({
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
