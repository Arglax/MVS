(function () {
    "use strict";
    const base = location.href.replace(/[?#].*$/, "").replace(/[^/]*$/, "");
    const statusEl = () => document.getElementById("status");
    let socket = null;
    let player = null;
    let backlog = [];
    const hostEventsKey = "mvs.local.host-events.v1";
    const hostEvents = (() => {
        try {
            const parsed = JSON.parse(localStorage.getItem(hostEventsKey) || "[]");
            return Array.isArray(parsed)
                ? parsed.filter(x => Array.isArray(x) && x.length === 2 && Number.isFinite(x[0]) && typeof x[1] === "string" && x[1].length <= 150).slice(-6)
                : [];
        } catch (e) { return []; }
    })();
    function recordHostEvent(msg) {
        const now = Date.now();
        const prev = hostEvents[hostEvents.length - 1];
        if (prev && prev[1] === msg && now - prev[0] < 60000) return;
        hostEvents.push([now, msg]);
        if (hostEvents.length > 6) hostEvents.shift();
        try { localStorage.setItem(hostEventsKey, JSON.stringify(hostEvents)); } catch (e) { }
    }
    const rendererKey = "mvs.graphics.renderer";
    const rendererChoices = [
        { value: "auto", label: "Auto" },
        { value: "webgl", label: "WebGL compatibility" },
        { value: "canvas", label: "Canvas fallback" }
    ];
    let activeRenderer = "auto";
    function savedRenderer() {
        try {
            const v = localStorage.getItem(rendererKey);
            return rendererChoices.find(c => c.value === v) || null;
        } catch (e) { return null; }
    }
    const rendererOptions = {
        label: () => (savedRenderer() || rendererChoices[0]).label,
        cycle() {
            const cur = savedRenderer() || rendererChoices[0];
            const next = rendererChoices[(rendererChoices.indexOf(cur) + 1) % rendererChoices.length];
            try {
                if (next.value === "auto") localStorage.removeItem(rendererKey);
                else localStorage.setItem(rendererKey, next.value);
                return true;
            } catch (e) { return false; }
        }
    };
    let legacyWebView = false;
    let lastTrapAt = 0;
    const crashReloadKey = "mvs.crashReloads";
    const MAX_CRASH_RELOADS = 3, CRASH_WINDOW_MS = 600000;
    let crashReloadTimer = 0, crashGaveUp = false, overflowTimer = 0;
    function crashReloads() {
        try {
            const v = JSON.parse(localStorage.getItem(crashReloadKey));
            return v && v.page === base && Array.isArray(v.at) ? v.at.filter(t => Date.now() - t < CRASH_WINDOW_MS) : [];
        } catch (e) { return []; }
    }
    function scheduleCrashReload(message, stack) {
        if (crashReloadTimer) return true;
        if (crashGaveUp) return false;
        const perf = typeof window.__mvsPerfNow === "function" ? window.__mvsPerfNow() : "0|0";
        const report = () => send({ t: "ext", n: "mvsEngineCrash", a: [perf + "\n" + String(message).replace(/\s+/g, " ").slice(0, 400) + "\n" + String(stack || "").slice(0, 6000)] });
        const at = crashReloads();
        const memory = " (last memory report: " + (window.__mvsMem || "none") + ")";
        if (!legacyWebView) report();
        if (at.length >= MAX_CRASH_RELOADS) {
            crashGaveUp = true;
            log("[Engine] crashed again after " + at.length + " reloads in 10 minutes; not reloading" + memory);
            setStatus("The game keeps crashing. Close MVS and open it again.");
            return false;
        }
        const cooldownMs = legacyWebView ? 45000 : 180000;
        const wait = Math.max(legacyWebView ? 0 : 1500, at.length ? Math.min(cooldownMs, at[at.length - 1] + cooldownMs - Date.now()) : 0);
        log("[Engine] crashed; reload scheduled in " + Math.round(wait / 1000) + " s (" + (at.length + 1) + " of " + MAX_CRASH_RELOADS + " in 10 minutes)" + memory);
        if (wait > 5000) setStatus("The game crashed. It reloads by itself in " + Math.round(wait / 1000) + " s.");
        crashReloadTimer = setTimeout(() => {
            try { localStorage.setItem(crashReloadKey, JSON.stringify({ page: base, at: at.concat(Date.now()) })); } catch (e) { }
            if (legacyWebView) report();
            setTimeout(() => location.reload(), legacyWebView ? 4000 : 0);
        }, wait);
        return true;
    }
    function watchStackOverflow(message, stack) {
        if (overflowTimer || crashReloadTimer || crashGaveUp || !(Number(window.__mvsFrames) >= 0)) return;
        const frames = Number(window.__mvsFrames);
        let still = 0;
        overflowTimer = setInterval(() => {
            const stopped = Number(window.__mvsFrames) === frames;
            if (stopped && ++still < 5) return;
            clearInterval(overflowTimer);
            overflowTimer = 0;
            if (!stopped) return;
            log("[Engine] no game frame for 5 s after a stack overflow");
            scheduleCrashReload(message, stack);
        }, 1000);
    }
    function handleEnginePanic(message, stack) {
        const text = String(message || "");
        if (/Maximum call stack size exceeded/i.test(text)) {
            watchStackOverflow(text, stack);
            return false;
        }
        if (!/RuntimeError|panicked|unreachable/i.test(text)) return false;
        return scheduleCrashReload(text, stack);
    }
    function reportWasmTrap(where, err) {
        const msg = String((err && err.message) || err || "");
        const isTrap = (typeof WebAssembly !== "undefined" && err instanceof WebAssembly.RuntimeError)
            || /RuntimeError|panicked|unreachable/i.test(msg);
        if (!isTrap) return /Maximum call stack size exceeded/i.test(msg) && handleEnginePanic(msg, err && err.stack);
        const now = Date.now();
        if (now - lastTrapAt < 5000) return true;
        lastTrapAt = now;
        const stack = err && err.stack ? String(err.stack) : "";
        log("wasm trap (" + where + "): " + msg + (stack ? "\n" + stack.slice(0, 1500) : ""));
        return handleEnginePanic("RuntimeError: " + msg, stack);
    }
    const nativeRaf = window.requestAnimationFrame && window.requestAnimationFrame.bind(window);
    if (nativeRaf) {
        window.requestAnimationFrame = function (cb) {
            if (typeof cb !== "function") return nativeRaf(cb);
            return nativeRaf(function (ts) {
                try {
                    return cb(ts);
                } catch (e) {
                    if (reportWasmTrap("raf", e)) return;
                    throw e;
                }
            });
        };
    }
    const audioContexts = [];
    const muteReasons = new Set();
    let mutedVolume = null;
    let audioSuspended = false;
    function syncAudioSuspend(muted) {
        for (let i = audioContexts.length - 1; i >= 0; i--) {
            if (audioContexts[i].state === "closed") audioContexts.splice(i, 1);
        }
        if (muted) {
            audioSuspended = true;
            for (const ctx of audioContexts) {
                try {
                    if (ctx.state === "running") ctx.suspend().catch(() => { });
                } catch (e) { }
            }
        } else if (audioSuspended) {
            audioSuspended = false;
            for (const ctx of audioContexts) {
                try {
                    if (ctx.state === "suspended") ctx.resume().catch(() => { });
                } catch (e) { }
            }
        }
    }
    function wrapAudioContext(name) {
        const Native = window[name];
        if (typeof Native !== "function") return;
        const wrapped = new Proxy(Native, {
            construct(target, args, newTarget) {
                const ctx = Reflect.construct(target, args, newTarget === wrapped ? target : newTarget);
                for (let i = audioContexts.length - 1; i >= 0; i--) {
                    if (audioContexts[i].state === "closed") audioContexts.splice(i, 1);
                }
                audioContexts.push(ctx);
                if (muteReasons.size > 0) syncAudioSuspend(true);
                return ctx;
            }
        });
        window[name] = wrapped;
    }
    wrapAudioContext("AudioContext");
    wrapAudioContext("webkitAudioContext");
    const nativeFetch = window.fetch.bind(window);
    function proxied(url) {
        let u;
        try { u = new URL(url, location.href); } catch (e) { return null; }
        if (u.origin === location.origin) return null;
        if (u.protocol !== "http:" && u.protocol !== "https:") return null;
        return base + "p/" + u.protocol.slice(0, -1) + "/" + u.host + u.pathname + u.search;
    }
    function noteNet(promise) {
        const mark = () => { window.__mvsNetAt = performance.now(); };
        promise.then(mark, mark);
        return promise;
    }
    window.fetch = async function (input, init) {
        try {
            const asked = typeof input === "string" ? input : input instanceof URL ? String(input) : input && input.url;
            if (asked && /\/gamefiles\/maps\//.test(asked) && !window.__mvsMapAskedAt) window.__mvsMapAskedAt = performance.now();
        } catch (e) { }
        if (typeof input === "string" || input instanceof URL) {
            const target = proxied(String(input));
            return target ? noteNet(nativeFetch(target, init)) : nativeFetch(input, init);
        }
        if (input instanceof Request) {
            const target = proxied(input.url);
            if (target) {
                const opts = { method: input.method, headers: input.headers, credentials: "omit", cache: input.cache, redirect: "follow" };
                if (input.method !== "GET" && input.method !== "HEAD") opts.body = await input.arrayBuffer();
                return noteNet(nativeFetch(target, Object.assign(opts, init || {})));
            }
        }
        return nativeFetch(input, init);
    };
    const nativeDpr = window.devicePixelRatio || 1;
    let gfx = { dpr: 0, quality: "", filter: "natural", fps: false, auto: true, heat: true, smooth: 0 };
    let screenRatioCap = 0;
    const colourFilters = {
        natural: "",
        vivid: "saturate(1.3) contrast(1.08)",
        cinematic: "contrast(1.15) saturate(1.12) brightness(0.95)",
        bright: "brightness(1.12) contrast(1.05)"
    };
    const lowMemRatio = 0.25;
    let lowMem = false;
    function forcePixelRatio(want) {
        if (window.devicePixelRatio === want) return;
        Object.defineProperty(window, "devicePixelRatio", { get: () => want, configurable: true });
        const el = player;
        if (!el) return;
        el.style.width = "calc(100% - 1px)";
        requestAnimationFrame(() => requestAnimationFrame(() => { el.style.width = ""; }));
    }
    let gpuCanvas = null;
    function shrinkCanvas(on) {
        try {
            const canvas = player && player.shadowRoot ? player.shadowRoot.querySelector("canvas") : null;
            if (!canvas) return;
            if (on) {
                if (!gpuCanvas && canvas.width > 1 && canvas.height > 1) gpuCanvas = [canvas.width, canvas.height];
                canvas.width = 1;
                canvas.height = 1;
            } else if (gpuCanvas) {
                canvas.width = gpuCanvas[0];
                canvas.height = gpuCanvas[1];
                gpuCanvas = null;
            } else if (canvas.width <= 1 || canvas.height <= 1) {
                const dpr = window.devicePixelRatio || 1;
                const w = canvas.clientWidth || (player && player.clientWidth) || 960;
                const h = canvas.clientHeight || (player && player.clientHeight) || 550;
                canvas.width = Math.max(1, Math.round(w * dpr));
                canvas.height = Math.max(1, Math.round(h * dpr));
            }
        } catch (e) { log("canvas " + on + ": " + e); }
    }
    const GPU_RERELEASE_MS = 30000;
    let gpuReleaseTimer = 0, gpuReleaseAgain = 0;
    function gpuRelease(on) {
        clearTimeout(gpuReleaseTimer);
        gpuReleaseTimer = 0;
        clearInterval(gpuReleaseAgain);
        gpuReleaseAgain = 0;
        let api = null;
        try { api = player && player.ruffle ? player.ruffle() : null; } catch (e) { }
        const canRelease = !!api && typeof api.releaseGpuResources === "function";
        if (!on) {
            if (canRelease) try { api.restoreGpuResources(); } catch (e) { log("gpu restore: " + e); }
            return;
        }
        gpuReleaseTimer = setTimeout(() => {
            gpuReleaseTimer = 0;
            if (!lowMem || (!appInBackground && !document.hidden)) return;
            if (canRelease) {
                try { log("gpu release: ~" + Math.round(api.releaseGpuResources() / 1048576) + " MB"); }
                catch (e) { log("gpu release: " + e); }
            }
            shrinkCanvas(true);
            gpuReleaseAgain = setInterval(() => {
                if (!lowMem || (!appInBackground && !document.hidden)) return;
                if (canRelease) {
                    try {
                        const mb = Math.round(api.releaseGpuResources() / 1048576);
                        if (mb >= 8) log("gpu release again: ~" + mb + " MB");
                    } catch (e) { log("gpu release again: " + e); }
                }
                shrinkCanvas(true);
            }, GPU_RERELEASE_MS);
        }, 1000);
    }
    let lowMemWanted = false;
    function enterLowMem() {
        if (lowMem) return;
        lowMem = true;
        try { forcePixelRatio(lowMemRatio); } catch (e) { log("lowmem: " + e); }
        log("lowmem true, ratio " + window.devicePixelRatio);
        gpuRelease(true);
    }
    function exitLowMem() {
        lowMem = false;
        shrinkCanvas(false);
        try { setPixelRatio(gfx.dpr, governedScale()); } catch (e) { log("lowmem: " + e); }
        gpuRelease(false);
        if (!appInBackground && !document.hidden) redrawNudge();
        checkCtxRestoreOnShow();
    }
    function setPixelRatio(ratio, scale) {
        if (lowMem) return;
        let want = ratio > 0 ? ratio : ratio < 0 ? Math.min(nativeDpr * -ratio, 3.5) : nativeDpr;
        if (ratio === 0 && screenRatioCap > 0) want = Math.min(want, screenRatioCap);
        if (scale && scale < 1) want = Math.max(1, want * scale);
        want = Math.round(want * 100) / 100;
        forcePixelRatio(want);
    }
    let touchRowH = 0;
    function applyTouchUi() {
        if (touchRowH <= 0) return;
        try { player.ruffle().callExternalInterface("mvsTouchUi", true); } catch (e) { log("touch ui: " + e); }
    }
    function applyQuality() {
        const q = governedQuality();
        if (!player) return;
        const restored = holdGameQuality(gfx.quality || (gfx.auto && gov.level > 0) ? q : "");
        if (!q && !restored) return;
        try { player.ruffle().callExternalInterface("setGameObject", "stage.quality", q || "HIGH"); } catch (e) { }
    }
    function gameHold(name, prefs, key) {
        const path = prefs + ".data." + key, store = "mvs.held." + name;
        const game = (...a) => player.ruffle().callExternalInterface(...a);
        const read = () => {
            try {
                const raw = game("getGameObject", path);
                return raw == null || raw === "null" ? null : JSON.parse(raw);
            } catch (e) { return null; }
        };
        let held = null;
        try {
            const v = JSON.parse(localStorage.getItem(store));
            if (v && typeof v.own === "string" && typeof v.as === "string") held = v;
        } catch (e) { }
        const forget = () => {
            held = null;
            try { localStorage.removeItem(store); } catch (e) { }
        };
        return {
            forget,
            own() {
                const now = read();
                return held && now === held.as ? held.own : now;
            },
            hold(own, as) {
                if (own === as) { forget(); return; }
                held = { own, as };
                try { localStorage.setItem(store, JSON.stringify(held)); } catch (e) { }
                game("setGameObject", path, as);
            },
            release() {
                if (!held) return false;
                try {
                    const { own, as } = held, now = read();
                    if (now === null) return false;
                    if (now === as) {
                        game("setGameObject", path, own);
                        if (read() !== own) return false;
                        game("callGameFunction", prefs + ".flush");
                        log("[Graphics] restored saved original: " + name + " " + as + " -> " + own);
                    }
                    forget();
                    return now === as;
                } catch (e) { return false; }
            }
        };
    }
    const qualityHold = gameHold("quality", "userPreference", "quality");
    function holdGameQuality(q) {
        if (!q) return qualityHold.release();
        try {
            const own = qualityHold.own();
            if (own === "AUTO") qualityHold.hold(own, ["LOW", "MEDIUM", "HIGH"].indexOf(q) >= 0 ? q : "HIGH");
            else if (own !== null) qualityHold.forget();
        } catch (e) { }
        return false;
    }
    window.addEventListener("pagehide", () => holdGameQuality(""));
    function mvsOptStored(key) {
        try { return localStorage.getItem("mvs.opt." + key) !== "off"; } catch (e) { return true; }
    }
    window.__mvsOpts = {
        mvsImproveFps: mvsOptStored("mvsImproveFps"), mvsLongDash: mvsOptStored("mvsLongDash"),
        mvsBigUi: mvsOptStored("mvsBigUi"), mvsSidebar: mvsOptStored("mvsSidebar"),
        mvsSwipe: mvsOptStored("mvsSwipe"), mvsAuras: mvsOptStored("mvsAuras"), mvsDrops: mvsOptStored("mvsDrops"),
        mvsChatUi: mvsOptStored("mvsChatUi"), mvsBagUi: mvsOptStored("mvsBagUi"), mvsQuestUi: mvsOptStored("mvsQuestUi"),
        mvsOptRows: mvsOptStored("mvsOptRows"),
        mvsIcons: (function () { try { return localStorage.getItem("mvs.opt.mvsIcons") === "on"; } catch (e) { return false; } })()
    };
    window.__mvsSwipeScroll = window.__mvsOpts.mvsSwipe;
    function onMvsOption(key, value) {
        const on = String(value) !== "off";
        try { localStorage.setItem("mvs.opt." + key, on ? "on" : "off"); } catch (e) { }
        const was = window.__mvsOpts[key];
        window.__mvsOpts[key] = on;
        if (key === "mvsSwipe") window.__mvsSwipeScroll = on;
        if (key === "mvsImproveFps") {
            window.__mvsFreezeOrphans = on;
            setTimeout(() => {
                try {
                    if (!on) gov.beforeHeat = 0;
                    if (!on && gov.level !== 0) setLevel(0, "Improve FPS off");
                    applySmooth();
                } catch (e) { log("option: " + e); }
            }, 0);
        }
        if ((key === "mvsLongDash" || key === "mvsBigUi") && was !== undefined && was !== on) log(key + " " + (on ? "on" : "off") + ": takes effect the next time the game starts");
        setTimeout(() => {
            try { window.dispatchEvent(new CustomEvent("mvsoption", { detail: { key, on } })); } catch (e) { }
        }, 0);
    }
    const aaLadder = ["8X8", "HIGH", "MEDIUM", "LOW"];
    const govLevels = [
        { smooth: true, crowd: false, aa: 0, res: 1 }, { smooth: true, crowd: true, aa: 0, res: 1 },
        { smooth: false, crowd: true, aa: 0, res: 1 }, { smooth: false, crowd: true, aa: 1, res: 1 },
        { smooth: false, crowd: true, aa: 2, res: 1 }, { smooth: false, crowd: true, aa: 2, res: 0.8 },
        { smooth: false, crowd: true, aa: 3, res: 0.8 }, { smooth: false, crowd: true, aa: 3, res: 0.65 }
    ];
    window.__mvsFreezeOrphans = window.__mvsOpts.mvsImproveFps;
    const gov = {
        level: 0, floor: 0, beforeHeat: 0, hotAt: 0, low: 0, good: 0, settle: 0, gameRate: 30, targetRate: 0, rateAt: 0,
        upWait: 30, failedUpAt: 0, heat: "ok", lastFps: 0, gameQuality: "",
        trial: null, gpuBlockUntil: 0, recent: [],
        throttled: false, smoothPoor: 0, smoothPausedUntil: 0, powerSave: false
    };
    function governedQuality() {
        const own = gfx.quality || gov.gameQuality;
        if (!gfx.auto || gov.level === 0) return own;
        let base = aaLadder.indexOf(own || "HIGH");
        if (base < 0) base = 1;
        return aaLadder[Math.min(aaLadder.length - 1, base + govLevels[gov.level].aa)];
    }
    function governedScale() {
        return gfx.auto ? govLevels[gov.level].res : 1;
    }
    function governedSmooth() {
        if (gov.powerSave || !(gfx.smooth > 0) || window.__mvsNoDraw || !window.__mvsOpts.mvsImproveFps) return 0;
        if (!gfx.auto) return gfx.smooth;
        if (window.__mvsNoDraw || !govLevels[gov.level].smooth || gov.throttled || Date.now() < gov.smoothPausedUntil) return 0;
        return gfx.smooth;
    }
    function checkSmooth(fps, drawn) {
        if (!gfx.auto || !(gfx.smooth > 0)) return;
        if (Number(window.__mvsInterp) > 0 && drawn >= 0) {
            gov.smoothPoor = drawn - fps < 15 ? gov.smoothPoor + 1 : 0;
            if (gov.smoothPoor >= 5) {
                gov.smoothPoor = 0;
                gov.smoothPausedUntil = Date.now() + 60000;
                log("governor: in-betweening paused for a minute (" + drawn + " pictures for " + fps + " game frames)");
            }
        } else {
            gov.smoothPoor = 0;
        }
        applySmooth();
    }
    function applySmooth() {
        window.__mvsInterp = governedSmooth();
    }
    const crowdHold = gameHold("crowd", "litePreference", "sCrowd");
    function governedCrowd() {
        return !!(gfx.auto && govLevels[gov.level] && govLevels[gov.level].crowd);
    }
    function applyCrowd() {
        try {
            if (!player) return;
            if (governedCrowd()) {
                const own = crowdHold.own();
                if (own !== null) crowdHold.hold(own, "on");
            } else crowdHold.release();
        } catch (e) { }
    }
    function defaultCrowd() {
        try {
            if (player && crowdHold.own() === null) player.ruffle().callExternalInterface("setGameObject", "litePreference.data.sCrowd", "auto");
        } catch (e) { }
    }
    function migrateCrowd() {
        try {
            if (!player || localStorage.getItem("mvs.migr.crowd241")) return;
            const now = crowdHold.own();
            if (now === null) return;
            if (now === "on" && gfx.auto && window.__mvsOpts.mvsImproveFps && !localStorage.getItem("mvs.held.crowd")) {
                crowdHold.hold("auto", "on");
                log("[Graphics] one-time crowd mode reset");
            }
            localStorage.setItem("mvs.migr.crowd241", "1");
        } catch (e) { }
    }
    window.addEventListener("pagehide", () => { gov.level = 0; applyCrowd(); });
    function defaultUntargetSelf() {
        try {
            if (!player || localStorage.getItem("mvs.untargetSelfSet")) return;
            const game = (...a) => player.ruffle().callExternalInterface(...a);
            game("setGameObject", "litePreference.data.bUntargetSelf", true);
            game("callGameFunction", "litePreference.flush");
            localStorage.setItem("mvs.untargetSelfSet", "1");
        } catch (e) { }
    }
    function levelKey(level) {
        const saved = gov.level;
        gov.level = level;
        const key = governedSmooth() + "|" + governedQuality() + "|" + governedScale() + "|" + governedCrowd();
        gov.level = saved;
        return key;
    }
    function setLevel(level, why) {
        level = Math.max(gov.floor, Math.min(govLevels.length - 1, level));
        if (level === gov.level) return;
        const now = levelKey(gov.level), step = level > gov.level ? 1 : -1;
        while (level > gov.floor && level < govLevels.length - 1 && levelKey(level) === now) level += step;
        const up = level < gov.level;
        if (gov.level === 0 && !gfx.quality) {
            try { gov.gameQuality = String(JSON.parse(player.ruffle().callExternalInterface("getGameObject", "stage.quality"))).toUpperCase(); }
            catch (e) { gov.gameQuality = ""; }
        }
        gov.level = level;
        gov.low = 0; gov.good = 0; gov.settle = 3;
        setPixelRatio(gfx.dpr, governedScale());
        applyQuality();
        applySmooth();
        applyCrowd();
        log("governor: level " + level + " (" + why + "; " + gov.lastFps + " fps of " + gov.gameRate +
            ", aa " + (governedQuality() || "game") + ", ratio " + window.devicePixelRatio + ", in-between " + governedSmooth() + ")");
        if (up) gov.failedUpAt = Date.now();
    }
    function isGpuStep(level) {
        return level >= 3;
    }
    function recentFps() {
        const r = gov.recent;
        return r.length ? r.reduce((a, b) => a + b, 0) / r.length : gov.lastFps;
    }
    function readGameRate() {
        if (gov.targetRate > 0) return;
        try {
            const v = Number(JSON.parse(player.ruffle().callExternalInterface("getGameObject", "stage.frameRate")));
            if (v >= 24 && v <= 120) gov.gameRate = v;
        } catch (e) { }
    }
    function ownGameRate() {
        try {
            const v = Number(JSON.parse(player.ruffle().callExternalInterface("getGameObject", "litePreference.data.nMaxFPS")));
            if (v === 30 || v === 48 || v === 60) gov.gameRate = v;
        } catch (e) { }
        return gov.gameRate >= 24 ? gov.gameRate : 30;
    }
    function governorTick(fps) {
        gov.lastFps = fps;
        if (!gfx.auto || !player || document.hidden || window.__mvsNoDraw || player.style.visibility === "hidden") return;
        if (!window.__mvsOpts.mvsImproveFps) return;
        if (gov.targetRate === 0 && (!gov.rateAt || fps > gov.gameRate + 5 || Date.now() - gov.rateAt > 60000)) { gov.rateAt = Date.now(); readGameRate(); }
        if (gov.settle > 0) { gov.settle--; return; }
        gov.recent.push(fps);
        if (gov.recent.length > 4) gov.recent.shift();
        if (gov.trial) {
            gov.trial.samples.push(fps);
            if (gov.trial.samples.length >= 4) {
                const t = gov.trial, avg = t.samples.reduce((a, b) => a + b, 0) / t.samples.length;
                gov.trial = null;
                if (t.gpu && avg < t.before + 2 && t.from >= gov.floor) {
                    gov.gpuBlockUntil = Date.now() + 120000;
                    setLevel(t.from, "lower graphics gained nothing (" + avg.toFixed(1) + " vs " + t.before.toFixed(1) + " fps)");
                    return;
                }
            }
        }
        const want = gov.targetRate > 0 ? Math.min(gov.targetRate, 60) : Math.min(gov.gameRate, 30);
        if (fps < want * 0.85) {
            gov.good = 0;
            if (++gov.low >= 3) {
                if (Date.now() - gov.failedUpAt < 20000) gov.upWait = Math.min(gov.upWait * 2, 120);
                const from = gov.level;
                if (isGpuStep(from + 1) && Date.now() < gov.gpuBlockUntil) { gov.low = 0; return; }
                const before = recentFps();
                setLevel(from + 1, "slow");
                if (gov.level !== from) gov.trial = { from, before, gpu: isGpuStep(gov.level), samples: [] };
            }
        } else {
            gov.low = 0;
            if (fps >= want * 0.9 && gov.level > gov.floor && ++gov.good >= gov.upWait) setLevel(gov.level - 1, "room to spare");
        }
    }
    let lastThermal = null;
    function setThermal(msg) {
        lastThermal = msg;
        const status = Number(msg.status), headroom = Number(msg.headroom), battery = Number(msg.battery);
        const was = gov.heat;
        const hotNow = status >= 3 || battery >= 47;
        if (hotNow) gov.hotAt = Date.now();
        const hot = hotNow || (was === "hot" && (battery >= 45 || Date.now() - gov.hotAt < 60000));
        const warm = status >= 2 || battery >= 45 || (was !== "ok" && battery >= 43.5);
        const heat = hot ? "hot" : warm ? "warm" : "ok";
        if (heat !== gov.heat) log("thermal: " + heat + " (status " + status + ", headroom " + headroom + ", battery " + battery + " C)");
        gov.heat = heat;
        if (headroom >= 0) {
            const was = gov.throttled;
            gov.throttled = was ? headroom >= 0.9 : headroom >= 1;
            if (was !== gov.throttled) {
                log("governor: phone " + (gov.throttled ? "throttling" : "no longer throttling") + " (headroom " + headroom + "), in-betweening " + (gov.throttled ? "paused" : "back"));
                applySmooth();
            }
        }
        const floor = gfx.auto && heat === "hot" ? 5 : 0, cooled = floor === 0 && gov.floor > 0;
        if (floor > 0 && gov.floor === 0) gov.beforeHeat = gov.level;
        gov.floor = floor;
        if (gov.floor > 0) gov.trial = null;
        if (gov.level < gov.floor) setLevel(gov.floor, "phone " + heat);
        else if (cooled && gov.level > gov.beforeHeat) setLevel(gov.beforeHeat, "phone cooled");
        if (window.MvsOverlays && window.MvsOverlays.heat)
            window.MvsOverlays.heat(gfx.heat ? { heat, battery, status, headroom, lowered: gfx.auto && gov.floor > 0 } : { heat: "ok" });
    }
    function setTargetFps(fps) {
        fps = Math.max(0, Math.round(Number(fps) || 0));
        if (fps > 0 && gov.targetRate === 0 && player) readGameRate();
        gov.targetRate = fps;
        const rate = fps > 0 ? fps : ownGameRate();
        if (player) {
            try {
                player.ruffle().callExternalInterface("setGameObject", "stage.frameRate", rate);
            } catch (e) {
                log("setTargetFps: " + e);
            }
        }
        if (fps > 0) {
            window.__mvsInterp = 0;
        } else {
            applySmooth();
        }
        log("frame pacing: target set to " + (fps > 0 ? fps + " fps" : "unlimited (game rate " + rate + ")"));
    }
    let fpsHooked = false, drawCalls = 0, framesDrawn = 0, fpsEl = null, fpsInterval = 0;
    function hookDraws() {
        if (fpsHooked) return;
        fpsHooked = true;
        for (const ctx of [window.WebGLRenderingContext, window.WebGL2RenderingContext]) {
            if (!ctx) continue;
            for (const name of ["drawElements", "drawArrays"]) {
                const original = ctx.prototype[name];
                ctx.prototype[name] = function () { drawCalls++; return original.apply(this, arguments); };
            }
        }
    }
    let rafActive = false;
    let rafTickFn = null;
    function ensureRaf() {
        if (rafActive || !rafTickFn || appInBackground || document.hidden) return;
        rafActive = true;
        requestAnimationFrame(rafTickFn);
    }
    function startFrameCounter() {
        if (fpsInterval) return;
        if (!(Number(window.__mvsFrames) >= 0)) hookDraws();
        rafTickFn = () => {
            if (appInBackground || document.hidden) {
                rafActive = false;
                return;
            }
            if (drawCalls > 0) { framesDrawn++; drawCalls = 0; }
            window.__mvsBeat = ((window.__mvsBeat | 0) + 1) % 1000000000;
            requestAnimationFrame(rafTickFn);
        };
        ensureRaf();
        let lastGameFrames = -1, lastDrawn = -1, fpsDriftTick = 0, lastTickAt = 0;
        fpsInterval = setInterval(() => {
            const nowAt = performance.now();
            const span = lastTickAt > 0 ? nowAt - lastTickAt : 1000;
            lastTickAt = nowAt;
            const perSec = n => span > 200 && span < 5000 ? Math.round(n * 1000 / span) : n;
            if (appInBackground || document.hidden) {
                window.__mvsZero = 0;
                framesDrawn = 0;
                const totalBg = Number(window.__mvsFrames);
                if (totalBg >= 0) lastGameFrames = totalBg;
                const picBg = Number(window.__mvsDrawn);
                if (picBg >= 0) lastDrawn = picBg;
                return;
            }
            let drawn = framesDrawn;
            framesDrawn = 0;
            const pictures = Number(window.__mvsDrawn);
            if (pictures >= 0) {
                if (lastDrawn >= 0) drawn = pictures - lastDrawn;
                lastDrawn = pictures;
            }
            const total = Number(window.__mvsFrames);
            drawn = perSec(drawn);
            const fps = total >= 0 && lastGameFrames >= 0 ? perSec(total - lastGameFrames) : drawn;
            if (total >= 0) lastGameFrames = total;
            if (fps > 0) { window.__mvsEverDrew = 1; window.__mvsZero = 0; }
            else if (!document.hidden && !window.__mvsNoDraw && !appInBackground && !window.__mvsMapAskedAt) window.__mvsZero = (window.__mvsZero | 0) + 1;
            else window.__mvsZero = 0;
            if (fpsEl && !window.__mvsNoDraw) {
                fpsEl.textContent = fps + " fps" + (gfx.dev
                    ? (governedSmooth() && drawn > fps ? " \u00B7 " + drawn + " drawn" : "") + (gfx.auto && gov.level > 0 ? " \u2193" + gov.level : "")
                    : "");
                const refRate = gov.targetRate > 0 ? gov.targetRate : gov.gameRate;
                fpsEl.style.color = fps >= refRate * 0.95 ? "#7CFC7C" : fps >= refRate * 0.7 ? "#FFD34D" : "#FF6B6B";
            }
            if (gov.targetRate > 0 && player && !document.hidden && !window.__mvsNoDraw && ++fpsDriftTick >= 10) {
                fpsDriftTick = 0;
                try {
                    const cur = Number(JSON.parse(player.ruffle().callExternalInterface("getGameObject", "stage.frameRate")));
                    if (cur > 0 && Math.abs(cur - gov.targetRate) >= 1) {
                        player.ruffle().callExternalInterface("setGameObject", "stage.frameRate", gov.targetRate);
                    }
                } catch (e) { }
            }
            if (fps > 0 && !document.hidden && !window.__mvsNoDraw && !appInBackground && !window.__mvsMapAskedAt) {
                send({ t: "ext", n: "mvsFps", a: [String(fps)] });
            }
            try { governorTick(fps); } catch (e) { log("governor: " + e); }
            try { perfTick(fps); } catch (e) { }
            try { mapTick(); } catch (e) { }
            try { if (!document.hidden) checkSmooth(fps, drawn); } catch (e) { log("smooth: " + e); }
        }, 1000);
    }
    const perf = { loaded: false, n: 0, sum: 0, min: 0, max: 0 };
    function perfTick(fps) {
        if (!perf.loaded || document.hidden || appInBackground || window.__mvsNoDraw) return;
        perf.n++;
        perf.sum += fps;
        if (fps > 0 && (perf.min === 0 || fps < perf.min)) perf.min = fps;
        if (fps > perf.max) perf.max = fps;
        if (perf.n < 60) return;
        const wasm = /wasm (\d+) MB/.exec(String(window.__mvsMem || ""));
        send({ t: "ext", n: "mvsPerf", a: [(perf.sum / perf.n).toFixed(2) + "|" + perf.min + "|" + perf.max + "|" + perf.n + "|" + (wasm ? wasm[1] : 0)] });
        perf.n = 0; perf.sum = 0; perf.min = 0; perf.max = 0;
    }
    function mapTick() {
        const asked = window.__mvsMapAskedAt;
        if (!asked || !player) return;
        const ms = Math.round(performance.now() - asked);
        if (ms > 10 * 60000) { window.__mvsMapAskedAt = 0; return; }
        if (String(player.ruffle().callExternalInterface("getGameObject", "world.mapLoadInProgress")) !== "false") return;
        window.__mvsMapAskedAt = 0;
        send({ t: "ext", n: "mvsMapLoad", a: [ms] });
    }
    window.__mvsPerfNow = () => (gov.lastFps || 0) + "|" + ((/wasm (\d+) MB/.exec(String(window.__mvsMem || "")) || [0, 0])[1]);
    function setFpsMeter(on) {
        startFrameCounter();
        if (on) hookDraws();
        if (!on) {
            if (fpsEl) { fpsEl.remove(); fpsEl = null; }
            return;
        }
        if (fpsEl) return;
        fpsEl = document.createElement("div");
        fpsEl.style.cssText = "position:fixed;left:6px;top:6px;z-index:10;padding:2px 6px;border-radius:4px;" +
            "font:bold 13px monospace;color:#7CFC7C;background:rgba(0,0,0,0.55);pointer-events:none";
        fpsEl.textContent = "-- fps";
        document.body.appendChild(fpsEl);
    }
    function applyGraphics() {
        if (!gfx.auto) { gov.level = 0; gov.floor = 0; }
        setPixelRatio(gfx.dpr, governedScale());
        applySmooth();
        if (player) player.style.filter = colourFilters[gfx.filter] || "";
        applyQuality();
        applyCrowd();
        setFpsMeter(!!gfx.fps);
    }
    let resetPending = false;
    function resetGraphics() {
        try { localStorage.removeItem(rendererKey); } catch (e) { }
        Object.assign(gov, { level: 0, floor: 0, beforeHeat: 0, low: 0, good: 0, upWait: 30, gpuBlockUntil: 0, trial: null, gameQuality: "" });
        resetPending = true;
        try {
            const game = (...a) => player.ruffle().callExternalInterface(...a);
            game("setGameObject", "litePreference.data.sCrowd", "auto");
            game("setGameObject", "userPreference.data.quality", "AUTO");
            crowdHold.forget();
            qualityHold.forget();
            if (crowdHold.own() === "auto" && qualityHold.own() === "AUTO") {
                game("setGameObject", "stage.quality", "HIGH");
                game("callGameFunction", "litePreference.flush");
                game("callGameFunction", "userPreference.flush");
                resetPending = false;
            }
        } catch (e) { }
        if (resetPending) { log("[Graphics] reset waits for the game to load"); return; }
        log("[Graphics] reset: crowd auto, quality AUTO, renderer default (was " + activeRenderer + ")");
        if (activeRenderer === "canvas") {
            log("[Graphics] reloading the game to leave the Canvas renderer");
            setTimeout(() => location.reload(), 500);
        }
    }
    function setGraphics(msg) {
        gfx = {
            dpr: Number(msg.dpr) || 0,
            quality: String(msg.quality || ""),
            filter: String(msg.filter || "natural"),
            fps: !!msg.fps,
            auto: msg.auto !== false,
            smooth: Math.max(0, Number(msg.smooth) || 0),
            dev: !!msg.dev,
            heat: msg.heat !== false
        };
        try { applyGraphics(); } catch (e) { log("graphics: " + e); }
        if (lastThermal) { try { setThermal(lastThermal); } catch (e) { } }
    }
    function send(msg) {
        const text = JSON.stringify(msg);
        if (socket && socket.readyState === 1) socket.send(text);
        else if (backlog.length < 500) backlog.push(text);
    }
    function log(message) {
        console.log("[skua]", message);
        send({ t: "log", m: String(message) });
    }
    function setStatus(text) {
        const el = statusEl();
        if (!el) return;
        el.textContent = text || "";
        el.style.display = text ? "block" : "none";
    }
    window.__skuaExt = function (name, args) {
        if (name === "loaded") {
            if (!perf.loaded) send({ t: "ext", n: "mvsGameLoad", a: [Math.round(performance.now())] });
            perf.loaded = true;
            if (!window.__mvsGameLoaded) {
                window.__mvsGameLoaded = true;
                try { window.dispatchEvent(new Event("mvsgameloaded")); } catch (e) { log("gameloaded event: " + e); }
            }
        }
        if (name === "loaded") { setStatus(""); clearLoadError(); setTimeout(() => { if (resetPending) resetGraphics(); }, 0); setTimeout(applyQuality, 0); setTimeout(applyTouchUi, 0); setTimeout(defaultCrowd, 0); setTimeout(migrateCrowd, 0); setTimeout(applyCrowd, 0); setTimeout(defaultUntargetSelf, 0); }
        if (name === "mvsMenu") { try { window.MvsOverlays.menu(args); } catch (e) { log("menu: " + e); } }
        if (name === "mvsDrops") { try { window.MvsOverlays.dropsList(args); } catch (e) { log("drops: " + e); } }
        if (name === "mvsOption") {
            try {
                let raw = args;
                while (Array.isArray(raw)) raw = raw[0];
                const m = /^(\w+):(on|off)$/.exec(String(raw));
                if (m) onMvsOption(m[1], m[2]);
            } catch (e) { log("option: " + e); }
        }
        send({ t: "ext", n: String(name), a: Array.from(args || []) });
        return undefined;
    };
    const loadErrorTitles = {
        "no-connection": "No internet connection",
        "proxy": "Proxy connection problem",
        "not-a-game": "Network login or blocked response",
        "certificate-date": "Check device clock & date",
        "certificate": "Secure connection error",
        "status": "Game server unavailable",
        "slow": "Still loading"
    };
    let loadErrEl = null;
    let loadErrKind = "";
    function clearLoadError() {
        if (loadErrEl) loadErrEl.style.display = "none";
        loadErrKind = "";
    }
    function showLoadError(kind, detail) {
        if (perf.loaded && kind !== "slow") return;
        loadErrKind = kind;
        if (!loadErrEl) {
            loadErrEl = document.createElement("div");
            loadErrEl.id = "mvs-load-error";
            loadErrEl.style.cssText = "position:fixed;left:50%;bottom:14px;transform:translateX(-50%);z-index:99995;max-width:min(92vw,440px);background:rgba(16,14,12,0.94);border:1px solid rgba(234,217,168,0.35);border-radius:10px;padding:12px 14px;color:#F5EFE0;font-family:sans-serif;font-size:13px;box-shadow:0 8px 24px rgba(0,0,0,0.6);display:none;";
            loadErrEl.innerHTML = "<div id='mvs-le-title' style='font-weight:700;color:#FFD34D;margin-bottom:4px;'></div>"
                + "<div id='mvs-le-detail' style='color:#D8CDB8;font-size:12px;line-height:1.35;margin-bottom:10px;'></div>"
                + "<div style='display:flex;gap:8px;justify-content:flex-end;'>"
                + "<button id='mvs-le-dismiss' style='background:rgba(255,255,255,0.08);border:1px solid rgba(255,255,255,0.18);color:#D8CDB8;border-radius:6px;padding:5px 10px;font-size:12px;'>Dismiss</button>"
                + "<button id='mvs-le-retry' style='background:#8B6914;border:1px solid #C89B3C;color:#FFF8E7;border-radius:6px;padding:5px 12px;font-size:12px;font-weight:600;'>Retry</button>"
                + "</div>";
            document.body.appendChild(loadErrEl);
            loadErrEl.querySelector("#mvs-le-dismiss").addEventListener("click", () => {
                if (loadErrKind === "slow") slowDismissedFor = slowSince();
                clearLoadError();
            });
            loadErrEl.querySelector("#mvs-le-retry").addEventListener("click", () => { clearLoadError(); location.reload(); });
        }
        loadErrEl.querySelector("#mvs-le-title").textContent = loadErrorTitles[kind] || "Could not load game";
        loadErrEl.querySelector("#mvs-le-detail").textContent = detail || "Check your connection and try again.";
        loadErrEl.style.display = "block";
    }
    const SLOW_LOAD_MS = 25000;
    let slowDismissedFor = -1;
    function slowSince() {
        if (!perf.loaded) return 0;
        const asked = window.__mvsMapAskedAt;
        if (!asked || !player) return -1;
        try {
            if (String(player.ruffle().callExternalInterface("getGameObject", "world.mapLoadInProgress")) !== "true") return -1;
        } catch (e) { return -1; }
        return asked;
    }
    setInterval(() => {
        if (perf.loaded && !window.__mvsMapAskedAt && loadErrKind !== "slow") return;
        const since = slowSince();
        if (since < 0) {
            if (loadErrKind === "slow") clearLoadError();
            slowDismissedFor = -1;
            return;
        }
        if (loadErrKind && loadErrKind !== "slow") return;
        if (document.hidden || appInBackground || since === slowDismissedFor) return;
        const now = performance.now();
        if (now - Math.max(since, window.__mvsNetAt || 0) < SLOW_LOAD_MS) return;
        if (loadErrKind !== "slow") {
            log("slow load: no answer from the game servers for " + Math.round((now - Math.max(since, window.__mvsNetAt || 0)) / 1000) + " s");
            showLoadError("slow", "This can take a while on a slow connection.");
        }
    }, 1000);
    const downKeys = new Map();
    let syntheticRelease = false;
    window.addEventListener("keydown", e => {
        if (syntheticRelease) return;
        const id = e.code || e.key || String(e.keyCode || 0);
        downKeys.set(id, { key: e.key || "", code: e.code || "", keyCode: e.keyCode || 0 });
    }, true);
    window.addEventListener("keyup", e => {
        if (syntheticRelease) return;
        const id = e.code || e.key || String(e.keyCode || 0);
        downKeys.delete(id);
    }, true);
    function releaseAllKeys() {
        stopRepeat();
        if (downKeys.size === 0) return;
        const target = player || document;
        const entries = Array.from(downKeys.values());
        downKeys.clear();
        syntheticRelease = true;
        try {
            for (const k of entries) {
                target.dispatchEvent(new KeyboardEvent("keyup", {
                    key: k.key, code: k.code, keyCode: k.keyCode, which: k.keyCode, bubbles: true, composed: true
                }));
            }
        } catch (e) { }
        syntheticRelease = false;
    }
    window.addEventListener("blur", releaseAllKeys);
    function redrawNudge() {
        const el = player;
        if (!el) return;
        el.style.width = "calc(100% - 1px)";
        requestAnimationFrame(() => requestAnimationFrame(() => {
            el.style.width = "";
            try { window.dispatchEvent(new Event("resize")); } catch (e) { }
        }));
    }
    let ctxLostTimer = 0;
    let ctxLostWhileHidden = false;
    function scheduleCtxReload(delayMs) {
        clearTimeout(ctxLostTimer);
        ctxLostTimer = setTimeout(() => {
            if (document.hidden || appInBackground || lowMem || window.__mvsNoDraw) {
                ctxLostWhileHidden = true;
                return;
            }
            if (!ctxLostWhileHidden) return;
            let last = 0;
            try { last = Number(sessionStorage.getItem("mvsCtxReload")) || 0; } catch (err) { }
            if (Date.now() - last > 60000) {
                try { sessionStorage.setItem("mvsCtxReload", String(Date.now())); } catch (err) { }
                log("webgl context did not restore in time; reloading");
                location.reload();
            }
        }, delayMs);
    }
    function checkCtxRestoreOnShow() {
        if (!ctxLostWhileHidden || document.hidden || appInBackground || lowMem || window.__mvsNoDraw) return;
        scheduleCtxReload(5000);
    }
    function attachCanvasWatch(p) {
        let tries = 0;
        const probe = () => {
            const c = p && p.shadowRoot ? p.shadowRoot.querySelector("canvas") : null;
            if (!c) {
                if (++tries < 40) setTimeout(probe, 150);
                return;
            }
            if (c.__mvsCtxWatched) return;
            c.__mvsCtxWatched = true;
            c.addEventListener("webglcontextlost", e => {
                e.preventDefault();
                clearTimeout(ctxLostTimer);
                ctxLostTimer = 0;
                ctxLostWhileHidden = true;
                log("webgl context lost" + (document.hidden || appInBackground || lowMem || window.__mvsNoDraw ? " (hidden)" : ""));
                if (document.hidden || appInBackground || lowMem || window.__mvsNoDraw) return;
                setStatus("Restoring graphics...");
                scheduleCtxReload(4000);
            }, false);
            c.addEventListener("webglcontextrestored", () => {
                clearTimeout(ctxLostTimer);
                ctxLostTimer = 0;
                ctxLostWhileHidden = false;
                setStatus("");
                log("webgl context restored");
                redrawNudge();
            }, false);
        };
        probe();
    }
    let keyboardWanted = false;
    let kbCloseTimer = 0;
    let kbBarEl = null;
    let bsDelayTimer = 0;
    let bsRepeatTimer = 0;
    function stopRepeat() {
        clearTimeout(bsDelayTimer);
        clearInterval(bsRepeatTimer);
        bsDelayTimer = 0;
        bsRepeatTimer = 0;
    }
    function pulseKey(key, keyCode) {
        const target = player || document;
        for (const type of ["keydown", "keyup"]) {
            try {
                target.dispatchEvent(new KeyboardEvent(type, {
                    key, code: key, keyCode, which: keyCode, bubbles: true, composed: true, cancelable: true
                }));
            } catch (e) { }
        }
    }
    function showKbBar(show) {
        if (!show) {
            stopRepeat();
            if (kbBarEl) kbBarEl.style.display = "none";
            return;
        }
        if (!kbBarEl) {
            kbBarEl = document.createElement("div");
            kbBarEl.id = "mvs-kb-bar";
            kbBarEl.style.cssText = "position:fixed;top:6px;left:50%;transform:translateX(-50%);z-index:99990;height:32px;padding:0 6px;border-radius:16px;background:rgba(16,14,12,0.88);border:1px solid rgba(234,217,168,0.3);display:none;align-items:center;gap:5px;font-family:sans-serif;box-shadow:0 4px 12px rgba(0,0,0,0.45);touch-action:none;user-select:none;";
            const mkBtn = (label, bg, title) => {
                const b = document.createElement("button");
                b.type = "button";
                b.textContent = label;
                b.title = title;
                b.style.cssText = "height:24px;padding:0 9px;border-radius:12px;border:1px solid rgba(234,217,168,0.22);background:" + bg + ";color:#F5EFE0;font-size:12px;font-weight:600;line-height:22px;cursor:pointer;touch-action:none;";
                b.addEventListener("pointerdown", e => { e.preventDefault(); e.stopPropagation(); });
                return b;
            };
            const bs = mkBtn("\u232B", "rgba(255,255,255,0.09)", "Backspace");
            const startBs = e => {
                e.preventDefault(); e.stopPropagation();
                stopRepeat();
                pulseKey("Backspace", 8);
                bsDelayTimer = setTimeout(() => {
                    bsRepeatTimer = setInterval(() => pulseKey("Backspace", 8), 60);
                }, 450);
            };
            bs.addEventListener("pointerdown", startBs);
            bs.addEventListener("pointerup", stopRepeat);
            bs.addEventListener("pointercancel", stopRepeat);
            bs.addEventListener("pointerleave", stopRepeat);
            const enter = mkBtn("\u21B5 Send", "rgba(200,155,60,0.28)", "Enter / Send");
            enter.addEventListener("pointerdown", e => { e.preventDefault(); e.stopPropagation(); pulseKey("Enter", 13); });
            const hide = mkBtn("\u2715 Hide", "rgba(255,255,255,0.07)", "Hide keyboard");
            hide.addEventListener("pointerdown", e => { e.preventDefault(); e.stopPropagation(); hideKeyboardNow(); });
            kbBarEl.appendChild(bs);
            kbBarEl.appendChild(enter);
            kbBarEl.appendChild(hide);
            document.body.appendChild(kbBarEl);
        }
        kbBarEl.style.display = "flex";
    }
    function hideKeyboardNow() {
        clearTimeout(kbCloseTimer);
        kbCloseTimer = 0;
        const wasWanted = keyboardWanted;
        keyboardWanted = false;
        showKbBar(false);
        const p = player;
        if (p) {
            try { if (p.isVirtualKeyboardFocused && p.isVirtualKeyboardFocused()) p.container.focus({ preventScroll: true }); } catch (e) { }
            try { if (p.virtualKeyboard && p.virtualKeyboard.blur) p.virtualKeyboard.blur(); } catch (e) { }
        }
        if (wasWanted) send({ t: "keyboardState", open: false });
    }
    function focusKeyboard(p) {
        setTimeout(() => {
            if (!keyboardWanted) return;
            if (!p.isVirtualKeyboardFocused()) p.virtualKeyboard.focus({ preventScroll: true });
            showKbBar(true);
            send({ t: "keyboard" });
        }, 0);
    }
    window.__skuaKeyboard = {
        dismiss() { if (keyboardWanted || (kbBarEl && kbBarEl.style.display !== "none")) hideKeyboardNow(); },
        openVirtualKeyboard(p) {
            try {
                if (loginLocked) return;
                clearTimeout(kbCloseTimer);
                kbCloseTimer = 0;
                keyboardWanted = true;
                if (!p.__skuaKeyboard) {
                    p.__skuaKeyboard = true;
                    p.container.addEventListener("mousedown", e => {
                        if (keyboardWanted && p.isVirtualKeyboardFocused()) e.preventDefault();
                    });
                    p.container.addEventListener("focus", () => focusKeyboard(p));
                    if (p.virtualKeyboard) {
                        p.virtualKeyboard.addEventListener("beforeinput", e => {
                            if (e.inputType === "deleteContentBackward") {
                                e.preventDefault();
                                pulseKey("Backspace", 8);
                            } else if (e.inputType === "insertLineBreak" || e.inputType === "insertParagraph") {
                                e.preventDefault();
                                pulseKey("Enter", 13);
                            }
                        }, true);
                    }
                }
                focusKeyboard(p);
            } catch (e) { log("keyboard: " + e); }
        },
        closeVirtualKeyboard(p) {
            try {
                clearTimeout(kbCloseTimer);
                kbCloseTimer = setTimeout(() => {
                    try {
                        kbCloseTimer = 0;
                        keyboardWanted = false;
                        showKbBar(false);
                        if (p.isVirtualKeyboardFocused()) p.container.focus({ preventScroll: true });
                        send({ t: "keyboardState", open: false });
                    } catch (e) { log("keyboard: " + e); }
                }, 130);
            } catch (e) { log("keyboard: " + e); }
        }
    };
    let streamer = null;
    let streamerShown = "";
    let streamerTimer = 0;
    function applyStreamer(on) {
        const r = player && player.ruffle();
        if (!r || r.callExternalInterface("isNull", "world.myAvatar.pMC.pname") !== "false") return;
        const get = path => { try { return JSON.parse(r.callExternalInterface("getGameObject", path)); } catch (e) { return null; } };
        const set = (path, text) => {
            const current = get(path);
            if (typeof current === "string" && current !== text) r.callExternalInterface("setGameObject", path, text);
        };
        const real = String(get("world.myAvatar.objData.strUsername") || "");
        if (!real) return;
        const guild = get("world.myAvatar.objData.guild.Name");
        const name = on ? streamer.name : real;
        const tag = get("world.myAvatar.pMC.pname.ti.text");
        set("world.myAvatar.pMC.pname.ti.text", (String(tag).startsWith("<AFK> ") ? "<AFK> " : "") + name);
        set("world.myAvatar.pMC.pname.tg.text", on ? "< " + streamer.guild + " >" : guild ? "< " + guild + " >" : "");
        set("world.rootClass.ui.mcPortrait.strName.text", name.toUpperCase());
        const shown = on ? real : streamerShown;
        if (shown && get("world.rootClass.ui.mcPortraitTarget.strName.text") === shown.toUpperCase())
            set("world.rootClass.ui.mcPortraitTarget.strName.text", name.toUpperCase());
    }
    function beatStreamer() {
        const r = player && player.ruffle();
        if (!r) return;
        try {
            r.callExternalInterface("setGameObject", "litePreference.data.mvsStreamer",
                streamer ? streamer.name + "\t" + streamer.guild + "\t" + Date.now() : "");
        } catch (e) { }
    }
    function setStreamer(msg) {
        const next = msg.on ? { name: String(msg.name), guild: String(msg.guild) } : null;
        if (JSON.stringify(next) === JSON.stringify(streamer)) return;
        streamer = next;
        window.__mvsStreamerOn = !!streamer;
        clearInterval(streamerTimer);
        streamerTimer = 0;
        try {
            if (streamer) {
                streamerShown = streamer.name;
                beatStreamer();
                streamerTimer = setInterval(() => { try { beatStreamer(); } catch (e) { } }, 1000);
            } else {
                beatStreamer();
                applyStreamer(false);
                setTimeout(() => { try { if (!streamer) applyStreamer(false); } catch (e) { } }, 80);
            }
        } catch (e) { log("streamer: " + e); }
        try { syncLoginLock(); } catch (e) { log("login lock: " + e); }
    }
    let loginLocked = false;
    let loginTimer = 0;
    function syncLoginLock() {
        const r = player && player.ruffle();
        let onLogin = false;
        try {
            onLogin = !!r && r.callExternalInterface("isNull", "mcLogin.stage") === "false";
        } catch (e) { }
        loginLocked = !!streamer && onLogin;
        if (loginLocked && keyboardWanted) {
            keyboardWanted = false;
            try { document.activeElement && document.activeElement.blur(); } catch (e) { }
        }
        if (!streamer && loginTimer) { clearInterval(loginTimer); loginTimer = 0; }
        if (streamer && !loginTimer) loginTimer = setInterval(() => { try { syncLoginLock(); } catch (e) { } }, 250);
    }
    function setMuted(reason, on) {
        try {
            if (on) muteReasons.add(reason); else muteReasons.delete(reason);
            const muted = muteReasons.size > 0;
            syncAudioSuspend(muted);
            const r = player && player.ruffle();
            if (!r) return;
            if (muted) {
                if (mutedVolume === null) { mutedVolume = r.volume; r.volume = 0; }
            } else if (mutedVolume !== null) {
                r.volume = mutedVolume;
                mutedVolume = null;
            }
        } catch (e) { log("mute: " + e); }
    }
    let appInBackground = false;
    window.__mvsUpdateNoDraw = function () {
        window.__mvsNoDraw = !!(window.__mvsBotOnly || appInBackground);
        applySmooth();
    };
    function handle(msg) {
        switch (msg.t) {
            case "call": {
                let reply;
                try {
                    if (!player) throw new Error("player not ready");
                    const v = player.ruffle().callExternalInterface(msg.f, ...(msg.a || []));
                    reply = { t: "ret", id: msg.id, v: v === undefined ? null : v };
                } catch (e) {
                    reportWasmTrap("ext:" + (msg.f || "call"), e);
                    reply = { t: "ret", id: msg.id, e: String((e && e.message) || e) };
                }
                send(reply);
                break;
            }
            case "batch": {
                let reply;
                try {
                    if (!player) throw new Error("player not ready");
                    const r = player.ruffle();
                    const out = (msg.c || []).map(c => {
                        try {
                            const v = r.callExternalInterface(c.f, ...(c.a || []));
                            return { v: v === undefined ? null : v };
                        } catch (e) {
                            reportWasmTrap("ext:" + (c.f || "batch"), e);
                            return { e: String((e && e.message) || e) };
                        }
                    });
                    reply = { t: "ret", id: msg.id, v: out };
                } catch (e) {
                    reportWasmTrap("ext:" + (msg.f || "call"), e);
                    reply = { t: "ret", id: msg.id, e: String((e && e.message) || e) };
                }
                send(reply);
                break;
            }
            case "botOnly":
                try { window.MvsOverlays.botOnly(!!msg.v, false); } catch (e) { log("botOnly: " + e); }
                window.__mvsUpdateNoDraw();
                break;
            case "background":
                appInBackground = !!msg.v;
                if (appInBackground) {
                    releaseAllKeys();
                    try { if (window.MvsGamepad) window.MvsGamepad.release(); } catch (e) { }
                }
                window.__mvsUpdateNoDraw();
                setMuted("app", appInBackground);
                if (!!window.__mvsBackground !== appInBackground) {
                    window.__mvsBackground = appInBackground;
                    try { document.dispatchEvent(new Event("visibilitychange")); } catch (e) { log("background: " + e); }
                }
                if (appInBackground) {
                    if (lowMemWanted) { lowMemWanted = false; enterLowMem(); }
                    try { if (window.MvsOverlays && window.MvsOverlays.trimCache) window.MvsOverlays.trimCache(10); } catch (e) { }
                    try { if (window.MvsAuras && window.MvsAuras.trimCache) window.MvsAuras.trimCache(false); } catch (e) { }
                } else {
                    lowMemWanted = false;
                    if (lowMem || gpuCanvas) exitLowMem();
                    else checkCtxRestoreOnShow();
                    ensureRaf();
                }
                break;
            case "lowmem":
                if (msg.v && !appInBackground && !document.hidden) {
                    lowMemWanted = true;
                    log("lowmem held (page not told it is in the background yet)");
                    break;
                }
                lowMemWanted = false;
                if (!msg.v) {
                    if (lowMem || gpuCanvas) {
                        exitLowMem();
                        log("lowmem false, ratio " + window.devicePixelRatio);
                    }
                    break;
                }
                enterLowMem();
                break;
            case "reload":
                clearLoadError();
                location.reload();
                break;
            case "loadError":
                showLoadError(msg.kind, msg.detail);
                break;
            case "loadClear":
                clearLoadError();
                break;
            case "hideKeyboard":
                hideKeyboardNow();
                break;
            case "releaseKeys":
                releaseAllKeys();
                try { if (window.MvsGamepad) window.MvsGamepad.release(); } catch (e) { }
                break;
            case "gamepad":
                try { if (window.MvsGamepad) window.MvsGamepad.handle(msg); } catch (e) { log("gamepad: " + e); }
                break;
            case "redraw":
                redrawNudge();
                break;
            case "powerSave":
                gov.powerSave = !!msg.on;
                applySmooth();
                break;
            case "audioMute":
                setMuted(String(msg.reason || "focus"), !!msg.on);
                break;
            case "memoryPressure": {
                const lvl = Number(msg.level) || 0;
                const keep = lvl >= 3 ? 0 : lvl >= 2 ? 20 : 60;
                try { if (window.MvsOverlays && window.MvsOverlays.trimCache) window.MvsOverlays.trimCache(keep); } catch (e) { }
                try { if (window.MvsAuras && window.MvsAuras.trimCache) window.MvsAuras.trimCache(lvl >= 3); } catch (e) { }
                break;
            }
            case "mapShed":
                try { if (window.MvsOverlays && window.MvsOverlays.trimCache) window.MvsOverlays.trimCache(40); } catch (e) { }
                try { if (window.MvsAuras && window.MvsAuras.trimCache) window.MvsAuras.trimCache(false); } catch (e) { }
                break;
            case "quick":
                try { window.__quick.toggle(); } catch (e) { log("quick: " + e); }
                break;
            case "gameopts":
                try { window.__gameOpts.toggle(); } catch (e) { log("gameopts: " + e); }
                break;
            case "loadouts":
                try { window.__mvsLoadouts.update(msg); } catch (e) { log("loadouts: " + e); }
                break;
            case "loadoutItems":
                try { window.__mvsLoadouts.items(msg); } catch (e) { log("loadouts: " + e); }
                break;
            case "keyboardGone":
                if (keyboardWanted) hideKeyboardNow();
                break;
            case "loadoutsPanel":
                try { window.__mvsLoadouts.toggle(); } catch (e) { log("loadouts: " + e); }
                break;
            case "quality":
                try { player.ruffle().config = Object.assign({}, player.ruffle().config, { quality: msg.v }); } catch (e) { log(e); }
                break;
            case "visible":
                if (!msg.v) {
                    releaseAllKeys();
                    try { if (window.MvsGamepad) window.MvsGamepad.release(); } catch (e) { }
                }
                document.getElementById("player").style.visibility = msg.v ? "visible" : "hidden";
                break;
            case "streamer":
                setStreamer(msg);
                break;
            case "graphics":
                setGraphics(msg);
                break;
            case "resetGraphics":
                resetGraphics();
                break;
            case "drops":
                try { window.MvsOverlays.toggleDrops(); } catch (e) { log("drops: " + e); }
                break;
            case "thermal":
                try { setThermal(msg); } catch (e) { log("thermal: " + e); }
                break;
            case "targetFps":
                try { setTargetFps(msg.fps); } catch (e) { log("targetFps: " + e); }
                break;
            case "turnInAsk":
                try { window.MvsOverlays.turnInAsk(msg); } catch (e) { log("turnInAsk: " + e); }
                break;
            case "turnInToast":
                try { window.MvsOverlays.turnInToast(msg.text); } catch (e) { log("turnInToast: " + e); }
                break;
            case "scriptStatus":
                try { window.MvsOverlays.scriptStatus(msg); } catch (e) { log("scriptStatus: " + e); }
                break;
        }
    }
    function connect() {
        if (typeof WebSocket !== "function") {
            recordHostEvent("This WebView could not open the MVS control connection.");
            setStatus("This WebView does not support WebSockets.");
            return;
        }
        try {
            socket = new WebSocket(base.replace(/^http/, "ws") + "ws/ctl");
        } catch (err) {
            recordHostEvent("MVS control connection could not open. Retrying.");
            setTimeout(connect, 1000);
            return;
        }
        socket.onopen = () => {
            const pending = backlog;
            backlog = [];
            pending.forEach(t => socket.send(t));
        };
        socket.onmessage = e => {
            try { handle(JSON.parse(e.data)); } catch (err) { log("bad message: " + err); }
        };
        socket.onclose = () => setTimeout(connect, 1000);
    }
    async function boot() {
        if (window.MvsOverlays) window.MvsOverlays.init(() => player);
        connect();
        let cfg = { socketProxy: [], quality: "medium", frameRate: 0 };
        try {
            cfg = await (await nativeFetch(base + "config.json")).json();
        } catch (e) {
            log("config load failed: " + e);
        }
        legacyWebView = !!cfg.legacyWebView;
        touchRowH = Number(cfg.touchRowH) || 0;
        const consts = {};
        if (window.__mvsOpts.mvsLongDash) consts["MoveInput.DASH_PX"] = 540;
        if (touchRowH > 0 && window.__mvsOpts.mvsBigUi) {
            consts["LPFFrameInvAQ.ROW_H"] = touchRowH;
        }
        window.__mvsAs3Consts = consts;
        window.__arglaxNoBatch = true;
        const keep = String(cfg.engineMemory || "fork").toLowerCase();
        const kept = name => keep === "fork" || keep.split(",").indexOf(name) >= 0;
        window.__mvsUpstreamLibraries = !kept("libs");
        window.__mvsStrongDicts = !kept("dicts");
        window.__mvsStrongHandlers = !kept("handlers");
        log("engine memory features kept on: " + (["libs", "dicts", "handlers"].filter(kept).join(", ") || "none (stock Ruffle)"));
        window.addEventListener("error", e => {
            log("page error: " + e.message);
            handleEnginePanic(e.message, e.error && e.error.stack);
        });
        setInterval(() => { if (window.__mvsMem) log("memory: " + window.__mvsMem); }, 60000);
        window.addEventListener("unhandledrejection", e => {
            const reason = e.reason;
            const msg = reason && reason.message || reason;
            log("unhandled rejection: " + msg);
            handleEnginePanic(msg, reason && reason.stack);
        });
        document.addEventListener("visibilitychange", () => {
            setMuted("page", document.hidden);
            if (document.hidden) releaseAllKeys();
            else {
                checkCtxRestoreOnShow();
                ensureRaf();
                if (streamer) beatStreamer();
            }
        });
        screenRatioCap = cfg.maxPixelRatio > 0 ? cfg.maxPixelRatio : 0;
        if (cfg.maxPixelRatio > 0 && window.devicePixelRatio > cfg.maxPixelRatio) {
            const cap = cfg.maxPixelRatio;
            Object.defineProperty(window, "devicePixelRatio", { get: () => cap, configurable: true });
        }
        setStatus("Loading game client...");
        const ruffle = window.RufflePlayer.newest();
        player = ruffle.createPlayer();
        document.getElementById("player").appendChild(player);
        try { applyGraphics(); } catch (e) { log("graphics: " + e); }
        const options = {
            url: base + "skua.swf",
            autoplay: "on",
            unmuteOverlay: "hidden",
            splashScreen: false,
            contextMenu: "off",
            letterbox: "on",
            scale: "showAll",
            logLevel: "warn",
            allowScriptAccess: true,
            allowNetworking: "all",
            openUrlMode: "allow",
            warnOnUnsupportedContent: false,
            showSwfDownload: false,
            maxExecutionDuration: 30,
            backgroundExecutionMode: "mainThread",
            quality: cfg.quality || "medium",
            socketProxy: cfg.socketProxy || []
        };
        if (cfg.frameRate > 0) options.frameRate = cfg.frameRate;
        const chosenRenderer = savedRenderer();
        const renderer = chosenRenderer && chosenRenderer.value !== "auto" ? chosenRenderer.value : cfg.preferredRenderer;
        if (renderer) options.preferredRenderer = renderer;
        if (cfg.legacyWebView && cfg.canvasFallback) {
            options.preferredRenderer = "canvas";
            log("[Graphics] old WebView: using Canvas for this load after an engine failure");
        }
        activeRenderer = options.preferredRenderer || "auto";
        try {
            attachCanvasWatch(player);
            await player.ruffle().load(options);
            if (gov.targetRate > 0) setTargetFps(gov.targetRate);
            if (streamer) beatStreamer();
            attachCanvasWatch(player);
        } catch (e) {
            log("start failed: " + e);
            await engineInitFailed(e);
        }
    }
    let initReported = false;
    const seriousErrors = [];
    (() => {
        const original = console.error.bind(console);
        console.error = (...args) => {
            try {
                const text = args.map(a => String(a && a.stack || a)).join(" ");
                if (/Serious error|panick|wasm|WebAssembly/i.test(text) && seriousErrors.length < 8) seriousErrors.push(text.slice(0, 600));
            } catch (err) { }
            return original(...args);
        };
    })();
    function initKind(text) {
        if (/out of memory|RangeError.*(memory|allocat)|WebAssembly\.Memory|could not allocate/i.test(text)) return "OutOfMemory";
        if (/MIME|application\/wasm/i.test(text)) return "WasmMimeType";
        if (/HTTP Status is not OK|\b404\b|NetworkError|Failed to fetch|fetch.*failed/i.test(text)) return "WasmNotFound";
        if (/CompileError|LinkError|wasm validation|magic word/i.test(text)) return "InvalidWasm";
        if (/Content Security|unsafe-eval/i.test(text)) return "CSPConflict";
        if (/is not a function|undefined is not|Cannot read prop/i.test(text)) return "JavascriptConflict";
        if (/WebGL|wgpu|renderer|canvas/i.test(text)) return "Renderer";
        if (/swf|movie/i.test(text)) return "SwfLoad";
        return "Unknown";
    }
    async function engineInitFailed(e) {
        let retried = 0;
        try { retried = Number(sessionStorage.getItem("mvsInitReload")) || 0; } catch (err) { }
        const retry = Date.now() - retried > 180000;
        if (!initReported) {
            initReported = true;
            try {
                const chain = [];
                for (let x = e, i = 0; x && i < 4; x = x.cause, i++)
                    chain.push((x.name || (x.constructor && x.constructor.name) || "Error") + ": " + (x.message || String(x)) + "\n" + String(x.stack || "").slice(0, 2500));
                const message = (e && (e.message || String(e))) || "unknown";
                const all = chain.join("\n") + "\n" + seriousErrors.join("\n");
                const kind = initKind(all);
                let wasm = "none seen";
                try {
                    const entries = performance.getEntriesByType("resource").filter(r => /\.wasm(\?|$)/.test(r.name));
                    const last = entries[entries.length - 1];
                    if (last) {
                        wasm = last.name + " status " + (last.responseStatus || "?") + ", " +
                            Math.round((last.transferSize || last.encodedBodySize || 0) / 1024) + " KB, " + Math.round(last.duration) + " ms";
                        try {
                            const r = await fetch(last.name, { method: "HEAD", cache: "no-store" });
                            wasm += "; recheck " + r.status + " " + (r.headers.get("content-type") || "?");
                        } catch (err) { wasm += "; recheck failed: " + err; }
                    }
                } catch (err) { }
                let version = "?";
                try { version = (await (await fetch(base + "ruffle/VERSION", { cache: "no-store" })).text()).trim().slice(0, 200); } catch (err) { }
                const details = [
                    "kind: " + kind,
                    "time: " + new Date().toISOString(),
                    "ruffle: " + version,
                    "wasm: " + wasm,
                    "webview: " + ((/Chrome\/([\d.]+)/.exec(navigator.userAgent) || [0, "?"])[1]),
                    "js heap: " + (performance.memory ? Math.round(performance.memory.usedJSHeapSize / 1048576) + "/" + Math.round(performance.memory.jsHeapSizeLimit / 1048576) + " MB" : "?"),
                    "reload: " + (retry ? "trying once" : "already tried, giving up"),
                    "",
                    all
                ].join("\n");
                log("game engine failed to start (" + kind + "): " + message);
                send({ t: "ext", n: "mvsEngineInit", a: [kind + "\n" + String(message).replace(/\s+/g, " ").slice(0, 400) + "\n" + details.slice(0, 7000)] });
            } catch (err) { log("init report: " + err); }
        }
        if (retry) {
            try { sessionStorage.setItem("mvsInitReload", String(Date.now())); } catch (err) { }
            setStatus("The game couldn't start. Trying again...");
            setTimeout(() => location.reload(), 2500);
        } else {
            setStatus("The game couldn't start. Close MVS and open it again.");
            showLoadError("no-connection", String((e && e.message) || e));
            log("load failed: " + e);
        }
    }
    window.SkuaBridge = {
        boot,
        log,
        rendererOptions,
        addonUnavailable: function (name) {
            if (["overlays.js", "touchscroll.js", "chatscroll.js", "auraoverlay.js", "gameopts.js", "quick.js", "loadouts.js", "icons.js"].includes(name)) {
                recordHostEvent("MVS add-on could not load: " + name);
            }
        }
    };
})();
