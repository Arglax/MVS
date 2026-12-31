(function () {
    "use strict";
    if (window.__mvsLoadouts) return;
    const ROWS = [["cls", "Class", "\u2694"], ["armor", "Armor", "\u25C8"], ["helm", "Helm", "\u265B"],
        ["weapon", "Weapon", "\u2692"], ["cape", "Cape", "\u2691"], ["potion", "Potion", "\u2697"]];
    const T = "\uFE0E";
    const LABEL = Object.fromEntries(ROWS.map(r => [r[0], r[1]]));
    let root = null, state = null, note = "", noteOk = true, editing = -1, armedClear = -1, armTimer = 0, waiting = false;
    let view = "slots", pick = null;
    function esc(t) { return String(t == null ? "" : t).replace(/[&<>"]/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;" }[c])); }
    function gameBox() {
        const p = document.querySelector("ruffle-player");
        const c = p && p.shadowRoot ? p.shadowRoot.querySelector("canvas") : null;
        const r = (c || p) ? (c || p).getBoundingClientRect() : null;
        if (!r || r.width < 50 || r.height < 50) return { x: 0, y: 0, w: window.innerWidth, h: window.innerHeight };
        const k = Math.min(r.width / 960, r.height / 550), w = 960 * k, h = 550 * k;
        return { x: r.left + (r.width - w) / 2, y: r.top + (r.height - h) / 2, w, h };
    }
    function ask(op, slot, name, piece) {
        if (!window.__skuaExt) { note = "Loadouts are not ready yet."; noteOk = false; render(); return; }
        waiting = op !== "list" && op !== "items";
        try { window.__skuaExt("mvsLoadout", [JSON.stringify({ op, slot, name: name || "", piece: piece || "" })]); }
        catch (e) { console.warn("loadouts: request failed", e); note = "Loadouts are not ready yet."; noteOk = false; waiting = false; }
        render();
    }
    function css() {
        if (document.getElementById("loadouts-css")) return;
        const s = document.createElement("style");
        s.id = "loadouts-css";
        s.textContent = `
.lo { position: fixed; z-index: 61; display: flex; flex-direction: column; box-sizing: border-box;
  border: 3px double #C9A042; border-radius: 14px; background: linear-gradient(180deg, #16120E, #0A0807);
  box-shadow: 0 0 0 1px #000, 0 0 0 3px #3E2C0E, inset 0 0 0 1px rgba(255,220,140,.22), 0 10px 30px rgba(0,0,0,.85);
  color: #EDE3CC; font: 13px/1.3 system-ui, sans-serif; user-select: none; -webkit-user-select: none; touch-action: pan-y; }
.lo .hd { flex: none; display: flex; align-items: center; gap: 8px; padding: 6px 8px 6px 14px;
  border-bottom: 1px solid rgba(201,160,66,.55); background: linear-gradient(180deg, rgba(70,50,20,.55), rgba(20,14,8,0)); border-radius: 11px 11px 0 0; }
.lo .hd b { flex: 1; color: #FFF; font: 700 20px/1.1 Georgia, "Times New Roman", "Noto Serif", serif; letter-spacing: .08em;
  text-shadow: 0 2px 0 #000, 0 0 8px rgba(201,160,66,.45); }
.lo .rd { flex: none; width: 40px; height: 40px; border-radius: 50%; padding: 0; border: 2px solid #E3B94F; color: #FFF;
  font: 800 17px system-ui, sans-serif; text-shadow: 0 1px 1px #000;
  background: radial-gradient(circle at 50% 28%, #F27560 0%, #C42D1E 45%, #7A1009 100%);
  box-shadow: 0 0 0 1px #000, inset 0 1px 0 rgba(255,220,200,.55), 0 2px 5px rgba(0,0,0,.6); }
.lo .rd.q { background: radial-gradient(circle at 50% 28%, #4A3C2C 0%, #1C1712 60%, #0A0806 100%); color: #F2D27A; }
.lo .rd.q.on { background: radial-gradient(circle at 50% 28%, #F0D27A, #B8913A 60%, #6E531C); color: #1A1206; text-shadow: none; }
.lo .bd { flex: 1; overflow-y: auto; padding: 10px; overscroll-behavior: contain; }
.lo .grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(250px, 1fr)); gap: 9px; align-content: start; }
.lo .card { border: 1px solid #3E321F; border-radius: 10px; background: linear-gradient(180deg, #1C1712, #120F0B);
  box-shadow: inset 0 1px 0 rgba(255,230,170,.08); padding: 8px; display: flex; flex-direction: column; gap: 6px; }
.lo .card.empty { border-style: dashed; }
.lo .nm { display: flex; align-items: center; gap: 6px; min-height: 32px; }
.lo .nm span { flex: 1; color: #FFF; font: 700 15px Georgia, "Times New Roman", "Noto Serif", serif; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
.lo .nm i { flex: none; font-style: normal; color: #B9A47A; font-size: 10.5px; letter-spacing: .14em; text-transform: uppercase; }
.lo input { flex: 1; min-width: 0; min-height: 40px; box-sizing: border-box; padding: 0 10px; border: 1px solid #8A6A2E; border-radius: 7px;
  background: #050403; color: #EDE3CC; font: 14px system-ui, sans-serif; user-select: text; -webkit-user-select: text; }
.lo .pc { display: grid; grid-template-columns: 22px 56px 1fr 14px; align-items: center; gap: 6px; width: 100%; min-height: 34px; padding: 2px 8px;
  box-sizing: border-box; border: 1px solid #2E2518; border-radius: 6px; background: rgba(0,0,0,.35); color: #EDE3CC; text-align: left; font: 12.5px system-ui, sans-serif; }
.lo .pc:active { border-color: #C9A042; background: rgba(201,160,66,.14); }
.lo .pc .ic { color: #D9B45A; text-align: center; font-size: 15px; }
.lo .pc .lb { color: #B9A47A; font-size: 11.5px; }
.lo .pc .v { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
.lo .pc .v.no { color: #6B6150; font-style: italic; }
.lo .pc .ch { color: #8A6A2E; font-size: 15px; }
.lo .pcs { display: flex; flex-direction: column; gap: 3px; }
.lo .bt { display: grid; grid-template-columns: 1fr 1fr; gap: 6px; }
.lo .rb, .lo .db { min-height: 44px; padding: 0 8px; border-radius: 7px; font: 700 13px system-ui, sans-serif; }
.lo .rb { border: 1px solid #E3B94F; color: #FFF; text-shadow: 0 1px 1px #000;
  background: linear-gradient(180deg, #E8604A 0%, #BC2C1E 48%, #921A10 52%, #6E0F08 100%);
  box-shadow: 0 0 0 1px #000, inset 0 1px 0 rgba(255,215,195,.55); }
.lo .db { border: 1px solid #8A6A2E; color: #EDE3CC; background: linear-gradient(180deg, #2C241B, #15110C); box-shadow: inset 0 1px 0 rgba(255,230,170,.12); }
.lo .db.warn { color: #F6C2B0; border-color: #A6503A; }
.lo button:disabled { opacity: .4; }
.lo button:active:not(:disabled) { transform: scale(.97); }
.lo h4 { margin: 4px 2px 8px; color: #D9B45A; font: 700 11.5px system-ui, sans-serif; letter-spacing: .22em; text-transform: uppercase; }
.lo .pk { display: flex; flex-direction: column; gap: 8px; }
.lo .pk .top { display: flex; gap: 8px; align-items: center; }
.lo .pk .top .db { flex: none; min-width: 84px; }
.lo .pl { display: grid; grid-template-columns: repeat(auto-fill, minmax(220px, 1fr)); gap: 5px; }
.lo .it { display: flex; align-items: center; gap: 8px; min-height: 48px; padding: 4px 10px; box-sizing: border-box; border: 1px solid #3E321F; border-radius: 7px;
  background: linear-gradient(180deg, #1C1712, #120F0B); color: #EDE3CC; text-align: left; font: 600 13px system-ui, sans-serif; }
.lo .it span { flex: 1; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
.lo .it b { flex: none; width: 18px; color: #F2CF68; }
.lo .it.cur { border-color: #E3B94F; background: linear-gradient(180deg, #3A2C14, #1C150B); color: #FFE7A8; }
.lo .it.none span { color: #B9A47A; font-style: italic; }
.lo .msg { padding: 14px 6px; color: #B9A47A; }
.lo .hp p { margin: 0 2px 8px; color: #E4D8BC; }
.lo .hp ol { margin: 0 0 12px; padding-left: 22px; color: #E4D8BC; }
.lo .hp li { margin: 0 0 5px; }
.lo .hp em { font-style: normal; color: #F2CF68; font-weight: 700; }
.lo .ft { flex: none; min-height: 20px; padding: 7px 14px 9px; border-top: 1px solid rgba(201,160,66,.35); color: #CDBF9F; font-size: 12px; }
.lo .ft.bad { color: #F0A08A; }`;
        document.head.appendChild(s);
    }
    function place() {
        if (!root || root.style.display === "none") return;
        const b = gameBox();
        const w = Math.min(b.w - 16, 840), h = Math.min(b.h - 16, Math.max(260, b.h * 0.92));
        root.style.width = w + "px";
        root.style.height = h + "px";
        root.style.left = Math.round(b.x + (b.w - w) / 2) + "px";
        root.style.top = Math.round(b.y + (b.h - h) / 2) + "px";
    }
    function busy() { return !!(state && state.busy) || waiting; }
    function card(s, i) {
        const b = busy();
        const name = editing === i
            ? `<input type="text" maxlength="24" value="${esc(s.name)}" autocomplete="off" spellcheck="false"><button class="rb" data-a="ok" data-i="${i}">OK</button>`
            : `<span>${esc(s.name)}</span><i>${s.empty ? "empty" : "slot " + (i + 1)}</i>`;
        const pieces = ROWS.map(([k, label, icon]) =>
            `<button class="pc" data-a="pick" data-i="${i}" data-p="${k}"${b ? " disabled" : ""}><span class="ic">${icon}${T}</span><span class="lb">${label}</span>` +
            `<span class="v${s[k] ? "" : " no"}">${s[k] ? esc(s[k]) : k === "cls" ? "pick a class" : "none"}</span><span class="ch">\u203A</span></button>`).join("");
        return `<div class="card${s.empty ? " empty" : ""}"><div class="nm">${name}</div><div class="pcs">${pieces}</div>` +
            `<div class="bt"><button class="rb" data-a="equip" data-i="${i}"${s.empty || b ? " disabled" : ""}>Equip</button>` +
            `<button class="rb" data-a="save" data-i="${i}"${b ? " disabled" : ""}>Save current gear</button>` +
            `<button class="db" data-a="rename" data-i="${i}"${b ? " disabled" : ""}>Rename</button>` +
            `<button class="db warn" data-a="clear" data-i="${i}"${s.empty || b ? " disabled" : ""}>${armedClear === i ? "Tap again" : "Clear"}</button></div></div>`;
    }
    function pickList() {
        const q = pick.filter.trim().toLowerCase();
        if (!pick.items) return `<div class="msg">Reading your inventory...</div>`;
        let html = "";
        if (pick.piece !== "cls" && !q)
            html += `<button class="it none${pick.current ? "" : " cur"}" data-a="set" data-n=""><b>${pick.current ? "" : "\u2713"}</b><span>None</span></button>`;
        const list = pick.items.filter(n => !q || n.toLowerCase().includes(q));
        html += list.map(n => {
            const cur = !!pick.current && n.toLowerCase() === pick.current.toLowerCase();
            return `<button class="it${cur ? " cur" : ""}" data-a="set" data-n="${esc(n)}"><b>${cur ? "\u2713" : ""}</b><span>${esc(n)}</span></button>`;
        }).join("");
        if (!list.length) html += `<div class="msg">${pick.items.length ? "Nothing matches that search." : "No " + LABEL[pick.piece].toLowerCase() + " in your inventory. Items in the bank do not show here: take them out first."}</div>`;
        return html;
    }
    function drawPick(bd) {
        const slotName = state && state.slots && state.slots[pick.slot] ? state.slots[pick.slot].name : "Slot " + (pick.slot + 1);
        bd.innerHTML = `<div class="pk"><div class="top"><button class="db" data-a="back">\u2039 Back</button>` +
            `<input type="search" placeholder="Search ${esc(LABEL[pick.piece].toLowerCase())}" autocomplete="off" spellcheck="false" value="${esc(pick.filter)}"></div>` +
            `<h4>Choose ${esc(LABEL[pick.piece])} \u00B7 ${esc(slotName)}</h4><div class="pl">${pickList()}</div></div>`;
        const inp = bd.querySelector("input");
        inp.addEventListener("input", () => { pick.filter = inp.value; bd.querySelector(".pl").innerHTML = pickList(); });
    }
    function drawHelp(bd) {
        bd.innerHTML = `<div class="hp">
<h4>What is a loadout?</h4>
<p>A loadout is a full outfit kept in one slot: a class, armor, helm, weapon, cape and a potion. You get five slots for each character on this phone.</p>
<h4>Save what you wear</h4>
<ol><li>Put on the gear you want, including a class.</li><li>Tap <em>Save current gear</em> on a slot.</li><li>Tap <em>Rename</em> to give it a name like Farming, type it, then tap <em>OK</em>.</li></ol>
<h4>Pick single items</h4>
<ol><li>Tap a line in a slot, like <em>Helm</em>.</li><li>A list of the helms in your inventory opens. Type in the box to search.</li><li>Tap one to put it in the slot, or tap <em>None</em> to leave that piece out. A class cannot be left out.</li></ol>
<h4>Put it on</h4>
<ol><li>Tap <em>Equip</em> on a slot.</li><li>Wait a moment: the game lets you change one piece at a time, so MVS waits between pieces.</li></ol>
<h4>When it says no</h4>
<p><em>Stop the running script first</em>: a script changes gear by itself, so MVS will not swap gear under it. Stop the script, then tap <em>Equip</em> again.</p>
<p><em>Not found in your inventory</em>: that item is not in your bag (it may be in the bank, or sold). The other pieces are still put on. Take the item out of the bank, or pick another one.</p>
<p>To empty a slot, tap <em>Clear</em> twice.</p></div>`;
    }
    function render() {
        if (!root) return;
        root.querySelector(".rd.q").classList.toggle("on", view === "help");
        const bd = root.querySelector(".bd");
        const slots = state && Array.isArray(state.slots) ? state.slots : [];
        if (view === "help") drawHelp(bd);
        else if (state && !state.inGame) bd.innerHTML = `<div class="msg">Log in to a character to use loadouts.</div>`;
        else if (view === "pick" && pick) drawPick(bd);
        else if (!slots.length) bd.innerHTML = `<div class="msg">Loading your loadouts...</div>`;
        else bd.innerHTML = `<div class="grid">` + slots.map(card).join("") + `</div>`;
        const ft = root.querySelector(".ft");
        ft.textContent = note || (view === "pick" ? "Only items in your inventory are listed." : "Save your gear in a slot, then tap Equip to put it all back on.");
        ft.classList.toggle("bad", !!note && !noteOk);
        if (editing >= 0 && view === "slots") {
            const inp = bd.querySelector(".nm input");
            if (inp) { inp.focus(); inp.select(); }
        }
    }
    function act(a, i, btn) {
        if (a !== "clear") { armedClear = -1; clearTimeout(armTimer); }
        switch (a) {
            case "equip": note = ""; ask("equip", i); break;
            case "save": note = ""; ask("save", i); break;
            case "rename": editing = i; render(); break;
            case "ok": {
                const inp = root.querySelector(".nm input");
                const v = inp ? inp.value.trim() : "";
                const at = editing;
                editing = -1;
                if (v && at >= 0) ask("rename", at, v); else render();
                break;
            }
            case "pick":
                editing = -1;
                view = "pick";
                pick = { slot: i, piece: btn.dataset.p, items: null, current: "", filter: "" };
                note = "";
                render();
                ask("items", i, "", pick.piece);
                break;
            case "set": {
                const p = pick;
                view = "slots";
                pick = null;
                if (p) ask("set", p.slot, btn.dataset.n || "", p.piece);
                break;
            }
            case "back": view = "slots"; pick = null; note = ""; render(); break;
            case "clear":
                if (armedClear === i) { armedClear = -1; clearTimeout(armTimer); ask("clear", i); }
                else {
                    armedClear = i;
                    clearTimeout(armTimer);
                    armTimer = setTimeout(() => { armedClear = -1; render(); }, 3000);
                    render();
                }
                break;
        }
    }
    function showView(v) { view = v; pick = null; editing = -1; render(); }
    function open() {
        css();
        if (!root) {
            root = document.createElement("div");
            root.className = "lo";
            root.innerHTML = `<div class="hd"><b>Loadouts</b><button class="rd q" title="How it works">?</button>` +
                `<button class="rd x" title="Close">\u2715</button></div><div class="bd"></div><div class="ft"></div>`;
            root.querySelector(".x").addEventListener("click", close);
            root.querySelector(".rd.q").addEventListener("click", () => showView(view === "help" ? "slots" : "help"));
            root.addEventListener("click", e => {
                const b = e.target.closest("button[data-a]");
                if (b && !b.disabled) act(b.dataset.a, Number(b.dataset.i), b);
            });
            root.addEventListener("keydown", e => {
                if (e.key === "Enter" && e.target.tagName === "INPUT" && editing >= 0) act("ok", editing, null);
                else if (e.key === "Escape") { if (editing >= 0) { editing = -1; render(); } else if (view !== "slots") showView("slots"); }
            });
            document.body.appendChild(root);
            window.addEventListener("resize", place);
        }
        note = ""; editing = -1; armedClear = -1; view = "slots"; pick = null;
        root.style.display = "";
        place();
        render();
        ask("list", -1);
    }
    function close() { if (root) root.style.display = "none"; editing = -1; view = "slots"; pick = null; }
    function isOpen() { return !!root && root.style.display !== "none"; }
    function update(msg) {
        state = msg || null;
        waiting = false;
        if (msg && msg.msg) { note = String(msg.msg); noteOk = msg.ok !== false; }
        if (root && view === "pick" && pick && pick.items && state && state.inGame) {
            const ft = root.querySelector(".ft");
            ft.textContent = note;
            ft.classList.toggle("bad", !!note && !noteOk);
            return;
        }
        render();
    }
    function items(msg) {
        if (!msg || view !== "pick" || !pick || msg.slot !== pick.slot || msg.piece !== pick.piece) return;
        pick.items = Array.isArray(msg.items) ? msg.items.map(String) : [];
        pick.current = String(msg.current || "");
        render();
    }
    window.__mvsLoadouts = {
        open, close, update, items, isOpen,
        back: () => {
            const up = isOpen();
            if (up && editing >= 0) { editing = -1; render(); return true; }
            if (up && view !== "slots") { showView("slots"); return true; }
            close();
            return up;
        },
        toggle: () => (isOpen() ? close() : open())
    };
})();
