import { HigLaboJson } from "./HigLaboJson.js";
import { $ } from "./HtmlElementQuery.js";
import { Htmx } from "./Htmx.js";
import { ItemGroup } from "./ItemGroup.js";

export class DataRecordPopupPanel {
    private currentPanel: Element | null = null;
    private targetPanel: Element | null = null;
    private openerPanel: Element | null = null;
    private positionPanel: Element | null = null;

    private htmx = new Htmx();
    private higLaboJson = new HigLaboJson();
    private itemGroup = new ItemGroup();

    public selected = new Array<DataRecordSelectedEvent>();

    public initialize() {
        $("body").on("click", "[show-data-record-popup-panel]", this.panel_Click.bind(this));
        $("body").on("keydown", "[show-data-record-popup-panel]", this.panel_Keydown.bind(this));

        $("body").on("click", "[selection-mode='Template'][add-type='Template'] > [add-template]", this.addTemplate_Click.bind(this));
        $("body").on("keydown", "[selection-mode='Template'][add-type='Template'] > [add-template]", this.addTemplate_Keydown.bind(this));

        $("body").on("keydown", "#data-record-popup-panel", this.popupPanel_Keydown.bind(this));
        $("body").on("click", "#data-record-popup-panel [search-button]", this.searchButton_Click.bind(this));
        $("body").on("keydown", "#data-record-popup-panel [search-textbox]", this.searchTextbox_Keydown.bind(this));

        $("body").on("click", "#data-record-popup-panel [data-record-panel]", this.dataRecordPanel_Click.bind(this));
        $("body").on("keydown", "#data-record-popup-panel [data-record-panel]", this.dataRecordPanel_Keydown.bind(this));
        $("body").on("click", "[data-record-panel] [delete-record]", this.dataRecordIcon_Click.bind(this));
        $("body").on("keydown", "[data-record-panel] [delete-record]", this.dataRecordIcon_Keydown.bind(this));

        $("body").on("click", "#data-record-popup-panel [close-button]", this.closeButton_Click.bind(this));
        $("body").on("click", "[close-data-record-popup-panel]", this.closeButton_Click.bind(this));

        document.addEventListener("htmx:after:swap", (e: any) => {
            const dpl = this.getDataRecordPopupPanel();
            if (dpl == null) { return; }
            if ($(dpl).hasClass("display-none")) { return; }
            if (this.positionPanel == null) { return; }

            const recordListPanel = $(dpl).findDescendants("[record-list-panel]").getFirstElement();
            if (e.detail.ctx.target == recordListPanel) {
                if (this.isVisible(this.positionPanel) == false) { return; }
                this.setPanelPosition(this.positionPanel.getBoundingClientRect());
            }
        });

        $("body").click(this.body_Click.bind(this));
        this.AddSelectedEventHandler(this.dataRecordPopupPanel_Selected.bind(this));
    }

    private getDataRecordPopupPanel() {
        return document.getElementById("data-record-popup-panel");
    }

    public AddSelectedEventHandler(handler: DataRecordSelectedEvent) {
        this.selected.push(handler);
    }

    private OnSelected(e: DataRecordSelectedEventArgs) {
        for (let i = 0; i < this.selected.length; i++) {
            try {
                this.selected[i](e);
            }
            catch { }
        }
    }

    private panel_Click(element: Element, e: Event) {
        //if ($(e.target).getAttribute("add-panel") != "true") { return; }
        if ($(e.target).hasAttribute("href") == true) { return; }
        if ($(e.target).hasAttribute("delete-record") == true) { return; }

        if (element.getAttribute("prevent-default") == "true") {
            e.preventDefault();
        }
        if ($(window).getInnerWidth() < 600) {
            this.show(element, false);
        }
        else {
            this.show(element, true);
        }
        e.stopPropagation();
    }
    private panel_Keydown(element: Element, e: KeyboardEvent) {
        if (e.key == "Enter") {
            if (element.getAttribute("prevent-default") == "true") {
                e.preventDefault();
            }
            this.show(element, true);
        }
    }
    private show(element: Element, isSetFocusToTextbox: boolean) {
        const dpl = this.getDataRecordPopupPanel();
        if (dpl == null) { return; }

        this.positionPanel = this.getPositionPanel(element);
        if ($(element).getAttribute("target-panel-type") == "input-record-list-panel") {
            this.currentPanel = $(element.parentElement).getFirstElement();
            this.targetPanel = $(this.currentPanel).findDescendants("[record-list-panel]").getFirstElement();
        }
        else {
            this.currentPanel = $(element).getFirstElement();
            this.targetPanel = this.currentPanel;
        }
        if (this.currentPanel == null || this.targetPanel == null || this.positionPanel == null) {
            return;
        }

        this.openerPanel = element;
        $(dpl).setAttribute("hx-post", $(this.currentPanel).getAttribute("hx-post"));
        if ($(dpl).getAttribute("hx-post") == "") {
            $(dpl).setAttribute("hx-post", $(this.currentPanel).getAttribute("api-path"));
        }
        if ($(this.currentPanel).getAttribute("api-include") != "") {
            const o = this.higLaboJson.Parse(this.currentPanel, $(this.currentPanel).getAttribute("api-include"));
            $(dpl).setAttribute("hx-include-object", JSON.stringify(o));
        }
        $(dpl).setAttribute("selection-mode", $(this.currentPanel).getAttribute("selection-mode"));
        $(dpl).findDescendants("[search-textbox]").setValue("");

        if ($(dpl).getAttribute("search-default-list") == "true") {
            const loadingTemplateId = $(this.currentPanel).getAttribute("loading-template-id");
            if (loadingTemplateId == "") {
                $(dpl).findDescendants("[record-list-panel]").setInnerHtml($("#loading-panel-template").getInnerHtml());
            }
            else {
                $(dpl).findDescendants("[record-list-panel]").setInnerHtml($(loadingTemplateId).getInnerHtml());
            }
        }
        else {
            $(dpl).findDescendants("[record-list-panel]").setInnerHtml("");
        }
        if ($(element).hasAttribute("template-id")) {
            const html = $("#" + $(element).getAttribute("template-id")).getInnerHtml();
            $(dpl).findDescendants("[record-list-panel]").setInnerHtml(html);
        }

        const allowSearch = $(this.currentPanel).getAttribute("allow-search") == "true";
        if (allowSearch) {
            $(dpl).findDescendants("[search-panel]").removeClass("display-none");
        }
        else {
            $(dpl).findDescendants("[search-panel]").addClass("display-none");
        }
        if ($(this.currentPanel).getAttribute("footer-visible") == "false") {
            $(dpl).findDescendants("[footer-panel]").addClass("display-none");
        }
        else {
            $(dpl).findDescendants("[footer-panel]").removeClass("display-none");
        }

        $(dpl).setAttribute("processing", "true");
        $(dpl).removeClass("display-none");

        const positionRect = this.positionPanel.getBoundingClientRect();

        const minPopupWidth = 400;
        if ($(this.currentPanel).hasAttribute("panel-width")) {
            $(dpl).setStyle("width", $(this.currentPanel).getAttribute("panel-width"));
        }
        else {
            $(dpl).setStyle("width", (allowSearch ? Math.max(positionRect.width, minPopupWidth) : positionRect.width) + "px");
        }

        this.setPanelPosition(positionRect);

        setTimeout(function () {
            if (this.positionPanel == null) { return; }
            if ($(dpl).hasClass("display-none")) { return; }

            $(dpl).removeAttribute("processing");
            const tx = $(dpl).findDescendants("[search-textbox]").getFirstElement();
            if (isSetFocusToTextbox == true && allowSearch) {
                $(tx).setFocus();
            }
            else {
                $(dpl).findDescendants("[tabindex]").setFocus();
            }

            if (this.isVisible(this.positionPanel)) {
                this.setPanelPosition(this.positionPanel.getBoundingClientRect());
            }
        }.bind(this), 100);

        if ($(this.currentPanel).hasAttribute("template-id") == false &&
            $(dpl).getAttribute("hx-post") != "" &&
            $(this.currentPanel).getAttribute("search-default-list") == "true") {
            this.htmx.trigger("#data-record-popup-panel", "data-record-popup-panel-search");
        }
    }

    private getPositionPanel(element: Element): Element {
        const anchor = $(element).findAncestors("[popup-position-panel]").getFirstElement();
        if (anchor != null) {
            return anchor;
        }
        return element;
    }

    private isVisible(element: Element | null): boolean {
        if (element == null) { return false; }

        const style = getComputedStyle(element as HTMLElement);
        if (style.display == "none") { return false; }
        if (style.visibility == "hidden") { return false; }

        const rect = element.getBoundingClientRect();
        return rect.width > 0 || rect.height > 0;
    }

    private setPanelPosition(rect: DOMRect) {
        const dpl = this.getDataRecordPopupPanel();
        if (dpl == null) { return; }
        if (rect.width == 0 && rect.height == 0) { return; }

        const scrollBarAdjustWidth = 20;
        const popupWidth = $(dpl).getOuterWidth();
        const popupHeight = $(dpl).getOuterHeight();

        let left = 0;
        let top = 0;

        if (rect.x + popupWidth > window.innerWidth) {
            if (popupWidth > window.innerWidth) {
                left = 0;
            }
            else {
                left = window.innerWidth - popupWidth - scrollBarAdjustWidth;
            }
        }
        else {
            left = rect.x;
        }

        if ((rect.y + rect.height) + popupHeight > window.innerHeight) {
            if (popupHeight > window.innerHeight) {
                top = 0;
            }
            else {
                top = $(window).getScrollTop() + window.innerHeight - popupHeight;
            }
        }
        else {
            if (dpl.getAttribute("selection-mode") == "Multiple") {
                if (rect.y < 0) {
                    top = 0;
                }
                else {
                    top = rect.y;
                }
            }
            else {
                top = $(window).getScrollTop() + rect.y + rect.height;
            }
        }

        if (left < 0) { left = 0; }
        if (top < 0) { top = 0; }

        $(dpl).setStyle("left", left + "px");
        $(dpl).setStyle("top", top + "px");
    }

    private addTemplate_Click(target: Element, e: Event) {
        const rpl = $($(target).findAncestors("[selection-mode='Template']").getFirstElement()).findDescendants("[record-list-panel]").getFirstElement();
        const templateId = "#" + $(target).getAttribute("template-id");
        this.addTemplate(rpl, templateId);
    }
    private addTemplate_Keydown(target: Element, e: KeyboardEvent) {
        if (e.key == "Enter") {
            const rpl = $($(target).findAncestors("[selection-mode='Template']").getFirstElement()).findDescendants("[record-list-panel]").getFirstElement();
            const templateId = "#" + $(target).getAttribute("template-id");
            this.addTemplate(rpl, templateId);
        }
    }
    private addTemplate(recordListPanel: Element, templateId: string) {
        const html = $(templateId).getInnerHtml();
        const templatePanel = document.createElement("div");
        templatePanel.innerHTML = html;
        const div = templatePanel.children[0];
        $(recordListPanel).insertAdjacentElement("beforeend", div);
        div.scrollIntoView();
        $(div).findDescendants("input[type='text']").setFocus();
    }

    private popupPanel_Keydown(element: Element, e: KeyboardEvent) {
        if (e.key != "Escape" || e.isComposing || e.defaultPrevented) { return; }

        e.preventDefault();
        e.stopPropagation();
        this.hide();
    }
    private searchButton_Click(element: Element, e: Event) {
        this.htmx.trigger("#data-record-popup-panel", "data-record-popup-panel-search");
    }
    private searchTextbox_Keydown(element: Element, e: KeyboardEvent) {
        if (e.key == "Enter") {
            this.htmx.trigger("#data-record-popup-panel", "data-record-popup-panel-search");
        }
        if (e.key == "ArrowDown") {
            const pl = $(this.getDataRecordPopupPanel()).findDescendants("[record-list-panel] [data-record-panel]").getFirstElement();
            if (pl != null) {
                $(pl).setFocus();
                $(this.getDataRecordPopupPanel()).findDescendants("[record-list-panel]").setScrollTop(0);
                e.preventDefault();
            }
        }
    }

    private dataRecordPanel_Click(element: Element, e: Event) {
        if ($(e.target).hasAttribute("href") == true) { return; }
        if ($(e.target).hasAttribute("delete-record") == true) { return; }

        let pl = $(e.target).getFirstElement();
        if ($(pl).hasAttribute("data-record-panel") == false) {
            pl = $(pl).findAncestors("[data-record-panel]").getFirstElement();
        }
        this.recordSelected(pl);
    }
    private dataRecordPanel_Keydown(element: Element, e: KeyboardEvent) {
        if (e.key == "Enter") {
            this.recordSelected(element);
        }
        else if (e.key == "ArrowUp" || e.key == "ArrowDown") {
            e.preventDefault();
            this.focusNextRecord(element, e.key == "ArrowDown" ? 1 : -1);
        }
    }
    private focusNextRecord(element: Element, step: number): boolean {
        const recordListPanel = $(element).findAncestors("[record-list-panel]").getFirstElement();
        const panels = $(recordListPanel).findDescendants("[data-record-panel]").getElements();
        let index = panels.indexOf(element);
        if (index < 0) { return false; }

        for (let i = 1; i < panels.length; i++) {
            index = (index + step + panels.length) % panels.length;
            if (this.isVisible(panels[index])) {
                $(panels[index]).setFocus();
                if (document.activeElement == panels[index]) { return true; }
            }
        }
        return false;
    }
    private recordSelected(panel: Element) {
        const dpl = this.getDataRecordPopupPanel();
        if (dpl == null || this.currentPanel == null) { return; }
        const pl = panel;
        const e = new DataRecordSelectedEventArgs();
        e.panel = panel;
        e.currentPanel = this.currentPanel;
        e.targetPanel = this.targetPanel;

        if ($(dpl).getAttribute("selection-mode") == "Single") {
            if (this.targetPanel != null) {
                $(this.targetPanel).setInnerHtml("");
                $(this.targetPanel).setInnerHtml($(pl).getOuterHtml());
            }
            this.hide();
        }
        if ($(dpl).getAttribute("selection-mode") == "Multiple") {
            if (this.targetPanel == null) { return; }
            $(this.targetPanel).appendInnerHtml($(pl).getOuterHtml());
            const cc = $(this.targetPanel).getChildElements();
            $(cc).removeAttribute("tabindex");
            $(this.targetPanel).setScrollTop(100000);

            const focused = this.focusNextRecord(pl, 1);
            $(pl).remove();
            if (focused == false) {
                const tx = $(dpl).findDescendants("[search-textbox]").getFirstElement();
                if (this.isVisible(tx)) {
                    $(tx).setFocus();
                }
                else {
                    this.hide();
                }
            }
        }
        this.itemGroup.setCurrentItem(pl);
        this.OnSelected(e);
    }
    private dataRecordPopupPanel_Selected(e: DataRecordSelectedEventArgs) {
        if (e.currentPanel == null) { return; }
        if (e.currentPanel.hasAttribute("record-selected-nearest-target")) {
            const pl = $(e.currentPanel).findOuter(e.currentPanel.getAttribute("record-selected-nearest-target")).getFirstElement();
            if (pl != null) {
                this.htmx.trigger(pl, "record-selected");
            }
        }
    }

    private dataRecordIcon_Click(element: Element, e: Event) {
        $($(element).findAncestors("[data-record-panel]").getFirstElement()).remove();
    }
    private dataRecordIcon_Keydown(element: Element, e: KeyboardEvent) {
        if (e.key == "Enter") {
            $($(element).findAncestors("[data-record-panel]").getFirstElement()).remove();
        }
    }

    public closeButton_Click(element: Element, e: Event) {
        this.hide();
    }
    private hide(restoreFocus: boolean = true) {
        const dpl = this.getDataRecordPopupPanel();
        if (dpl != null) {
            $(dpl).addClass("display-none");
        }

        if (this.openerPanel != null && restoreFocus) {
            if (this.openerPanel.getAttribute("selection-mode") == "Single") {
                $(this.openerPanel).findChildren("[data-record-panel]").removeAttribute("tabindex");
            }
            $(this.openerPanel).setFocus();
        }
        this.openerPanel = null;
        this.currentPanel = null;
        this.targetPanel = null;
        this.positionPanel = null;
    }

    private body_Click(e: MouseEvent) {
        if (e.detail == 0) { return; }

        const dpl = this.getDataRecordPopupPanel();
        if (dpl == null) { return; }

        if ($(dpl).hasClass("display-none") == false &&
            $(dpl).hasAttribute("processing") == false) {
            const rect = dpl.getBoundingClientRect();
            if (rect.left > e.clientX || rect.left + rect.width < e.clientX || rect.top > e.clientY || rect.top + rect.height < e.clientY) {
                this.hide(false);
            }
        }
    }
}

export class DataRecordSelectedEventArgs {
    public panel: Element;
    public currentPanel: Element | null;
    public targetPanel: Element | null;
}

export type DataRecordSelectedEvent = (e: DataRecordSelectedEventArgs) => void;
