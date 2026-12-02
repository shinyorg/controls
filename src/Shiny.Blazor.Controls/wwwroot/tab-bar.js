// Scroll-driven hiding for ShinyTabBar.
//
// The whole thing stays in the browser: each scroll frame only flips a data attribute on the bar, and
// the stylesheet does the animating. No .NET round trip per scroll, and because Blazor never renders
// data-scroll-hidden it never overwrites it on the next render.
const states = new WeakMap();

export function attach(root, selector, threshold) {
    detach(root);

    const target = resolveTarget(root, selector);
    const isWindow = target === window;
    const read = isWindow
        ? () => window.scrollY || document.documentElement.scrollTop || 0
        : () => target.scrollTop;

    const state = { target, threshold: threshold > 0 ? threshold : 0, last: read(), travel: 0, frame: 0 };

    const track = () => {
        state.frame = 0;
        const offset = read();
        const delta = offset - state.last;
        state.last = offset;

        // at (or bounced past) the top there is nothing above to read, so the chrome comes back
        if (offset <= 0) {
            state.travel = 0;
            setHidden(root, false);
            return;
        }

        // travel resets when the direction flips, so the threshold is measured from the turn
        if (delta === 0 || Math.sign(delta) !== Math.sign(state.travel))
            state.travel = 0;
        state.travel += delta;

        if (state.travel > state.threshold)
            setHidden(root, true);
        else if (state.travel < -state.threshold)
            setHidden(root, false);
    };

    state.fn = () => {
        if (!state.frame)
            state.frame = requestAnimationFrame(track);
    };
    target.addEventListener('scroll', state.fn, { passive: true });
    states.set(root, state);
}

// A new tab starts with its chrome showing, whatever the last one was scrolled to.
export function reset(root) {
    const state = states.get(root);
    if (state)
        state.travel = 0;
    setHidden(root, false);
}

export function detach(root) {
    const state = states.get(root);
    if (!state) return;
    state.target.removeEventListener('scroll', state.fn);
    if (state.frame) cancelAnimationFrame(state.frame);
    states.delete(root);
    setHidden(root, false);
}

function setHidden(root, hidden) {
    if (hidden === root.hasAttribute('data-scroll-hidden')) return;
    if (hidden) {
        root.setAttribute('data-scroll-hidden', '');
        // a focused tab inside a bar that has gone would leave the keyboard focus somewhere invisible
        if (root.contains(document.activeElement))
            document.activeElement.blur();
    } else {
        root.removeAttribute('data-scroll-hidden');
    }
}

// An explicit selector wins; otherwise the nearest scrolling ancestor; otherwise the window.
function resolveTarget(root, selector) {
    if (selector) {
        const found = document.querySelector(selector);
        if (found) return found;
    }
    for (let el = root.parentElement; el && el !== document.body && el !== document.documentElement; el = el.parentElement) {
        const overflow = getComputedStyle(el).overflowY;
        if (overflow === 'auto' || overflow === 'scroll' || overflow === 'overlay')
            return el;
    }
    return window;
}
