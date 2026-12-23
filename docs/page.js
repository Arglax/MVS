(function(){
// hero: the side buttons in the real screenshots open the real screens
// id: name, text, picture, which rail the picture shows
var F={
 quests:["Quests","Items needed, where they drop and the rewards, all in one window.","g"],
 bag:["Bag","A bigger bag with search, so you find that sword in seconds.","g"],
 quick:["Quick","Big buttons to fight, open windows, hide players and travel.","g"],
 guide:["Guide","Stuck? Every MVS page has help in plain words.","g"],
 game:["Game","The AQW you know, with big buttons on both sides.","g"],
 bot:["Bot tools","Double-tap the shield and the side buttons turn into bot tools.","b"],
 login:["Accounts","Save your accounts and log in with one tap.","b"],
 repo:["Scripts","Search 2,000+ community scripts and tap Start.","b"],
 army:["Army","Run several accounts at once, each in its own client.","b"],
 options:["Options","Let MVS pick the best enhancements for your class.","b"],
 streamer:["Streamer Mode","Record or stream without showing your name, guild or gold.","b"]};
// rail: side, height in %, feature
var R={g:[["l",8,"quests"],["r",7.5,"bag"],["r",66.8,"quick"],["r",78.4,"guide"],["r",91.5,"bot"]],
       b:[["l",22,"login"],["l",50.5,"repo"],["l",79,"army"],["r",64,"options"],["r",76.5,"streamer"],["r",91.5,"game"]]};
var d=document.querySelector("[data-demo]"),img=d.querySelector("[data-shot]"),spots=d.querySelector("[data-spots]"),text=d.querySelector("[data-text]"),picks=d.querySelector(".picks");
function show(id){
 var f=F[id];img.src="img/"+id+".webp";img.alt="MVS on a phone: "+f[1];
 text.innerHTML="<b>"+f[0]+"</b>"+f[1];
 spots.innerHTML="";R[f[2]].forEach(function(s){var b=document.createElement("button");b.type="button";b.className="spot "+s[0];b.style.top=s[1]+"%";b.tabIndex=-1;b.title=s[2]=="bot"?"Switch to bot tools":s[2]=="game"?"Back to the game":F[s[2]][0];b.setAttribute("aria-label",b.title);b.setAttribute("aria-pressed",s[2]==id);b.onclick=function(){show(s[2])};spots.appendChild(b)});
 picks.querySelectorAll("button").forEach(function(b){b.setAttribute("aria-pressed",b.dataset.id==id)});
}
Object.keys(F).forEach(function(id){var b=document.createElement("button");b.type="button";b.dataset.id=id;b.textContent=F[id][0];b.onclick=function(){show(id)};picks.appendChild(b)});
show("quests");
addEventListener("load",function(){Object.keys(F).forEach(function(id){new Image().src="img/"+id+".webp"})});

// clips play only while on screen, and never by themselves with reduced motion
var calm=matchMedia("(prefers-reduced-motion:reduce)").matches;
var see=new IntersectionObserver(function(es){es.forEach(function(e){e.isIntersecting?e.target.play().catch(function(){}):e.target.pause()})},{threshold:.3});
function clip(v){if(calm)v.controls=true;else see.observe(v)}
document.querySelectorAll("[data-play]").forEach(clip);

var sw=document.querySelector("[data-switch]"),view=sw.querySelector("[data-view]"),bs=sw.querySelectorAll("button");
function pick(b){
 bs.forEach(function(x){x.setAttribute("aria-pressed",x==b)});var e;
 if(b.dataset.v){e=document.createElement("video");e.src=b.dataset.v;e.muted=e.loop=e.playsInline=true;e.setAttribute("aria-label",b.dataset.alt)}
 else{e=new Image();e.src=b.dataset.i;e.alt=b.dataset.alt}
 view.replaceChildren(e);if(b.dataset.v)clip(e);
}
bs.forEach(function(b){b.onclick=function(){pick(b)}});pick(bs[0]);

// the YouTube player loads only after a tap
var y=document.querySelector("[data-yt]");
y.onclick=function(){var f=document.createElement("iframe");f.className="yt";f.src="https://www.youtube-nocookie.com/embed/"+y.dataset.yt+"?autoplay=1";f.title="MVS video";f.allow="autoplay; encrypted-media; fullscreen; picture-in-picture";f.allowFullscreen=true;y.replaceWith(f)};
})();
