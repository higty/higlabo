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
            const rect = target.getBoundingClientRect();
            this.dragElement = target;
            this.dragList = list;
            this.offsetX = e.clientX - rect.left;
            this.offsetY = e.clientY - rect.top;
            this.startX = e.clientX;
            this.startY = e.clientY;
            this.dragging = false;
            this.dropElement = null;
            return;
        }
        this.dragElement = target;
        this.dragStartTimeTicks = new Date().getTime();
        this.offsetX = e.offsetX;
        this.offsetY = e.offsetY;
        this.clearTextSelection();
        if ($(e.target).getTagName() == "IMG") {
            e.preventDefault();
            this.dragElement = null;
        }
    }
    drag(e) {
        if (this.dragElement == null) {
            return;
        }
        if (this.dragList != null) {
            if (!this.dragging && Math.hypot(e.clientX - this.startX, e.clientY - this.startY) < 5) {
                return;
            }
            const pl = this.dragElement;
            if (!this.dragging) {
                $(pl).setStyle("width", pl.getBoundingClientRect().width + "px");
                $(pl).setStyle("position", "fixed");
                $(pl).setStyle("pointer-events", "none");
                $(pl).setAttribute("draging", "true");
                pl.querySelectorAll("details[open]").forEach(x => x.removeAttribute("open"));
                this.dragging = true;
            }
            $(pl).setStyle("left", (e.clientX - this.offsetX) + "px");
            $(pl).setStyle("top", (e.clientY - this.offsetY) + "px");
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
            this.clearTextSelection();
            e.preventDefault();
            return;
        }
        const nowTicks = new Date().getTime();
        if (this.dragStartTimeTicks == null || nowTicks - this.dragStartTimeTicks < 300) {
            return;
        }
        const pl = this.dragElement;
        $(pl).setStyle("width", $(pl).getOuterWidth() + "px");
        $(pl).setAttribute("draging", "true");
        $(pl).setStyle("left", (e.clientX - 80) + "px");
        $(pl).setStyle("top", (e.clientY - this.offsetY) + "px");
        const pp = $("[ordinal-panel]").getElements();
        pp.forEach(targetPanel => {
            const rect = targetPanel.getBoundingClientRect();
            if (rect.left > e.clientX || rect.left + rect.width < e.clientX || rect.top > e.clientY || rect.top + rect.height < e.clientY) {
                $(targetPanel).removeAttribute("drop-mouse-over");
            }
            else {
                $(targetPanel).setAttribute("drop-mouse-over", "true");
            }
        });
        this.clearTextSelection();
    }
    dragEnd(e) {
        const pl = this.dragElement;
        if (pl == null) {
            return;
        }
        if (this.dragList != null) {
            const list = this.dragList;
            let changed = false;
            if (this.dragging) {
                if (this.dropElement != null) {
                    const previous = pl.previousElementSibling;
                    this.dropElement.insertAdjacentElement(this.dropBefore ? "beforebegin" : "afterend", pl);
                    changed = previous !== pl.previousElementSibling;
                }
                $(pl).removeAttribute("draging");
                for (const name of ["position", "pointer-events", "left", "top", "width"]) {
                    $(pl).removeStyle(name);
                }
                this.suppressClick = true;
                setTimeout(() => this.suppressClick = false, 0);
            }
            Array.from(list.children).forEach(x => x.removeAttribute("drop-mouse-over"));
            this.dragElement = null;
            this.dragList = null;
            this.dropElement = null;
            this.dragging = false;
            if (changed) {
                list.dispatchEvent(new Event("ordinal-change", { bubbles: true }));
            }
            return;
        }
        const nowTicks = new Date().getTime();
        if (this.dragStartTimeTicks == null || nowTicks - this.dragStartTimeTicks < 300) {
            this.dragElement = null;
        }
        if (this.dragElement != null) {
            this.dragElement = null;
            const pp = $("[ordinal-panel]").getElements();
            pp.forEach(targetPanel => {
                const rect = targetPanel.getBoundingClientRect();
                if (rect.left > e.clientX || rect.left + rect.width < e.clientX || rect.top > e.clientY || rect.top + rect.height < e.clientY) {
                }
                else {
                    $(targetPanel).insertAdjacentElement("afterend", pl);
                }
            });
            pp.forEach(targetPanel => {
                $(targetPanel).removeAttribute("drop-mouse-over");
            });
        }
        $(pl).removeAttribute("draging");
        $(pl).removeStyle("left");
        $(pl).removeStyle("top");
        $(pl).removeStyle("width");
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