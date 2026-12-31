(function () {
    "use strict";
    let cursorEl = null;
    let cx = null;
    let cy = null;
    let cursorVisible = false;
    let vx = 0;
    let vy = 0;
    let sens = 1.0;
    let autoHide = true;
    let rafId = 0;
    let lastTs = 0;
    let hideTimer = 0;
    let heldButtons = 0;
    let downHtmlTarget = null;
    let moveX = 0;
    let moveY = 0;
    let moveTimer = 0;
    let padMoved = false;
    const MOVE_REPEAT_MS = 250;
    function player() {
        return document.querySelector("ruffle-player");
    }
    function canvas() {
        const p = player();
        return p && p.shadowRoot ? p.shadowRoot.querySelector("canvas") : null;
    }
    function callSwf(fn, ...args) {
        try {
            const p = player();
            if (!p || typeof p.ruffle !== "function") return null;
            return p.ruffle().callExternalInterface(fn, ...args);
        } catch (e) {
            return null;
        }
    }
    function ensureCursor() {
        if (cursorEl) return cursorEl;
        const el = document.createElement("div");
        el.id = "mvs-pad-cursor";
        el.setAttribute("aria-hidden", "true");
        el.style.cssText =
            "position:fixed;left:0;top:0;width:24px;height:26px;pointer-events:none;z-index:9999;" +
            "display:none;will-change:transform;filter:drop-shadow(0 1px 3px rgba(0,0,0,0.85));";
        el.innerHTML =
            '<svg width="22" height="24" viewBox="0 0 22 24" xmlns="http://www.w3.org/2000/svg">' +
            '<path d="M2 2 L2 19 L7 14.5 L11 22 L13.8 20.6 L9.8 13 L16.5 13 Z" ' +
            'fill="#F7C948" stroke="#1E1408" stroke-width="1.8" stroke-linejoin="round"/></svg>';
        document.body.appendChild(el);
        cursorEl = el;
        return el;
    }
    function viewportBounds() {
        const c = canvas();
        const r = c ? c.getBoundingClientRect() : null;
        const w = Number.isFinite(window.innerWidth) && window.innerWidth > 0
            ? window.innerWidth
            : (r && r.width > 0 ? r.left + r.width : 960);
        const h = Number.isFinite(window.innerHeight) && window.innerHeight > 0
            ? window.innerHeight
            : (r && r.height > 0 ? r.top + r.height : 550);
        return { w, h, r };
    }
    function initCoordsIfUnset() {
        if (Number.isFinite(cx) && Number.isFinite(cy)) return;
        const { w, h, r } = viewportBounds();
        if (r && r.width > 0 && r.height > 0) {
            cx = r.left + r.width / 2;
            cy = r.top + r.height / 2;
            return;
        }
        cx = w / 2;
        cy = h / 2;
    }
    function clampCoords() {
        initCoordsIfUnset();
        const { w, h } = viewportBounds();
        const maxW = Math.max(1, w - 2);
        const maxH = Math.max(1, h - 2);
        cx = Math.max(1, Math.min(maxW, cx));
        cy = Math.max(1, Math.min(maxH, cy));
    }
    function showCursor() {
        clampCoords();
        const el = ensureCursor();
        el.style.transform = `translate3d(${Math.round(cx)}px, ${Math.round(cy)}px, 0)`;
        el.style.display = "block";
        cursorVisible = true;
        scheduleAutoHide();
    }
    function hideCursor() {
        if (hideTimer) {
            clearTimeout(hideTimer);
            hideTimer = 0;
        }
        cursorVisible = false;
        if (cursorEl) cursorEl.style.display = "none";
    }
    function scheduleAutoHide() {
        if (hideTimer) {
            clearTimeout(hideTimer);
            hideTimer = 0;
        }
        if (!autoHide || vx !== 0 || vy !== 0 || heldButtons !== 0) return;
        hideTimer = setTimeout(() => {
            if (vx === 0 && vy === 0 && heldButtons === 0) hideCursor();
        }, 4500);
    }
    function stopRaf() {
        if (rafId) {
            cancelAnimationFrame(rafId);
            rafId = 0;
        }
        lastTs = 0;
    }
    function hitElement(x, y) {
        const el = document.elementFromPoint(x, y);
        const p = player();
        if (el === p) {
            return { isCanvas: true, el: canvas() || p };
        }
        return { isCanvas: false, el };
    }
    function dispatchCanvasPointer(c, type, x, y, button, buttons) {
        if (!c) return;
        const ev = new PointerEvent(type, {
            bubbles: true,
            cancelable: true,
            composed: true,
            clientX: x,
            clientY: y,
            pointerId: 1,
            pointerType: "mouse",
            isPrimary: true,
            button,
            buttons,
        });
        const r = c.getBoundingClientRect();
        Object.defineProperty(ev, "offsetX", { value: x - r.left - c.clientLeft });
        Object.defineProperty(ev, "offsetY", { value: y - r.top - c.clientTop });
        c.dispatchEvent(ev);
    }
    function dispatchHover() {
        const hit = hitElement(cx, cy);
        if (hit.isCanvas && hit.el) {
            dispatchCanvasPointer(hit.el, "pointermove", cx, cy, -1, heldButtons);
        } else if (hit.el) {
            hit.el.dispatchEvent(new PointerEvent("pointermove", {
                bubbles: true, cancelable: true, clientX: cx, clientY: cy,
                pointerId: 1, pointerType: "mouse", isPrimary: true, button: -1, buttons: heldButtons
            }));
        }
    }
    function tickCursor(ts) {
        rafId = 0;
        if (vx === 0 && vy === 0) {
            lastTs = 0;
            scheduleAutoHide();
            return;
        }
        const dt = lastTs > 0 ? Math.min(0.05, Math.max(0.001, (ts - lastTs) / 1000)) : (1 / 60);
        lastTs = ts;
        const speedPxPerSec = 520 * sens;
        cx += vx * speedPxPerSec * dt;
        cy += vy * speedPxPerSec * dt;
        clampCoords();
        const el = ensureCursor();
        el.style.transform = `translate3d(${Math.round(cx)}px, ${Math.round(cy)}px, 0)`;
        el.style.display = "block";
        cursorVisible = true;
        dispatchHover();
        rafId = requestAnimationFrame(tickCursor);
    }
    function stopMoveRepeat() {
        if (moveTimer) {
            clearInterval(moveTimer);
            moveTimer = 0;
        }
    }
    function setMove(x, y) {
        moveX = x;
        moveY = y;
        if (x === 0 && y === 0) {
            stopMoveRepeat();
            if (padMoved) {
                padMoved = false;
                callSwf("mvsPadMove", 0, 0);
            }
            return;
        }
        padMoved = true;
        callSwf("mvsPadMove", x, y);
        if (!moveTimer) {
            moveTimer = setInterval(() => {
                if (moveX === 0 && moveY === 0) {
                    stopMoveRepeat();
                    return;
                }
                callSwf("mvsPadMove", moveX, moveY);
            }, MOVE_REPEAT_MS);
        }
    }
    function handleCursorButton(btnIndex, down, quiet) {
        if (!quiet) showCursor();
        const isLeft = btnIndex === 0;
        const bit = isLeft ? 1 : 2;
        if (down) heldButtons |= bit;
        else heldButtons &= ~bit;
        const hit = hitElement(cx, cy);
        if (hit.isCanvas && hit.el) {
            dispatchCanvasPointer(hit.el, "pointermove", cx, cy, -1, heldButtons);
            dispatchCanvasPointer(hit.el, down ? "pointerdown" : "pointerup", cx, cy, btnIndex, heldButtons);
            if (isLeft && !down) navSwf("mvsPadTap", cx, cy);
            scheduleAutoHide();
            return;
        }
        const target = hit.el;
        if (!target) {
            downHtmlTarget = null;
            scheduleAutoHide();
            return;
        }
        const opts = {
            bubbles: true, cancelable: true, composed: true,
            clientX: cx, clientY: cy, button: btnIndex, buttons: heldButtons
        };
        target.dispatchEvent(new PointerEvent(down ? "pointerdown" : "pointerup", Object.assign({
            pointerId: 1, pointerType: "mouse", isPrimary: true
        }, opts)));
        target.dispatchEvent(new MouseEvent(down ? "mousedown" : "mouseup", opts));
        if (isLeft) {
            if (down) {
                downHtmlTarget = target;
            } else {
                if (downHtmlTarget && (downHtmlTarget === target || target.contains(downHtmlTarget) || downHtmlTarget.contains(target))) {
                    const clickable = target.closest ? (target.closest("button,a,[role=button],input,select,.t,.qk-btn") || target) : target;
                    try {
                        if (typeof clickable.click === "function") clickable.click();
                        else target.dispatchEvent(new MouseEvent("click", opts));
                    } catch (e) { }
                }
                downHtmlTarget = null;
            }
        } else if (!down) {
            target.dispatchEvent(new MouseEvent("contextmenu", opts));
        }
        scheduleAutoHide();
    }
    function handleWheel(deltaLines) {
        clampCoords();
        const hit = hitElement(cx, cy);
        if (!hit.isCanvas && hit.el) {
            let cur = hit.el;
            while (cur && cur !== document.documentElement) {
                const st = window.getComputedStyle(cur);
                const canScroll = (st.overflowY === "auto" || st.overflowY === "scroll") && cur.scrollHeight > cur.clientHeight;
                if (canScroll) {
                    cur.scrollTop += deltaLines * 32;
                    return;
                }
                cur = cur.parentElement;
            }
        }
        const c = canvas();
        if (c) {
            c.dispatchEvent(new WheelEvent("wheel", {
                bubbles: true,
                cancelable: true,
                composed: true,
                clientX: cx,
                clientY: cy,
                deltaMode: WheelEvent.DOM_DELTA_LINE,
                deltaY: deltaLines
            }));
        }
    }
    function releaseAll() {
        vx = 0;
        vy = 0;
        stopRaf();
        if (heldButtons & 1) handleCursorButton(0, false, true);
        if (heldButtons & 2) handleCursorButton(2, false, true);
        heldButtons = 0;
        downHtmlTarget = null;
        setMove(0, 0);
        if (cursorVisible) scheduleAutoHide();
    }
    let navOn = null, navPoll = 0, navRing = null, navHint = null, navRect = null, navKind = "";
    let tgt = false, flick = 0, stickDir = "", stickTimer = 0;
    function gameBox() {
        const c = canvas() || player();
        const r = c ? c.getBoundingClientRect() : null;
        if (!r || r.width < 50 || r.height < 50) return { x: 0, y: 0, w: window.innerWidth, h: window.innerHeight };
        const k = Math.min(r.width / 960, r.height / 550), w = 960 * k, h = 550 * k;
        return { x: r.left + (r.width - w) / 2, y: r.top + (r.height - h) / 2, w, h };
    }
    function htmlPanel() {
        const list = document.querySelectorAll(".qk,.gopt,.lo");
        for (const el of list) {
            if (el.style.display === "none") continue;
            const r = el.getBoundingClientRect();
            if (r.width > 20 && r.height > 20) return el;
        }
        return null;
    }
    function navTargets() {
        const out = [];
        const panel = htmlPanel();
        if (panel) {
            panel.querySelectorAll("button,[role=button],input,select,.t,.qk-btn").forEach(el => {
                if (el.disabled) return;
                const r = el.getBoundingClientRect();
                if (r.width < 8 || r.height < 8) return;
                const mx = r.left + r.width / 2, my = r.top + r.height / 2;
                const top = document.elementFromPoint(mx, my);
                if (!top || !(top === el || el.contains(top))) return;
                out.push({ x: r.left, y: r.top, w: r.width, h: r.height, close: false });
            });
            return out;
        }
        const raw = callSwf("mvsPadTargets");
        if (typeof raw !== "string" || !raw) return out;
        const b = gameBox(), k = b.w / 960;
        for (const part of raw.split(";")) {
            const p = part.split(",").map(Number);
            if (p.length < 4 || !p.slice(0, 4).every(Number.isFinite)) continue;
            out.push({ x: b.x + p[0] * k, y: b.y + p[1] * k, w: p[2] * k, h: p[3] * k, close: p[4] === 1 });
        }
        return out;
    }
    function navShow(t) {
        navRect = t;
        cx = t.x + t.w / 2;
        cy = t.y + t.h / 2;
        clampCoords();
        if (!navRing) {
            navRing = document.createElement("div");
            navRing.style.cssText = "position:fixed;left:0;top:0;z-index:2147483646;pointer-events:none;box-sizing:border-box;" +
                "border:2px solid #F7C948;border-radius:7px;box-shadow:0 0 10px 2px rgba(247,201,72,.65);display:none;";
            document.body.appendChild(navRing);
        }
        navRing.style.transform = `translate3d(${Math.round(t.x - 3)}px, ${Math.round(t.y - 3)}px, 0)`;
        navRing.style.width = Math.round(t.w + 6) + "px";
        navRing.style.height = Math.round(t.h + 6) + "px";
        navRing.style.display = "block";
        dispatchHover();
    }
    function navShowHint() {
        const names = navKind === "PlayStation" ? ["\u2715", "\u25CB", "L1 R1"]
            : navKind === "Xbox" ? ["A", "B", "LB RB"]
            : navKind === "Nintendo" ? ["B", "A", "L R"] : ["A", "B", "L1 R1"];
        if (!navHint) {
            navHint = document.createElement("div");
            navHint.style.cssText = "position:fixed;z-index:2147483645;pointer-events:none;transform:translateX(-50%);" +
                "background:rgba(20,15,9,.88);border:1px solid #8A6A2A;border-radius:10px;padding:3px 12px;" +
                "color:#E9D9A8;font:600 12px/1.5 system-ui,sans-serif;white-space:nowrap;display:none;";
            document.body.appendChild(navHint);
        }
        const key = s => `<b style="color:#F7C948;margin:0 4px 0 12px">${s}</b>`;
        navHint.innerHTML = `<b style="color:#F7C948;margin-right:4px">D-pad</b>Move` + key(names[0]) + "Select" + key(names[1]) + "Back" + key(names[2]) + "Tabs / Scroll";
        const b = gameBox();
        navHint.style.left = Math.round(b.x + b.w / 2) + "px";
        navHint.style.top = Math.round(b.y + b.h - 26) + "px";
        navHint.style.display = "block";
    }
    function navHide() {
        navRect = null;
        if (navRing) navRing.style.display = "none";
        if (navHint) navHint.style.display = "none";
    }
    function navNearest(ts) {
        let best = null, bs = Infinity;
        for (const t of ts) {
            const d = Math.hypot(t.x + t.w / 2 - cx, t.y + t.h / 2 - cy);
            if (d < bs) { bs = d; best = t; }
        }
        return best;
    }
    function navCurrent(ts) {
        if (!navRect) return null;
        for (const t of ts) {
            if (cx >= t.x && cx <= t.x + t.w && cy >= t.y && cy <= t.y + t.h) return t;
        }
        return null;
    }
    function navMove(dir) {
        const ts = navTargets();
        if (!ts.length) { navHide(); return; }
        initCoordsIfUnset();
        const cur = navCurrent(ts);
        if (!cur) { navShow(navNearest(ts)); return; }
        const ox = cur.x + cur.w / 2, oy = cur.y + cur.h / 2;
        let best = null, bs = Infinity;
        for (const t of ts) {
            if (t === cur) continue;
            const dx = t.x + t.w / 2 - ox, dy = t.y + t.h / 2 - oy;
            const primary = dir === "right" ? dx : dir === "left" ? -dx : dir === "down" ? dy : -dy;
            if (primary < 4) continue;
            const side = (dir === "left" || dir === "right") ? Math.abs(dy) : Math.abs(dx);
            const score = primary + 3 * side;
            if (score < bs) { bs = score; best = t; }
        }
        if (best) navShow(best);
    }
    function navSettle() {
        if (!navRect) return;
        const ts = navTargets();
        if (!ts.length) { navHide(); return; }
        navShow(navCurrent(ts) || navNearest(ts));
    }
    function navBack() {
        if (htmlPanel()) {
            for (const name of ["__mvsLoadouts", "__quick", "__gameOpts"]) {
                try { if (window[name] && window[name].back()) break; } catch (e) { }
            }
            setTimeout(navSettle, 200);
            return;
        }
        const closers = navTargets().filter(t => t.close);
        let t = closers[closers.length - 1];
        if (!t) {
            const all = navTargets();
            if (!all.length) return;
            const top = Math.min(...all.map(a => a.y)), right = Math.max(...all.map(a => a.x + a.w));
            const bottom = Math.max(...all.map(a => a.y + a.h)), left = Math.min(...all.map(a => a.x));
            const k = gameBox().w / 960;
            const corner = all.filter(a => a.w <= 60 * k && a.h <= 60 * k
                && a.x + a.w / 2 > right - (right - left) * 0.12 && a.y + a.h / 2 < top + (bottom - top) * 0.12);
            corner.sort((a, b) => (b.x - b.y) - (a.x - a.y));
            t = corner[0];
        }
        if (!t) return;
        navSwf("mvsPadClick", t.x + t.w / 2, t.y + t.h / 2);
        setTimeout(navSettle, 300);
    }
    function navSwf(fn, x, y, extra) {
        const b = gameBox(), k = b.w / 960;
        const sx = (x - b.x) / k, sy = (y - b.y) / k;
        return extra === undefined ? callSwf(fn, sx, sy) : callSwf(fn, sx, sy, extra);
    }
    function navKey(k, down, kind) {
        if (kind && kind !== navKind) { navKind = kind; if (navHint && navHint.style.display !== "none") navShowHint(); }
        if (k === "ok") {
            if (down && !navCurrent(navTargets())) { navMove("down"); navShowHint(); return; }
            if (!navRect) return;
            if (htmlPanel()) handleCursorButton(0, down, true);
            else if (!down) navSwf("mvsPadClick", cx, cy);
            if (!down) setTimeout(navSettle, 300);
            return;
        }
        if (!down) return;
        navShowHint();
        if (k === "up" || k === "down" || k === "left" || k === "right") navMove(k);
        else if (k === "back") navBack();
        else if (k === "prev" || k === "next") {
            const lines = k === "prev" ? -3 : 3;
            if (htmlPanel()) handleWheel(lines);
            else if (callSwf("mvsPadLabel", k === "prev" ? "q" : "e") !== "1") navSwf("mvsPadWheel", cx, cy, lines);
            setTimeout(navSettle, 200);
        }
        else if (k === "equip" || k === "unequip") {
            if (!htmlPanel() && callSwf("mvsPadLabel", k) !== "1" && k === "unequip") callSwf("mvsPadLabel", "hide");
            setTimeout(navSettle, 300);
        }
    }
    function stickNav(x, y) {
        const ax = Math.abs(x), ay = Math.abs(y);
        const dir = Math.max(ax, ay) < 0.5 ? "" : ax > ay ? (x > 0 ? "right" : "left") : (y > 0 ? "down" : "up");
        if (dir === stickDir) return;
        stickDir = dir;
        clearTimeout(stickTimer);
        if (!dir) return;
        const step = () => {
            if (stickDir !== dir || !navOn) { stickDir = ""; return; }
            navMove(dir);
            stickTimer = setTimeout(step, 180);
        };
        navShowHint();
        navMove(dir);
        stickTimer = setTimeout(step, 380);
    }
    function navCheck() {
        let on = false;
        try {
            let st = callSwf("mvsPadState");
            if (typeof st !== "string") st = callSwf("mvsWindowOpen") === "1" ? "10" : "00";
            on = !!htmlPanel() || st.charAt(0) === "1";
            tgt = st.charAt(1) === "1";
        } catch (e) { on = false; }
        if (on === navOn) return;
        navOn = on;
        if (!on) navHide();
        try { window.__skuaExt("mvsPadNav", [on ? "1" : "0"]); } catch (e) { }
    }
    function handle(msg) {
        if (!msg || typeof msg.op !== "string") return;
        if (!navPoll) navPoll = setInterval(navCheck, 120);
        switch (msg.op) {
            case "nav":
                navKey(String(msg.k || ""), !!msg.down, String(msg.kind || ""));
                if (!msg.down) setTimeout(navCheck, 60);
                break;
            case "combat":
                if (callSwf("mvsPadCombat", Number(msg.n) | 0) === "1") tgt = true;
                else if ((Number(msg.n) | 0) === 2) callSwf("mvsPadSkill", 0);
                break;
            case "move":
                setMove(Number(msg.x) || 0, Number(msg.y) || 0);
                break;
            case "dash":
                callSwf("mvsPadDash");
                break;
            case "skill":
                callSwf("mvsPadSkill", Number(msg.s) | 0);
                break;
            case "target":
                callSwf("mvsPadTarget", Number(msg.d) | 0);
                break;
            case "quick":
                callSwf("mvsQuick", String(msg.n || ""));
                setTimeout(navCheck, 60);
                break;
            case "cursorVel":
                vx = Number(msg.vx) || 0;
                vy = Number(msg.vy) || 0;
                if (navOn && msg.rm && !htmlPanel()) {
                    stickNav(vx, vy);
                    vx = vy = 0;
                } else if (stickDir) stickNav(0, 0);
                if (!navOn && msg.rt && tgt) {
                    const d = vx > 0.45 ? 1 : vx < -0.45 ? -1 : Math.abs(vx) < 0.2 ? 0 : flick;
                    if (d !== flick) {
                        flick = d;
                        if (d) callSwf("mvsPadTarget", d);
                    }
                    vx = vy = 0;
                } else flick = 0;
                if (typeof msg.sens === "number" && msg.sens > 0) sens = msg.sens;
                if (typeof msg.autoHide === "boolean") autoHide = msg.autoHide;
                if (vx === 0 && vy === 0) {
                    stopRaf();
                    scheduleAutoHide();
                } else {
                    showCursor();
                    if (!rafId) rafId = requestAnimationFrame(tickCursor);
                }
                break;
            case "cursorBtn":
                handleCursorButton(Number(msg.b) | 0, !!msg.down);
                break;
            case "cursorWheel":
                handleWheel(Number(msg.dy) || 0);
                break;
            case "cursorToggle":
                if (cursorVisible) hideCursor();
                else showCursor();
                break;
            case "release":
                releaseAll();
                break;
        }
    }
    window.addEventListener("touchstart", () => {
        if (cursorVisible && autoHide && vx === 0 && vy === 0 && heldButtons === 0) {
            hideCursor();
        }
        navHide();
    }, { capture: true, passive: true });
    window.addEventListener("touchend", () => { if (navPoll) setTimeout(navCheck, 90); }, { capture: true, passive: true });
    window.addEventListener("blur", releaseAll);
    window.MvsGamepad = { handle, release: releaseAll };
})();
