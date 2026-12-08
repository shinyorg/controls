// Shiny Controls - the glass runtime.
//
// shiny-material.css paints a glass surface on its own: blur, saturation, tint, specular rim. This
// module adds the parts that need geometry or input:
//
//   * refraction - a per-element SVG displacement map (rounded-rect edge normals, regenerated on
//     ResizeObserver) referenced from backdrop-filter. Chromium only: Safari and Firefox do not apply
//     url() filters in backdrop-filter, so they keep blur + specular, which is the documented fallback.
//   * pointer-tracked specular - --shiny-glass-light-x/y follow the pointer over the surface.
//   * press / stretch - [data-shiny-glass-interactive] swells on a spring when pressed and leans
//     toward a drag.
//   * attachLens() - a glass lens that travels to the selected item of a tab bar or segmented control.
//
// Everything is driven by the theme: a surface whose recipe has refraction 0 gets no filter, specular
// 0 gets no pointer tracking, and a theme whose control material is solid gets no lens. Under
// prefers-reduced-motion springs jump straight to their target. Safe to import anywhere (Server,
// WebAssembly, Hybrid, prerendering): nothing runs at import time and every entry point is guarded.

const hasDom = typeof window !== 'undefined' && typeof document !== 'undefined';

const ROLES = ['bar', 'sheet', 'popover', 'card', 'control', 'scrim'];
const SELECTOR = '[data-shiny-material], ' + ROLES.map(r => `.shiny-material-${r}`).join(', ');
const SVG_NS = 'http://www.w3.org/2000/svg';

const surfaces = new Map();     // element -> record
let started = false;
let lensSupport = null;
let defs = null;
let nextId = 1;
let docObserver = null;
let themeObserver = null;
let refreshQueued = false;

// ---------------------------------------------------------------------------------------------
// feature probes
// ---------------------------------------------------------------------------------------------

function reducedMotion() {
    return hasDom && !!window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
}

function reducedTransparency() {
    return hasDom && !!window.matchMedia && window.matchMedia('(prefers-reduced-transparency: reduce)').matches;
}

/** True where backdrop-filter honours an SVG filter reference - today, Chromium only. */
export function supportsLensing() {
    if (lensSupport !== null)
        return lensSupport;

    lensSupport = false;
    if (!hasDom)
        return lensSupport;

    try {
        const parses = !!(window.CSS && CSS.supports && CSS.supports('backdrop-filter', 'url(#a)'));
        const brands = (navigator.userAgentData && navigator.userAgentData.brands) || [];
        const chromium = brands.some(b => /Chromium|Google Chrome|Microsoft Edge|Opera/i.test(b.brand));
        lensSupport = parses && chromium;
    }
    catch {
        lensSupport = false;
    }

    return lensSupport;
}

// ---------------------------------------------------------------------------------------------
// reading the theme
// ---------------------------------------------------------------------------------------------

function roleOf(el) {
    const attr = el.getAttribute('data-shiny-material');
    if (attr)
        return attr;

    return ROLES.find(r => el.classList.contains(`shiny-material-${r}`)) || null;
}

function readNumber(style, name) {
    const value = parseFloat(style.getPropertyValue(name));
    return Number.isFinite(value) ? value : 0;
}

function readRecipe(el) {
    const role = roleOf(el);
    const style = getComputedStyle(el);
    const backdrop = style.getPropertyValue(`--shiny-material-${role}-backdrop`).trim();

    return {
        role,
        glass: !!backdrop && backdrop !== 'none',
        refraction: readNumber(style, `--shiny-material-${role}-refraction`),
        specular: readNumber(style, `--shiny-material-${role}-specular`),
        radius: parseFloat(style.borderTopLeftRadius) || 0
    };
}

function readSpring(el, name, fallbackK, fallbackZ) {
    const style = getComputedStyle(el);
    const k = readNumber(style, `--shiny-motion-spring-${name}-stiffness`) || fallbackK;
    const z = readNumber(style, `--shiny-motion-spring-${name}-damping`) || fallbackZ;
    return { k, z };
}

// ---------------------------------------------------------------------------------------------
// a tiny spring runner (mass 1, stiffness k, damping ratio z)
// ---------------------------------------------------------------------------------------------

function runSpring(from, to, k, z, apply, velocity = 0) {
    if (reducedMotion()) {
        apply(to);
        return { stop() { }, get value() { return to; } };
    }

    let x = from, v = velocity, last = performance.now(), frame = 0, stopped = false;
    const c = 2 * z * Math.sqrt(k);

    const step = now => {
        if (stopped)
            return;

        // sub-step for stability with stiff springs
        let dt = Math.min(0.064, (now - last) / 1000);
        last = now;
        while (dt > 0) {
            const h = Math.min(dt, 1 / 240);
            const a = -k * (x - to) - c * v;
            v += a * h;
            x += v * h;
            dt -= h;
        }

        if (Math.abs(v) < 0.0005 && Math.abs(x - to) < 0.0005) {
            x = to;
            apply(x);
            return;
        }

        apply(x);
        frame = requestAnimationFrame(step);
    };

    frame = requestAnimationFrame(step);
    return {
        stop() { stopped = true; cancelAnimationFrame(frame); },
        get value() { return x; },
        get velocity() { return v; }
    };
}

// ---------------------------------------------------------------------------------------------
// refraction map
// ---------------------------------------------------------------------------------------------

function ensureDefs() {
    if (defs && defs.isConnected)
        return defs;

    const svg = document.createElementNS(SVG_NS, 'svg');
    svg.setAttribute('aria-hidden', 'true');
    svg.setAttribute('width', '0');
    svg.setAttribute('height', '0');
    svg.style.cssText = 'position:absolute;width:0;height:0;overflow:hidden;pointer-events:none';
    svg.setAttribute('data-shiny-glass-defs', '');
    defs = document.createElementNS(SVG_NS, 'defs');
    svg.appendChild(defs);
    document.body.appendChild(svg);
    return defs;
}

/**
 * A displacement map for a w x h rounded rectangle: neutral (128,128) in the middle, and within the
 * bezel band the backdrop is sampled from further inside along the edge normal, strongest at the
 * edge - which is what makes the edge read as a convex lens bending the light.
 */
export function buildDisplacementMap(w, h, radius, bezel) {
    const scale = Math.min(1, 192 / Math.max(w, h, 1));
    const cw = Math.max(8, Math.round(w * scale));
    const ch = Math.max(8, Math.round(h * scale));
    const canvas = document.createElement('canvas');
    canvas.width = cw;
    canvas.height = ch;
    const ctx = canvas.getContext('2d');
    const image = ctx.createImageData(cw, ch);
    const data = image.data;

    const r = Math.min(radius, w / 2, h / 2);
    const hw = w / 2, hh = h / 2;

    for (let y = 0; y < ch; y++) {
        for (let x = 0; x < cw; x++) {
            const px = (x + 0.5) / scale - hw;
            const py = (y + 0.5) / scale - hh;
            const qx = Math.abs(px) - (hw - r);
            const qy = Math.abs(py) - (hh - r);

            const outside = Math.hypot(Math.max(qx, 0), Math.max(qy, 0));
            const inside = Math.min(Math.max(qx, qy), 0);
            const depth = -(outside + inside - r);     // distance in from the edge

            let nx = 0, ny = 0, mag = 0;
            if (depth >= 0 && depth < bezel) {
                const t = 1 - depth / bezel;
                mag = t * t;

                if (qx > 0 && qy > 0) {
                    const len = Math.hypot(qx, qy) || 1;
                    nx = qx / len;
                    ny = qy / len;
                }
                else if (qx > qy) {
                    nx = 1;
                }
                else {
                    ny = 1;
                }

                nx *= Math.sign(px) || 1;
                ny *= Math.sign(py) || 1;
            }

            const i = (y * cw + x) * 4;
            data[i] = Math.round(128 - nx * mag * 127);
            data[i + 1] = Math.round(128 - ny * mag * 127);
            data[i + 2] = 128;
            data[i + 3] = 255;
        }
    }

    ctx.putImageData(image, 0, 0);
    return canvas.toDataURL();
}

function applyLens(record) {
    const el = record.el;
    const { width, height } = el.getBoundingClientRect();

    if (width < 4 || height < 4) {
        removeLens(record);
        return;
    }

    const radius = record.recipe.radius;
    const bezel = Math.max(6, Math.min(28, Math.min(width, height) * 0.25));
    const strength = Math.max(0, Math.min(1, record.recipe.refraction)) * Math.min(48, bezel * 1.4);

    const host = ensureDefs();
    if (!record.filter) {
        record.filterId = `shiny-glass-lens-${nextId++}`;
        record.filter = document.createElementNS(SVG_NS, 'filter');
        record.filter.setAttribute('id', record.filterId);
        record.filter.setAttribute('filterUnits', 'userSpaceOnUse');
        record.filter.setAttribute('color-interpolation-filters', 'sRGB');
        record.image = document.createElementNS(SVG_NS, 'feImage');
        record.image.setAttribute('result', 'map');
        record.image.setAttribute('preserveAspectRatio', 'none');
        record.displace = document.createElementNS(SVG_NS, 'feDisplacementMap');
        record.displace.setAttribute('in', 'SourceGraphic');
        record.displace.setAttribute('in2', 'map');
        record.displace.setAttribute('xChannelSelector', 'R');
        record.displace.setAttribute('yChannelSelector', 'G');
        record.filter.append(record.image, record.displace);
        host.appendChild(record.filter);
    }

    for (const [name, value] of [['x', 0], ['y', 0], ['width', width], ['height', height]]) {
        record.filter.setAttribute(name, String(value));
        record.image.setAttribute(name, String(value));
    }

    record.image.setAttribute('href', buildDisplacementMap(width, height, radius, bezel));
    record.displace.setAttribute('scale', strength.toFixed(1));

    el.style.setProperty('--shiny-glass-lens', `url(#${record.filterId})`);
    el.setAttribute('data-shiny-glass-lens', '');
}

function removeLens(record) {
    record.filter?.remove();
    record.filter = null;
    record.el.style.removeProperty('--shiny-glass-lens');
    record.el.removeAttribute('data-shiny-glass-lens');
}

// ---------------------------------------------------------------------------------------------
// surfaces
// ---------------------------------------------------------------------------------------------

function onPointerMove(record, e) {
    if (record.lightFrame)
        return;

    record.lightFrame = requestAnimationFrame(() => {
        record.lightFrame = 0;
        const rect = record.el.getBoundingClientRect();
        if (rect.width === 0 || rect.height === 0)
            return;

        const x = Math.max(0, Math.min(100, ((e.clientX - rect.left) / rect.width) * 100));
        const y = Math.max(0, Math.min(100, ((e.clientY - rect.top) / rect.height) * 100));
        record.el.style.setProperty('--shiny-glass-light-x', `${x.toFixed(1)}%`);
        record.el.style.setProperty('--shiny-glass-light-y', `${y.toFixed(1)}%`);

        if (record.pressed && record.origin) {
            const limit = 4;
            const dx = Math.max(-limit, Math.min(limit, (e.clientX - record.origin.x) * 0.08));
            const dy = Math.max(-limit, Math.min(limit, (e.clientY - record.origin.y) * 0.08));
            record.el.style.translate = `${dx.toFixed(2)}px ${dy.toFixed(2)}px`;
            record.stretch = { x: dx, y: dy };
        }
    });
}

function onPointerLeave(record) {
    record.el.style.removeProperty('--shiny-glass-light-x');
    record.el.style.removeProperty('--shiny-glass-light-y');
}

function press(record, down, e) {
    record.pressed = down;
    record.origin = down && e ? { x: e.clientX, y: e.clientY } : null;
    const { k, z } = readSpring(record.el, 'glass-press', 500, 0.55);
    const from = record.pressSpring ? record.pressSpring.value : (down ? 0 : 1);
    record.pressSpring?.stop();
    record.pressSpring = runSpring(from, down ? 1 : 0, k, z, v => record.el.style.setProperty('--shiny-glass-press', v.toFixed(4)));

    if (!down && record.stretch) {
        const start = record.stretch;
        record.stretch = null;
        record.stretchSpring?.stop();
        record.stretchSpring = runSpring(1, 0, k, z, t => {
            record.el.style.translate = t === 0 ? '' : `${(start.x * t).toFixed(2)}px ${(start.y * t).toFixed(2)}px`;
        });
    }
}

function wire(record) {
    const { el } = record;
    const wantsLight = record.recipe.glass && record.recipe.specular > 0 && !reducedTransparency();
    const wantsPress = el.hasAttribute('data-shiny-glass-interactive') && record.recipe.glass;

    if (wantsLight && !record.light) {
        record.light = {
            move: e => onPointerMove(record, e),
            leave: () => onPointerLeave(record)
        };
        el.addEventListener('pointermove', record.light.move, { passive: true });
        el.addEventListener('pointerleave', record.light.leave, { passive: true });
    }
    else if (!wantsLight && record.light) {
        el.removeEventListener('pointermove', record.light.move);
        el.removeEventListener('pointerleave', record.light.leave);
        onPointerLeave(record);
        record.light = null;
    }

    if (wantsPress && !record.press) {
        record.press = {
            down: e => press(record, true, e),
            up: () => record.pressed && press(record, false),
            move: e => record.pressed && onPointerMove(record, e)
        };
        el.addEventListener('pointerdown', record.press.down, { passive: true });
        el.addEventListener('pointermove', record.press.move, { passive: true });
        window.addEventListener('pointerup', record.press.up, { passive: true });
        window.addEventListener('pointercancel', record.press.up, { passive: true });
    }
    else if (!wantsPress && record.press) {
        unwirePress(record);
    }

    const wantsLens = record.recipe.glass && record.recipe.refraction > 0 && supportsLensing() && !reducedTransparency();
    if (wantsLens) {
        if (!record.resize) {
            let timer = 0;
            record.resize = new ResizeObserver(() => {
                // a lens tracking a moving selection resizes every frame; regenerate once it settles
                clearTimeout(timer);
                timer = setTimeout(() => applyLens(record), record.filter ? 80 : 0);
            });
            record.resize.observe(el);
        }

        applyLens(record);
    }
    else {
        record.resize?.disconnect();
        record.resize = null;
        removeLens(record);
    }
}

function unwirePress(record) {
    const { el } = record;
    el.removeEventListener('pointerdown', record.press.down);
    el.removeEventListener('pointermove', record.press.move);
    window.removeEventListener('pointerup', record.press.up);
    window.removeEventListener('pointercancel', record.press.up);
    record.pressSpring?.stop();
    record.stretchSpring?.stop();
    el.style.removeProperty('--shiny-glass-press');
    el.style.translate = '';
    record.press = null;
}

/** Starts glass behaviour on one element (idempotent). */
export function attach(el) {
    if (!hasDom || !el || !el.isConnected || !roleOf(el))
        return;

    let record = surfaces.get(el);
    if (!record) {
        record = { el, recipe: null };
        surfaces.set(el, record);
    }

    try {
        record.recipe = readRecipe(el);
        wire(record);
    }
    catch {
        // a surface that cannot be measured simply stays CSS-only glass
    }
}

/** Stops glass behaviour on one element and removes everything glass.js added to it. */
export function detach(el) {
    const record = surfaces.get(el);
    if (!record)
        return;

    surfaces.delete(el);
    try {
        if (record.light) {
            el.removeEventListener('pointermove', record.light.move);
            el.removeEventListener('pointerleave', record.light.leave);
            onPointerLeave(record);
        }

        if (record.press)
            unwirePress(record);

        record.resize?.disconnect();
        if (record.lightFrame)
            cancelAnimationFrame(record.lightFrame);

        removeLens(record);
    }
    catch {
    }
}

/** Re-reads every surface's recipe - after a theme, scheme or pack switch. */
export function refresh() {
    for (const [el, record] of [...surfaces]) {
        if (!el.isConnected) {
            detach(el);
        }
        else {
            attach(el);
        }
    }

    for (const lens of lenses.values())
        lens.refresh();
}

function queueRefresh() {
    if (refreshQueued)
        return;

    refreshQueued = true;
    requestAnimationFrame(() => requestAnimationFrame(() => {
        refreshQueued = false;
        refresh();
    }));
}

function scan(root) {
    if (root.nodeType !== 1)
        return;

    if (root.matches(SELECTOR))
        attach(root);

    root.querySelectorAll(SELECTOR).forEach(attach);
}

/**
 * Watches the document for material surfaces and theme changes. ShinyThemeHost calls this once; it is
 * idempotent, and an app without the host can call it itself.
 */
export function start() {
    if (!hasDom || started)
        return;

    started = true;
    scan(document.body);

    docObserver = new MutationObserver(records => {
        for (const record of records) {
            record.addedNodes.forEach(node => scan(node));
            record.removedNodes.forEach(node => {
                if (node.nodeType !== 1)
                    return;

                if (surfaces.has(node))
                    detach(node);

                node.querySelectorAll?.(SELECTOR).forEach(detach);
            });

            if (record.type === 'attributes' && record.target.nodeType === 1)
                attach(record.target);
        }
    });
    docObserver.observe(document.body, {
        childList: true,
        subtree: true,
        attributes: true,
        attributeFilter: ['data-shiny-material', 'data-shiny-glass-interactive']
    });

    // Theme switches: a pack <link> added or removed, the seeded scheme <style>, a class on <html>.
    themeObserver = new MutationObserver(records => {
        for (const record of records) {
            record.addedNodes.forEach(node => {
                if (node.tagName === 'LINK')
                    node.addEventListener('load', queueRefresh, { once: true });
            });
        }

        queueRefresh();
    });
    themeObserver.observe(document.head, { childList: true, subtree: true, characterData: true });
    themeObserver.observe(document.documentElement, { attributes: true, attributeFilter: ['class', 'style'] });

    for (const query of ['(prefers-reduced-motion: reduce)', '(prefers-reduced-transparency: reduce)', '(prefers-contrast: more)', '(prefers-color-scheme: dark)']) {
        window.matchMedia?.(query).addEventListener?.('change', queueRefresh);
    }
}

/** Stops watching and strips glass.js's additions from every surface. */
export function stop() {
    if (!started)
        return;

    started = false;
    docObserver?.disconnect();
    themeObserver?.disconnect();
    for (const el of [...surfaces.keys()])
        detach(el);
}

// ---------------------------------------------------------------------------------------------
// the travelling selection lens
// ---------------------------------------------------------------------------------------------

const lenses = new Map();

/**
 * Adds a glass lens to `container` that springs to whichever element matches `options.selected`
 * (default: [aria-selected="true"], [aria-pressed="true"], [aria-checked="true"], .selected).
 * Active only while the theme's control material is glass - in a solid theme it removes itself and
 * the control keeps painting its own selection. Returns a handle id for detachLens().
 */
export function attachLens(container, options) {
    if (!hasDom || !container)
        return 0;

    const opts = Object.assign({
        selected: '[aria-selected="true"], [aria-pressed="true"], [aria-checked="true"], .selected, .active',
        inset: 0,
        material: 'control'
    }, options || {});

    const id = nextId++;
    let lens = null;
    let current = null;      // {x,y,w,h}
    let spring = null;
    let enabled = false;

    const target = () => {
        const selected = container.querySelector(opts.selected);
        if (!selected)
            return null;

        const host = container.getBoundingClientRect();
        const rect = selected.getBoundingClientRect();
        return {
            x: rect.left - host.left + container.scrollLeft + opts.inset,
            y: rect.top - host.top + container.scrollTop + opts.inset,
            w: Math.max(0, rect.width - opts.inset * 2),
            h: Math.max(0, rect.height - opts.inset * 2)
        };
    };

    const paint = r => {
        lens.style.transform = `translate(${r.x}px, ${r.y}px)`;
        lens.style.width = `${r.w}px`;
        lens.style.height = `${r.h}px`;
    };

    const move = animate => {
        if (!enabled)
            return;

        const to = target();
        if (!to) {
            lens.style.opacity = '0';
            return;
        }

        lens.style.opacity = '';
        if (!current || !animate || reducedMotion()) {
            spring?.stop();
            current = to;
            paint(to);
            return;
        }

        const from = { ...current };
        if (from.x === to.x && from.y === to.y && from.w === to.w && from.h === to.h)
            return;

        const { k, z } = readSpring(container, 'glass-morph', 300, 0.7);
        spring?.stop();
        spring = runSpring(0, 1, k, z, t => {
            current = {
                x: from.x + (to.x - from.x) * t,
                y: from.y + (to.y - from.y) * t,
                // the lens stretches toward where it is going, then settles: Apple's lens travel
                w: Math.max(0, from.w + (to.w - from.w) * t + Math.sin(Math.min(1, t) * Math.PI) * Math.abs(to.x - from.x) * 0.12),
                h: from.h + (to.h - from.h) * t
            };
            paint(current);
        });
    };

    const enable = () => {
        if (enabled)
            return;

        enabled = true;
        if (getComputedStyle(container).position === 'static')
            container.style.position = 'relative';

        container.classList.add('shiny-glass-lens-host');
        lens = document.createElement('div');
        lens.className = 'shiny-glass-lens';
        lens.setAttribute('aria-hidden', 'true');
        lens.setAttribute('data-shiny-material', opts.material);
        container.prepend(lens);
        current = null;
        move(false);
    };

    const disable = () => {
        if (!enabled)
            return;

        enabled = false;
        spring?.stop();
        lens?.remove();
        lens = null;
        container.classList.remove('shiny-glass-lens-host');
    };

    const refreshLens = () => {
        try {
            const backdrop = getComputedStyle(container).getPropertyValue(`--shiny-material-${opts.material}-backdrop`).trim();
            const glass = !!backdrop && backdrop !== 'none' && !reducedTransparency();
            if (glass)
                enable();
            else
                disable();

            move(false);
        }
        catch {
        }
    };

    let queued = false;
    const schedule = () => {
        if (queued)
            return;

        queued = true;
        requestAnimationFrame(() => {
            queued = false;
            move(true);
        });
    };

    const mutations = new MutationObserver(records => {
        // ignore our own lens moving
        if (records.every(r => r.target === lens))
            return;

        schedule();
    });
    mutations.observe(container, {
        subtree: true,
        childList: true,
        attributes: true,
        attributeFilter: ['class', 'aria-selected', 'aria-pressed', 'aria-checked']
    });

    const resize = new ResizeObserver(() => move(false));
    resize.observe(container);

    lenses.set(id, {
        refresh: refreshLens,
        dispose() {
            mutations.disconnect();
            resize.disconnect();
            disable();
        }
    });

    refreshLens();
    return id;
}

export function detachLens(id) {
    const lens = lenses.get(id);
    if (!lens)
        return;

    lenses.delete(id);
    lens.dispose();
}

/** Re-evaluates one lens (after the caller changed the selection outside of the DOM attributes). */
export function updateLens(id) {
    lenses.get(id)?.refresh();
}
