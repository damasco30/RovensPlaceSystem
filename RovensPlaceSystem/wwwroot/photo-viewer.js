export function open(dialog) {
    if (dialog.open) return;
    if (!dialog.photoViewer) initialize(dialog);
    dialog.showModal();
    dialog.photoViewer.reset();
}

function initialize(dialog) {
    const maxZoom = 1.5;
    const stage = dialog.querySelector(".photo-viewer-stage");
    const canvas = dialog.querySelector(".photo-viewer-canvas");
    const image = dialog.querySelector(".photo-viewer-image");
    const output = dialog.querySelector(".photo-viewer-scale");
    const zoomIn = dialog.querySelector('[data-photo-action="in"]');
    const zoomOut = dialog.querySelector('[data-photo-action="out"]');
    const fit = dialog.querySelector('[data-photo-action="fit"]');
    let zoom = 1;
    let drag = null;
    let moved = false;

    function render(center = true) {
        if (!dialog.open || !image.naturalWidth || !stage.clientWidth || !stage.clientHeight) return;
        const fractionX = (stage.scrollLeft + stage.clientWidth / 2) / Math.max(canvas.scrollWidth, 1);
        const fractionY = (stage.scrollTop + stage.clientHeight / 2) / Math.max(canvas.scrollHeight, 1);
        const fitScale = Math.min(stage.clientWidth / image.naturalWidth, stage.clientHeight / image.naturalHeight);
        image.style.width = `${Math.max(1, Math.floor(image.naturalWidth * fitScale * zoom))}px`;
        image.style.height = `${Math.max(1, Math.floor(image.naturalHeight * fitScale * zoom))}px`;
        output.textContent = `${Math.round(zoom * 100)}%`;
        zoomIn.disabled = zoom >= maxZoom;
        zoomOut.disabled = zoom <= 1;
        stage.classList.toggle("is-zoomed", zoom > 1);
        if (center) {
            stage.scrollLeft = canvas.scrollWidth * fractionX - stage.clientWidth / 2;
            stage.scrollTop = canvas.scrollHeight * fractionY - stage.clientHeight / 2;
        } else {
            stage.scrollLeft = 0;
            stage.scrollTop = 0;
        }
    }

    function setZoom(value) {
        zoom = Math.min(maxZoom, Math.max(1, value));
        render();
    }

    function reset() {
        zoom = 1;
        drag = null;
        moved = false;
        stage.classList.remove("is-dragging");
        render(false);
    }

    zoomIn.addEventListener("click", () => setZoom(zoom + 0.5));
    zoomOut.addEventListener("click", () => setZoom(zoom - 0.5));
    fit.addEventListener("click", reset);
    image.addEventListener("load", () => render(false));
    stage.addEventListener("pointerdown", event => {
        if (!event.isPrimary) return;
        moved = false;
        if ((event.pointerType === "mouse" && event.button !== 0) || zoom <= 1) return;
        drag = { id: event.pointerId, x: event.clientX, y: event.clientY, left: stage.scrollLeft, top: stage.scrollTop };
        stage.setPointerCapture(event.pointerId);
    });
    stage.addEventListener("pointermove", event => {
        if (!drag || drag.id !== event.pointerId) return;
        if (!(event.buttons & 1)) { endDrag(); return; }
        const dx = event.clientX - drag.x;
        const dy = event.clientY - drag.y;
        if (!moved && Math.hypot(dx, dy) < 5) return;
        moved = true;
        stage.setPointerCapture(event.pointerId);
        stage.classList.add("is-dragging");
        stage.scrollLeft = drag.left - dx;
        stage.scrollTop = drag.top - dy;
    });
    function endDrag() {
        drag = null;
        stage.classList.remove("is-dragging");
    }
    stage.addEventListener("pointerup", endDrag);
    stage.addEventListener("pointercancel", endDrag);
    stage.addEventListener("lostpointercapture", endDrag);
    stage.addEventListener("click", event => {
        if (moved) {
            event.stopPropagation();
            moved = false;
            return;
        }
        setZoom(zoom === 1 ? maxZoom : 1);
    });
    dialog.addEventListener("click", event => {
        if (event.target !== dialog) return;
        const bounds = dialog.getBoundingClientRect();
        if (event.clientX < bounds.left || event.clientX > bounds.right ||
            event.clientY < bounds.top || event.clientY > bounds.bottom) {
            dialog.close();
        }
    });
    // Scrollbars change the content box when zooming. React only to changes in
    // the outer viewing area to avoid a resize/render/scrollbar feedback loop.
    let previousWidth = 0;
    let previousHeight = 0;
    const observer = new ResizeObserver(() => {
        const width = stage.offsetWidth;
        const height = stage.offsetHeight;
        if (width === previousWidth && height === previousHeight) return;
        previousWidth = width;
        previousHeight = height;
        render();
    });
    dialog.addEventListener("close", () => {
        endDrag();
        observer.disconnect();
    });
    dialog.photoViewer = { reset() { observer.observe(stage, { box: "border-box" }); reset(); } };
}
