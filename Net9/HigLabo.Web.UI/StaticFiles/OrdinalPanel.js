import { $ } from "./HtmlElementQuery.js";
export class OrdinalPanel {
    dragElement;
    dragStartTimeTicks;
    offsetX;
    offsetY;
    dragList;
    dropElement;
    dropBefore = false;
    dragging = false;
    startX;
    startY;
    suppressClick = false;
    constructor() {
        this.dragStartTimeTicks = new Date().getTime();
    }
    initialize() {
        $("body").on("mousedown", "[ordinal-panel]", this.dragStart.bind(this));
        $("body").mousemove(this.drag.bind(this));
        $("body").mouseup(this.dragEnd.bind(this));
        document.addEventListener("click", e => {
            if (this.suppressClick) {
                e.preventDefault();
                e.stopImmediatePropagation();
            }
        }, true);
    }
    dragStart(target, e) {
        const list = target.closest("[ordinal-list]");
        if (list != null) {
            if (e.button != 0 || !(e.target instanceof Element)
                || e.target.closest("[ordinal-handle]") == null || target.parentElement !== list) {
                return;
            }
        }
        else {
            this.clearTextSelection();
            if ($(e.target).getTagName() == "IMG") {
                e.preventDefault();
                return;
            }
            this.dragStartTimeTicks = new Date().getTime();
        }
        const rect = target.getBoundingClientRect();
        this.dragElement = target;
        this.dragList = list;
        this.offsetX = e.clientX - rect.left;
        this.offsetY = e.clientY - rect.top;
        this.startX = e.clientX;
        this.startY = e.clientY;
        this.dragging = false;
        this.dropElement = null;
    }
    drag(e) {
        const pl = this.dragElement;
        if (pl == null) {
            return;
        }
        if (!this.dragging) {
            if (this.dragList != null) {
                if (Math.hypot(e.clientX - this.startX, e.clientY - this.startY) < 5) {
                    return;
                }
            }
            else if (new Date().getTime() - this.dragStartTimeTicks < 300) {
                return;
            }
            $(pl).setStyle("width", pl.getBoundingClientRect().width + "px");
            $(pl).setStyle("position", "fixed");
            $(pl).setStyle("pointer-events", "none");
            $(pl).setAttribute("draging", "true");
            if (this.dragList != null) {
                pl.querySelectorAll("details[open]").forEach(x => x.removeAttribute("open"));
            }
            this.dragging = true;
        }
        $(pl).setStyle("left", (e.clientX - this.offsetX) + "px");
        $(pl).setStyle("top", (e.clientY - this.offsetY) + "px");
        if (this.dragList != null) {
            const panels = Array.from(this.dragList.children).filter(x => x.hasAttribute("ordinal-panel") && x !== pl);
            panels.forEach(x => x.removeAttribute("drop-mouse-over"));
            this.dropElement = null;
            const listRect = this.dragList.getBoundingClientRect();
            if (e.clientX >= listRect.left && e.clientX <= listRect.right && e.clientY >= listRect.top && e.clientY <= listRect.bottom) {
                const target = panels.find(x => e.clientY < x.getBoundingClientRect().bottom) ?? panels[panels.length - 1];
                if (target != null) {
                    const rect = target.getBoundingClientRect();
                    this.dropBefore = e.clientY < rect.top + rect.height / 2;
                    this.dropElement = target;
                    target.setAttribute("drop-mouse-over", this.dropBefore ? "before" : "after");
                }
            }
            for (let parent = this.dragList.parentElement; parent != null; parent = parent.parentElement) {
                if (parent.scrollHeight > parent.clientHeight && /auto|scroll/.test(getComputedStyle(parent).overflowY)) {
                    const rect = parent.getBoundingClientRect();
                    if (e.clientY < rect.top + 40) {
                        parent.scrollBy(0, -20);
                    }
                    else if (e.clientY > rect.bottom - 40) {
                        parent.scrollBy(0, 20);
                    }
                    break;
                }
            }
        }
        else {
            const target = this.getDropTarget(pl, e);
            if (target !== this.dropElement) {
                this.dropElement?.removeAttribute("drop-mouse-over");
                this.dropElement = target;
                target?.setAttribute("drop-mouse-over", "true");
            }
        }
        this.clearTextSelection();
        e.preventDefault();
    }
    getDropTarget(pl, e) {
        const target = document.elementFromPoint(e.clientX, e.clientY)?.closest("[ordinal-panel]");
        return target != null && target !== pl && target.parentElement === pl.parentElement ? target : null;
    }
    dragEnd(e) {
        const pl = this.dragElement;
        if (pl == null) {
            return;
        }
        const list = this.dragList;
        let changed = false;
        if (this.dragging) {
            if (list == null) {
                this.getDropTarget(pl, e)?.insertAdjacentElement("afterend", pl);
            }
            else {
                if (this.dropElement != null) {
                    const previous = pl.previousElementSibling;
                    this.dropElement.insertAdjacentElement(this.dropBefore ? "beforebegin" : "afterend", pl);
                    changed = previous !== pl.previousElementSibling;
                }
                this.suppressClick = true;
                setTimeout(() => this.suppressClick = false, 0);
            }
            $(pl).removeAttribute("draging");
            for (const name of ["position", "pointer-events", "left", "top", "width"]) {
                $(pl).removeStyle(name);
            }
        }
        this.dropElement?.removeAttribute("drop-mouse-over");
        this.dragElement = null;
        this.dragList = null;
        this.dropElement = null;
        this.dragging = false;
        if (changed) {
            list.dispatchEvent(new Event("ordinal-change", { bubbles: true }));
        }
    }
    clearTextSelection() {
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
//# sourceMappingURL=OrdinalPanel.js.map