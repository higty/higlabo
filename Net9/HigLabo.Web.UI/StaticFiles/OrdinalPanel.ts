import { $ } from "./HtmlElementQuery.js";

export class OrdinalPanel {
    private dragElement: Element;
    private offsetX: number;
    private offsetY: number;
    private dragList: Element;
    private dragPlaceholder: HTMLElement;
    private dropElement: Element;
    private dropBefore = false;
    private dragging = false;
    private startX: number;
    private startY: number;
    private suppressClick = false;

    public initialize() {
        $("body").on("click", "[ordinal-move]", this.moveClick.bind(this));
        $("body").on("mousedown", "[ordinal-list] > [ordinal-panel]", this.dragStart.bind(this));
        $("body").mousemove(this.drag.bind(this));
        $("body").mouseup(this.dragEnd.bind(this));
        document.addEventListener("click", e => {
            if (this.suppressClick) {
                e.preventDefault();
                e.stopImmediatePropagation();
            }
        }, true);
    }
    private moveClick(target: HTMLElement) {
        const panel = target.closest("[ordinal-panel]");
        const list = panel?.parentElement;
        if (!list?.hasAttribute("ordinal-list")) { return; }
        const up = target.getAttribute("ordinal-move") == "-1";
        const sibling = up ? panel.previousElementSibling : panel.nextElementSibling;
        if (!sibling?.hasAttribute("ordinal-panel")) { return; }

        sibling.insertAdjacentElement(up ? "beforebegin" : "afterend", panel);
        const next = up ? panel.previousElementSibling : panel.nextElementSibling;
        const focus = next?.hasAttribute("ordinal-panel") ? target
            : panel.querySelector<HTMLElement>(up ? '[ordinal-move="1"]' : '[ordinal-move="-1"]');
        focus?.focus({ preventScroll: true });
        focus?.scrollIntoView({ block: "nearest" });
        this.orderChanged(list, panel);
    }
    private orderChanged(list: Element, panel: Element) {
        panel.setAttribute("ordinal-moved", "true");
        panel.addEventListener("animationend", () => panel.removeAttribute("ordinal-moved"), { once: true });
        list.dispatchEvent(new Event("ordinal-change", { bubbles: true }));
    }
    private dragStart(target: Element, e: MouseEvent) {
        if (e.button != 0 || !(e.target instanceof Element) || e.target.closest("[ordinal-move],[delete-record]")) { return; }
        const handle = e.target.closest("[ordinal-handle]");
        if (handle?.closest("[ordinal-panel]") !== target) { return; }

        const rect = target.getBoundingClientRect();
        this.dragElement = target;
        this.dragList = target.parentElement;
        this.offsetX = e.clientX - rect.left;
        this.offsetY = e.clientY - rect.top;
        this.startX = e.clientX;
        this.startY = e.clientY;
        this.dragging = false;
        this.dropElement = null;
    }
    private drag(e: MouseEvent) {
        const pl = this.dragElement;
        if (pl == null) { return; }
        if (!this.dragging) {
            if (Math.hypot(e.clientX - this.startX, e.clientY - this.startY) < 5) { return; }

            const rect = pl.getBoundingClientRect();
            // Keep the drop targets in place while the dragged row is fixed to the pointer.
            const style = getComputedStyle(pl);
            this.dragPlaceholder = document.createElement("div");
            this.dragPlaceholder.style.height = rect.height + "px";
            this.dragPlaceholder.style.marginTop = style.marginTop;
            this.dragPlaceholder.style.marginBottom = style.marginBottom;
            pl.before(this.dragPlaceholder);
            $(pl).setStyle("width", rect.width + "px");
            $(pl).setStyle("position", "fixed");
            $(pl).setStyle("pointer-events", "none");
            $(pl).setAttribute("draging", "true");
            pl.querySelectorAll("details[open]").forEach(x => x.removeAttribute("open"));
            this.dragging = true;
        }
        $(pl).setStyle("left", (e.clientX - this.offsetX) + "px");
        $(pl).setStyle("top", (e.clientY - this.offsetY) + "px");
        for (let parent = this.dragList; parent != null; parent = parent.parentElement) {
            if (parent.scrollHeight > parent.clientHeight && /auto|scroll/.test(getComputedStyle(parent).overflowY)) {
                const rect = parent.getBoundingClientRect();
                if (e.clientY < rect.top + 40) { parent.scrollBy(0, -20); }
                else if (e.clientY > rect.bottom - 40) { parent.scrollBy(0, 20); }
                break;
            }
        }
        this.updateListDropTarget(e);
        this.clearTextSelection();
        e.preventDefault();
    }
    private updateListDropTarget(e: MouseEvent) {
        this.dropElement?.removeAttribute("drop-mouse-over");
        this.dropElement = null;
        const listRect = this.dragList.getBoundingClientRect();
        if (e.clientX < listRect.left || e.clientX > listRect.right || e.clientY < listRect.top || e.clientY > listRect.bottom) { return; }

        const panels = Array.from(this.dragList.children).filter(x => x.hasAttribute("ordinal-panel") && x !== this.dragElement);
        const target = panels.find(x => e.clientY < x.getBoundingClientRect().bottom) ?? panels[panels.length - 1];
        if (target == null) { return; }
        const rect = target.getBoundingClientRect();
        this.dropBefore = e.clientY < rect.top + rect.height / 2;
        this.dropElement = target;
        target.setAttribute("drop-mouse-over", this.dropBefore ? "before" : "after");
    }
    private dragEnd(e: MouseEvent) {
        const pl = this.dragElement;
        if (pl == null) { return; }
        const list = this.dragList;
        let changed = false;
        if (this.dragging) {
            this.updateListDropTarget(e);
            this.dragPlaceholder.remove();
            this.dragPlaceholder = null;
            if (this.dropElement != null) {
                const previous = pl.previousElementSibling;
                this.dropElement.insertAdjacentElement(this.dropBefore ? "beforebegin" : "afterend", pl);
                changed = previous !== pl.previousElementSibling;
            }
            this.suppressClick = true;
            setTimeout(() => this.suppressClick = false, 0);
            $(pl).removeAttribute("draging");
            for (const name of ["position", "pointer-events", "left", "top", "width"]) { $(pl).removeStyle(name); }
        }
        this.dropElement?.removeAttribute("drop-mouse-over");
        this.dragElement = null;
        this.dragList = null;
        this.dropElement = null;
        this.dragging = false;
        if (changed) { this.orderChanged(list, pl); }
    }
    public clearTextSelection() {
        try {
            if (window.getSelection) {
                if (window.getSelection().empty) {
                    window.getSelection().empty();
                }
                else if (window.getSelection().removeAllRanges) {
                    window.getSelection().removeAllRanges();
                }
            }
        }
        catch { }
    }
}
