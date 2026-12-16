// BELLATRIX snapshot "lines v1" collector (specification: docs/snapshot-lines-v1.md).
//
// Runs inside the page as the body of a WebDriver ExecuteScript call and returns a JSON string: an array of raw
// element records in DOCUMENT order, one per element that can render. It reports what the page contains and
// nothing more. Everything that decides what is worth showing (keys, generated tokens, text rules, dropping
// anonymous wrappers) lives in the C# formatter (SnapshotLinesFormatter), so it can be reused unchanged.
//
// JS decides only: visibility, skipping script/style/template/hidden inputs, which elements are interactive (only
// they carry textContent), and how to walk (open shadow roots and slots are entered; closed roots cannot be).
//
// Record: { tag, parent, attrs?, ownText?, textContent?, visible, hostChain? }
//   parent    index of the record this element was reached from (-1 for the root), for the formatter's use
//   attrs     raw values of: id data-testid data-test data-qa aria-label role name placeholder type href for class
//   ownText   the element's own text nodes, raw (omitted when blank)
//   textContent only for interactive elements (may be an empty string); DOM text, never CSS-rendered text
//   visible   rendered with a non-empty box (display:contents counts as visible); false is kept, not dropped
//   hostChain tag names of the shadow hosts that enclose the element, outermost first
//   hostIds   the raw id of each of those hosts ('' when it has none), parallel to hostChain; omitted when no host has one
//
// Single-element mode: when the first script argument is an element, the script returns the JSON of that one record
// (parent -1) instead of walking the page. Same code path, so "what the collector says about this element" can be
// compared with a saved record (the locator verb's on-target check).
return (function (target) {
    'use strict';

    var ATTRIBUTES = ['id', 'data-testid', 'data-test', 'data-qa', 'aria-label', 'role', 'name', 'placeholder',
        'type', 'href', 'for', 'class'];
    var SKIPPED_TAGS = { script: true, style: true, template: true };
    var INTERACTIVE_TAGS = { button: true, a: true, input: true, select: true, textarea: true, label: true,
        option: true, summary: true };
    var INTERACTIVE_ROLES = { button: true, link: true, tab: true, menuitem: true, checkbox: true, radio: true,
        option: true, switch: true };

    function firstRole(el) {
        var role = el.getAttribute('role');
        return role ? role.trim().split(/\s+/)[0].toLowerCase() : '';
    }

    function isInteractive(el) {
        return INTERACTIVE_TAGS[el.localName] === true || INTERACTIVE_ROLES[firstRole(el)] === true;
    }

    function isHiddenInput(el) {
        return el.localName === 'input' && (el.getAttribute('type') || '').toLowerCase() === 'hidden';
    }

    function isVisible(el, style) {
        if (style.visibility === 'hidden' || style.visibility === 'collapse') return false;
        if (style.display === 'contents') return true;
        var box = el;
        if (el.localName === 'option' || el.localName === 'optgroup') {
            // Options have no box of their own in a collapsed <select>; they are as visible as the select.
            box = el.closest('select');
            if (!box) return false;
            var selectStyle = window.getComputedStyle(box);
            if (selectStyle.display === 'none' || selectStyle.visibility === 'hidden') return false;
        }
        var rect = box.getBoundingClientRect();
        return rect.width > 0 && rect.height > 0;
    }

    function ownTextOf(el) {
        var text = '';
        for (var node = el.firstChild; node; node = node.nextSibling) {
            if (node.nodeType === 3) text += node.data;
        }
        return /\S/.test(text) ? text : '';
    }

    function hostsOf(el) {
        var tags = [];
        var ids = [];
        var any = false;
        var root = el.getRootNode();
        while (root && root.host) {
            tags.unshift(root.host.localName);
            var hostId = root.host.getAttribute('id') || '';
            if (hostId !== '') any = true;
            ids.unshift(hostId);
            root = root.host.getRootNode();
        }
        return { tags: tags, ids: any ? ids : [] };
    }

    function recordOf(el, parent, style) {
        var record = { tag: el.localName, parent: parent };
        var attrs = null;
        for (var a = 0; a < ATTRIBUTES.length; a++) {
            var value = el.getAttribute(ATTRIBUTES[a]);
            if (value !== null && value !== '') {
                if (attrs === null) attrs = {};
                attrs[ATTRIBUTES[a]] = value;
            }
        }
        if (attrs !== null) record.attrs = attrs;

        var own = ownTextOf(el);
        if (own !== '') record.ownText = own;
        if (isInteractive(el)) record.textContent = el.textContent || '';
        record.visible = isVisible(el, style);

        var hosts = hostsOf(el);
        if (hosts.tags.length > 0) record.hostChain = hosts.tags;
        if (hosts.ids.length > 0) record.hostIds = hosts.ids;
        return record;
    }

    // What the browser renders below an element: an OPEN shadow root replaces the light children, and a slot
    // renders what is assigned to it (or its fallback content).
    function childrenOf(el) {
        if (el.shadowRoot) return el.shadowRoot.children;
        if (el.localName === 'slot' && el.getRootNode() instanceof ShadowRoot) {
            return el.assignedElements({ flatten: true });
        }
        return el.children;
    }

    if (target && target.nodeType === 1) {
        return JSON.stringify(recordOf(target, -1, window.getComputedStyle(target)));
    }

    var records = [];
    var stack = [];
    if (document.body) stack.push({ el: document.body, parent: -1 });

    while (stack.length) {
        var frame = stack.pop();
        var el = frame.el;
        if (SKIPPED_TAGS[el.localName] === true || isHiddenInput(el)) continue;

        var style = window.getComputedStyle(el);
        if (style.display === 'none') continue; // nothing below a display:none element can render

        var index = records.length;
        records.push(recordOf(el, frame.parent, style));

        var children = childrenOf(el);
        for (var c = children.length - 1; c >= 0; c--) stack.push({ el: children[c], parent: index });
    }

    return JSON.stringify(records);
})(arguments.length > 0 ? arguments[0] : null);
