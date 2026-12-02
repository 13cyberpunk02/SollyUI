// SollyUI interop module.
// Every function that installs listeners returns a handle object with a dispose() method;
// the .NET side wraps it in JsHandle and calls dispose() on teardown.

const THEME_KEY = 'solly-theme';
const PALETTE_KEY = 'solly-palette';
const VIEWPORT_MARGIN = 8;

const clamp = (v, min, max) => Math.max(min, Math.min(max, v));

const safeInvoke = (dotnet, method, ...args) => {
    try {
        return dotnet.invokeMethodAsync(method, ...args).catch(() => { });
    } catch {
        // the .NET object was disposed — nothing to notify
    }
};

const noopHandle = { dispose: () => { } };

/* ------------------------------------------------------------------ */
/* module init                                                         */
/* ------------------------------------------------------------------ */

let initialized = false;

/** Installs document-level behaviour shared by all components. Idempotent. */
export function init() {
    if (initialized) return;
    initialized = true;

    // pointer glow for .s-btn — done here, not in .NET, to avoid a render per mouse move
    document.addEventListener('pointermove', (e) => {
        const btn = e.target instanceof Element ? e.target.closest('.s-btn') : null;
        if (!btn) return;
        const r = btn.getBoundingClientRect();
        btn.style.setProperty('--gx', `${Math.round(e.clientX - r.left)}px`);
        btn.style.setProperty('--gy', `${Math.round(e.clientY - r.top)}px`);
    }, { passive: true });
}

/* ------------------------------------------------------------------ */
/* positioning                                                         */
/* ------------------------------------------------------------------ */

const OPPOSITE = { top: 'bottom', bottom: 'top', left: 'right', right: 'left' };

/**
 * Positions a fixed element next to an anchor.
 * @param {HTMLElement} el        floating element
 * @param {HTMLElement} anchorEl  reference element
 * @param {object} options
 *   placement: 'top' | 'bottom' | 'left' | 'right'
 *   align:     'start' | 'center' | 'end'   (cross-axis alignment)
 *   gap:       distance from the anchor, px
 *   fit:       constrain max-height to the available space (dropdowns)
 */
export function position(el, anchorEl, options) {
    if (!el || !anchorEl) return;
    const { placement = 'bottom', align = 'start', gap = 6, fit = false } = options ?? {};

    el.style.visibility = 'hidden';
    el.style.position = 'fixed';
    el.style.top = '0px';
    el.style.left = '0px';
    if (fit) el.style.maxHeight = '';

    const a = anchorEl.getBoundingClientRect();
    // layout size, not getBoundingClientRect(): the panel is usually mid enter-animation
    // (scale < 1), and a transformed size would place it too close to the anchor
    const size = () => ({ width: el.offsetWidth, height: el.offsetHeight });
    let p = size();
    const vw = window.innerWidth;
    const vh = window.innerHeight;
    const m = VIEWPORT_MARGIN;

    const space = {
        top: a.top - gap - m,
        bottom: vh - a.bottom - gap - m,
        left: a.left - gap - m,
        right: vw - a.right - gap - m,
    };
    const need = (side) => (side === 'top' || side === 'bottom') ? p.height : p.width;

    let side = placement;
    if (need(side) > space[side]) {
        const opposite = OPPOSITE[side];
        if (space[opposite] > space[side]) side = opposite;
    }

    if (fit && (side === 'top' || side === 'bottom') && p.height > space[side]) {
        el.style.maxHeight = `${Math.max(0, Math.floor(space[side]))}px`;
        p = size();
    }

    const cross = (start, size, len) =>
        align === 'center' ? start + size / 2 - len / 2
            : align === 'end' ? start + size - len
                : start;

    let top, left;
    switch (side) {
        case 'top':
            top = a.top - gap - p.height;
            left = cross(a.left, a.width, p.width);
            break;
        case 'left':
            left = a.left - gap - p.width;
            top = cross(a.top, a.height, p.height);
            break;
        case 'right':
            left = a.right + gap;
            top = cross(a.top, a.height, p.height);
            break;
        default:
            top = a.bottom + gap;
            left = cross(a.left, a.width, p.width);
            break;
    }

    left = clamp(left, m, Math.max(m, vw - p.width - m));
    top = clamp(top, m, Math.max(m, vh - p.height - m));

    el.style.top = `${Math.round(top)}px`;
    el.style.left = `${Math.round(left)}px`;
    el.dataset.place = side;
    el.style.visibility = 'visible';
}

/* ------------------------------------------------------------------ */
/* dismiss: outside click, Escape, scroll / resize                     */
/* ------------------------------------------------------------------ */

export function registerDismiss(root, panel, dotnet) {
    const inside = (t) => root?.contains(t) || panel?.contains(t);
    const dismiss = () => safeInvoke(dotnet, 'OnDismissAsync');

    const onPointerDown = (e) => { if (!inside(e.target)) dismiss(); };
    const onKeyDown = (e) => { if (e.key === 'Escape') dismiss(); };
    const onReflow = (e) => {
        if (e?.target instanceof Node && panel?.contains(e.target)) return;
        dismiss();
    };

    document.addEventListener('pointerdown', onPointerDown, true);
    document.addEventListener('keydown', onKeyDown, true);
    window.addEventListener('resize', onReflow);
    window.addEventListener('scroll', onReflow, true);

    return {
        dispose: () => {
            document.removeEventListener('pointerdown', onPointerDown, true);
            document.removeEventListener('keydown', onKeyDown, true);
            window.removeEventListener('resize', onReflow);
            window.removeEventListener('scroll', onReflow, true);
        }
    };
}

/* ------------------------------------------------------------------ */
/* focus & scrolling                                                   */
/* ------------------------------------------------------------------ */

export function focusEl(el) {
    el?.focus?.({ preventScroll: true });
}

/** The indeterminate state of a checkbox exists only as a DOM property, not an attribute. */
export function setIndeterminate(el, value) {
    if (el) el.indeterminate = !!value;
}

/** Scrolls the child marked data-sidx="{index}" into view. */
export function scrollItemIntoView(container, index) {
    container?.querySelector(`[data-sidx="${index}"]`)?.scrollIntoView({ block: 'nearest' });
}

const FOCUSABLE = 'a[href],button:not([disabled]),textarea:not([disabled]),input:not([disabled]):not([type=hidden]),select:not([disabled]),[tabindex]:not([tabindex="-1"])';

export function trapFocus(el, dotnet) {
    if (!el) return noopHandle;

    const previous = document.activeElement;
    const items = () => Array.from(el.querySelectorAll(FOCUSABLE)).filter(n => n.offsetParent !== null);

    const onKey = (e) => {
        if (e.key === 'Escape') {
            safeInvoke(dotnet, 'OnEscapeAsync');
            return;
        }
        if (e.key !== 'Tab') return;

        const list = items();
        if (list.length === 0) { e.preventDefault(); return; }

        const first = list[0];
        const last = list[list.length - 1];

        if (!el.contains(document.activeElement)) {
            e.preventDefault();
            first.focus();
        } else if (e.shiftKey && document.activeElement === first) {
            e.preventDefault();
            last.focus();
        } else if (!e.shiftKey && document.activeElement === last) {
            e.preventDefault();
            first.focus();
        }
    };

    el.addEventListener('keydown', onKey);
    (items()[0] ?? el).focus({ preventScroll: true });

    return {
        dispose: () => {
            el.removeEventListener('keydown', onKey);
            try { previous?.focus?.({ preventScroll: true }); } catch { }
        }
    };
}

// nested overlays (modal over drawer) share one lock
let scrollLocks = 0;
let savedOverflow = '';
let savedPadding = '';

export function lockScroll() {
    if (scrollLocks++ === 0) {
        const scrollbar = window.innerWidth - document.documentElement.clientWidth;
        savedOverflow = document.body.style.overflow;
        savedPadding = document.body.style.paddingRight;
        document.body.style.overflow = 'hidden';
        if (scrollbar > 0) document.body.style.paddingRight = `${scrollbar}px`;
    }

    let released = false;
    return {
        dispose: () => {
            if (released) return;
            released = true;
            if (--scrollLocks === 0) {
                document.body.style.overflow = savedOverflow;
                document.body.style.paddingRight = savedPadding;
            }
        }
    };
}

/* ------------------------------------------------------------------ */
/* portal                                                              */
/* ------------------------------------------------------------------ */

/**
 * Moves an element to <body> so it escapes clipping/stacking contexts.
 * On dispose the element is put back (restore = true) or removed (restore = false,
 * for content that Blazor is about to drop anyway).
 */
export function portal(el, restore = true) {
    if (!el || el.parentElement === document.body) return noopHandle;

    const home = el.parentElement;
    const next = el.nextSibling;
    document.body.appendChild(el);

    return {
        dispose: () => {
            try {
                if (restore && home?.isConnected) {
                    home.insertBefore(el, next?.parentElement === home ? next : null);
                } else {
                    el.remove();
                }
            } catch {
                el.remove();
            }
        }
    };
}

/* ------------------------------------------------------------------ */
/* theme & palette                                                     */
/* ------------------------------------------------------------------ */

const resolveTheme = (theme) => theme === 'auto' ? getSystemTheme() : theme;

export function getSystemTheme() {
    return window.matchMedia('(prefers-color-scheme: light)').matches ? 'light' : 'dark';
}

/** Applies a theme ("dark" | "light" | "auto"); persists it when persist is true. */
export function setTheme(theme, persist = true) {
    document.documentElement.setAttribute('data-solly-theme', resolveTheme(theme));
    if (!persist) return;
    try { localStorage.setItem(THEME_KEY, theme); } catch { }
}

export function getStoredTheme() {
    try { return localStorage.getItem(THEME_KEY); } catch { return null; }
}

export function setPalette(h, s, l, persist = true) {
    const root = document.documentElement.style;
    root.setProperty('--s-h', String(h));
    root.setProperty('--s-s', `${s}%`);
    root.setProperty('--s-l', `${l}%`);
    if (!persist) return;
    try { localStorage.setItem(PALETTE_KEY, JSON.stringify([h, s, l])); } catch { }
}

export function getStoredPalette() {
    try {
        const raw = localStorage.getItem(PALETTE_KEY);
        const value = raw ? JSON.parse(raw) : null;
        return Array.isArray(value) && value.length === 3 ? value : null;
    } catch {
        return null;
    }
}

/* ------------------------------------------------------------------ */
/* behaviours                                                          */
/* ------------------------------------------------------------------ */

export function autoGrow(el) {
    if (!el) return noopHandle;
    const resize = () => {
        el.style.height = 'auto';
        el.style.height = `${el.scrollHeight}px`;
    };
    resize();
    el.addEventListener('input', resize);
    return { dispose: () => el.removeEventListener('input', resize) };
}

const SCROLL_KEYS = new Set(['ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight', 'PageUp', 'PageDown', 'Home', 'End', ' ']);

/**
 * Stops keys that a widget handles itself (arrows, Space, Home/End…) from also scrolling the page.
 * A page scroll would close an open dropdown, so a combobox could never be used from the keyboard.
 * Blazor's @onkeydown:preventDefault can't do this: it applies to every key, Tab included.
 */
export function preventScrollKeys(el) {
    if (!el) return noopHandle;
    const onKey = (e) => {
        if (!SCROLL_KEYS.has(e.key) || e.altKey || e.ctrlKey || e.metaKey) return;
        // Space on a nested button or field keeps its native meaning (click, typing)
        if (e.key === ' ' && e.target !== el && e.target.closest?.('button,a,input,textarea,select,[contenteditable]')) return;
        e.preventDefault();
    };
    el.addEventListener('keydown', onKey);
    return { dispose: () => el.removeEventListener('keydown', onKey) };
}

/** combo: e.g. "mod+k" — mod is Ctrl on Windows/Linux and Cmd on macOS. */
export function registerHotkey(dotnet, combo) {
    const parts = combo.toLowerCase().split('+').map(p => p.trim());
    const key = parts[parts.length - 1];
    const needMod = parts.includes('mod') || parts.includes('ctrl') || parts.includes('meta');
    const needShift = parts.includes('shift');
    const needAlt = parts.includes('alt');

    const handler = (e) => {
        if (needMod !== (e.metaKey || e.ctrlKey)) return;
        if (needShift !== e.shiftKey) return;
        if (needAlt !== e.altKey) return;
        if (e.key?.toLowerCase() !== key) return;
        e.preventDefault();
        safeInvoke(dotnet, 'OnHotkeyAsync');
    };

    document.addEventListener('keydown', handler);
    return { dispose: () => document.removeEventListener('keydown', handler) };
}

/** Reports normalized pointer coordinates (0..1) over a 2D field while dragging. */
export function colorField(el, dotnet) {
    if (!el) return noopHandle;
    let dragging = false;

    const report = (e) => {
        const r = el.getBoundingClientRect();
        const x = clamp((e.clientX - r.left) / r.width, 0, 1);
        const y = clamp((e.clientY - r.top) / r.height, 0, 1);
        safeInvoke(dotnet, 'OnPickAsync', x, y);
    };

    const down = (e) => { dragging = true; report(e); e.preventDefault(); };
    const move = (e) => { if (dragging) report(e); };
    const up = () => { dragging = false; };

    el.addEventListener('pointerdown', down);
    window.addEventListener('pointermove', move);
    window.addEventListener('pointerup', up);

    return {
        dispose: () => {
            el.removeEventListener('pointerdown', down);
            window.removeEventListener('pointermove', move);
            window.removeEventListener('pointerup', up);
        }
    };
}

/**
 * Drag-to-resize. While dragging the first pane is resized directly in the DOM
 * (no .NET round-trip per frame); .NET is notified once on release.
 */
export function splitter(handleEl, containerEl, paneEl, dotnet, vertical, min, max) {
    if (!handleEl || !containerEl || !paneEl) return noopHandle;
    let dragging = false;
    let size = 0;

    const onDown = (e) => {
        dragging = true;
        document.body.style.cursor = vertical ? 'row-resize' : 'col-resize';
        document.body.style.userSelect = 'none';
        e.preventDefault();
    };

    const onMove = (e) => {
        if (!dragging) return;
        const r = containerEl.getBoundingClientRect();
        size = clamp(vertical ? e.clientY - r.top : e.clientX - r.left, min, max);
        paneEl.style[vertical ? 'height' : 'width'] = `${size}px`;
    };

    const onUp = () => {
        if (!dragging) return;
        dragging = false;
        document.body.style.cursor = '';
        document.body.style.userSelect = '';
        safeInvoke(dotnet, 'OnResizedAsync', size);
    };

    handleEl.addEventListener('pointerdown', onDown);
    window.addEventListener('pointermove', onMove);
    window.addEventListener('pointerup', onUp);

    return {
        dispose: () => {
            handleEl.removeEventListener('pointerdown', onDown);
            window.removeEventListener('pointermove', onMove);
            window.removeEventListener('pointerup', onUp);
            document.body.style.cursor = '';
            document.body.style.userSelect = '';
        }
    };
}

/** Horizontal swipe detection; reports "left" or "right". */
export function swipe(el, dotnet, threshold = 50) {
    if (!el) return noopHandle;
    let startX = 0, startY = 0, tracking = false;

    const down = (e) => { startX = e.clientX; startY = e.clientY; tracking = true; };
    const up = (e) => {
        if (!tracking) return;
        tracking = false;
        const dx = e.clientX - startX;
        const dy = e.clientY - startY;
        if (Math.abs(dx) > threshold && Math.abs(dx) > Math.abs(dy)) {
            safeInvoke(dotnet, 'OnSwipeAsync', dx < 0 ? 'left' : 'right');
        }
    };

    el.addEventListener('pointerdown', down);
    el.addEventListener('pointerup', up);
    return {
        dispose: () => {
            el.removeEventListener('pointerdown', down);
            el.removeEventListener('pointerup', up);
        }
    };
}
