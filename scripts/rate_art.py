#!/usr/bin/env python3
"""The rating page for scripts/art_trials.py's pictures: http://127.0.0.1:8777 (this PC only).

Tabs Rooms / Weapons / Armour, each picture under its room or item, in a mixed order with the look hidden, so the
rating is blind. Love / OK / No (keys 1 / 2 / 3, arrows to move, Enter for the big view, Esc to close it). Ratings are
saved at once to art/redo/_rate/ratings.json; new pictures show up while the queue keeps making them.

  python scripts/rate_art.py [--open]
"""
import json
import sys
import threading
import time
import webbrowser
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "art" / "redo" / "_rate"
RATINGS = OUT / "ratings.json"
PORT = 8777
LOCK = threading.Lock()


def entries() -> list[dict]:
    path = OUT / "manifest.jsonl"
    if not path.exists():
        return []
    rows = []
    for line in path.read_text(encoding="utf-8").splitlines():
        try:
            e = json.loads(line)
        except json.JSONDecodeError:
            continue
        rows.append({k: e[k] for k in ("file", "thumb", "group", "key", "name")})
    return rows


def ratings() -> dict:
    return json.loads(RATINGS.read_text(encoding="utf-8")) if RATINGS.exists() else {}


PAGE = r"""<!doctype html><html><head><meta charset="utf-8"><title>Rate the pictures</title><style>
*{box-sizing:border-box}body{margin:0;background:#1f1d24;color:#ece4d2;font:15px system-ui,sans-serif}
header{position:sticky;top:0;z-index:2;background:#2b2832;display:flex;gap:8px;align-items:center;padding:10px 16px}
.tab{background:none;border:0;color:#b9b0a0;font:600 16px system-ui;padding:8px 14px;border-radius:6px;cursor:pointer}
.tab.on{background:#4a4556;color:#fff}.grow{flex:1}#count{color:#b9b0a0}
.chk{color:#b9b0a0;display:flex;gap:6px;align-items:center;cursor:pointer}
.go{background:#c9a24a;color:#1f1d24;border:0;border-radius:6px;font:700 15px system-ui;padding:8px 14px;cursor:pointer}
section{padding:6px 16px 14px}h2{font-size:17px;margin:12px 0 8px;font-weight:600}h2 span{color:#8d8597;font-weight:400}
.row{display:flex;flex-wrap:wrap;gap:8px}.t{position:relative;cursor:pointer;border-radius:6px;overflow:hidden;background:#4a4e5c;outline:3px solid transparent}
.t img{display:block;height:150px}.t.sel{outline-color:#fff}.b{position:absolute;right:6px;top:6px;width:26px;height:26px;border-radius:50%;
font:700 15px/26px system-ui;text-align:center}.love .b{background:#e0b440;color:#1f1d24}.ok .b{background:#8d8597;color:#fff}.no .b{background:#c4473f;color:#fff}
.no img{opacity:.45}#big{position:fixed;inset:0;z-index:5;background:#141218;display:none;flex-direction:column}
#big.on{display:flex}#bigimg{flex:1;min-height:0;display:flex;align-items:center;justify-content:center}
#bigimg img{max-width:100%;max-height:100%;object-fit:contain;background:#4a4e5c}
#bar{display:flex;gap:12px;align-items:center;justify-content:center;padding:12px}
#bar .n{color:#b9b0a0;min-width:260px;text-align:center}
.r{border:0;border-radius:8px;font:700 17px system-ui;padding:12px 26px;cursor:pointer;color:#fff}
.r.l{background:#c99a2a}.r.o{background:#6c6577}.r.x{background:#b13d36}.r.cur{outline:3px solid #fff}
.nav{background:#38343f;color:#fff;border:0;border-radius:8px;font:700 17px system-ui;padding:12px 18px;cursor:pointer}
#empty{padding:40px;color:#b9b0a0}</style></head><body>
<header><button class="tab" data-g="rooms">Rooms</button><button class="tab" data-g="weapons">Weapons</button>
<button class="tab" data-g="armour">Armour</button><span class="grow"></span>
<label class="chk"><input type="checkbox" id="unrated">Not rated only</label><span id="count"></span>
<button class="go" id="start">Rate one by one</button></header><main id="main"></main>
<div id="big"><div id="bigimg"><img id="bi"></div><div id="bar"><button class="nav" id="prev">&larr;</button>
<button class="r l" data-v="love">Love (1)</button><button class="r o" data-v="ok">OK (2)</button><button class="r x" data-v="no">No (3)</button>
<span class="n" id="where"></span><button class="nav" id="next">&rarr;</button><button class="nav" id="close">Close (Esc)</button></div></div>
<script>
let all=[],rt={},tab='rooms',list=[],sel=-1;const SH={love:'♥',ok:'•',no:'✕'};
const groupOf=e=>e.group=='worn'?'armour':e.group;
function h(s){let x=2166136261;for(const c of s){x^=c.charCodeAt(0);x=Math.imul(x,16777619)}return x>>>0}
async function load(){const d=await (await fetch('/data')).json();all=d.items;rt=d.ratings;}
function view(){const only=document.getElementById('unrated').checked;
 const items=all.filter(e=>groupOf(e)==tab);const keys=[];const by={};
 for(const e of items){if(!by[e.key]){by[e.key]=[];keys.push(e.key)}by[e.key].push(e)}
 list=[];const groups=[];
 for(const k of keys){let g=by[k].slice().sort((a,b)=>h(a.file)-h(b.file));const n=g.length,done=g.filter(e=>rt[e.file]).length;
  if(only)g=g.filter(e=>!rt[e.file]);groups.push({name:by[k][0].name,g,n,done,start:list.length});list.push(...g)}
 return {groups,items}}
function render(){const {groups,items}=view();const m=document.getElementById('main');
 document.querySelectorAll('.tab').forEach(b=>b.classList.toggle('on',b.dataset.g==tab));
 const done=items.filter(e=>rt[e.file]).length;document.getElementById('count').textContent=`${done} / ${items.length} rated`;
 if(!items.length){m.innerHTML='<div id="empty">No pictures here yet. They keep coming: this page picks them up every minute.</div>';return}
 m.innerHTML=groups.filter(x=>x.g.length).map(x=>`<section><h2>${x.name} <span>${x.done} / ${x.n}</span></h2><div class="row">`+
  x.g.map((e,i)=>`<div class="t ${rt[e.file]?rt[e.file].v:''} ${x.start+i==sel?'sel':''}" data-i="${x.start+i}"><img loading="lazy" src="/img/${e.thumb}"><div class="b">${rt[e.file]?SH[rt[e.file].v]:''}</div></div>`).join('')+
  '</div></section>').join('');}
function mark(i){const e=list[i];if(!e)return;const el=document.querySelector(`.t[data-i="${i}"]`);if(!el)return;
 el.className=`t ${rt[e.file]?rt[e.file].v:''} ${i==sel?'sel':''}`;el.querySelector('.b').textContent=rt[e.file]?SH[rt[e.file].v]:'';}
function open(i){if(!list.length)return;sel=Math.max(0,Math.min(list.length-1,i));const e=list[sel];
 document.getElementById('bi').src='/img/'+e.file;document.getElementById('big').classList.add('on');
 const v=rt[e.file]&&rt[e.file].v;document.querySelectorAll('.r').forEach(b=>b.classList.toggle('cur',b.dataset.v==v));
 document.getElementById('where').textContent=`${e.name} · ${sel+1} / ${list.length}`;
 const nx=list[sel+1];if(nx)(new Image()).src='/img/'+nx.file;}
function close(){document.getElementById('big').classList.remove('on');render();
 const el=document.querySelector('.t.sel');if(el)el.scrollIntoView({block:'center'})}
async function rate(v){const e=list[sel];if(!e)return;const prev=rt[e.file]&&rt[e.file].v;
 if(prev==v){delete rt[e.file];v=''}else rt[e.file]={v,at:Date.now()};
 fetch('/rate',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({file:e.file,v})});
 mark(sel);if(document.getElementById('big').classList.contains('on')){if(v&&sel<list.length-1)open(sel+1);else open(sel)}}
document.querySelectorAll('.tab').forEach(b=>b.onclick=()=>{tab=b.dataset.g;sel=-1;render();scrollTo(0,0)});
document.getElementById('unrated').onchange=()=>{sel=-1;render()};
document.getElementById('main').onclick=ev=>{const t=ev.target.closest('.t');if(t)open(+t.dataset.i)};
document.getElementById('start').onclick=()=>{const i=list.findIndex(e=>!rt[e.file]);open(i<0?0:i)};
document.querySelectorAll('.r').forEach(b=>b.onclick=()=>rate(b.dataset.v));
document.getElementById('prev').onclick=()=>open(sel-1);document.getElementById('next').onclick=()=>open(sel+1);
document.getElementById('close').onclick=close;
addEventListener('keydown',ev=>{const big=document.getElementById('big').classList.contains('on');
 if(ev.key=='1')rate('love');else if(ev.key=='2')rate('ok');else if(ev.key=='3')rate('no');
 else if(ev.key=='ArrowRight'){big?open(sel+1):(sel=Math.min(list.length-1,sel+1),render())}
 else if(ev.key=='ArrowLeft'){big?open(sel-1):(sel=Math.max(0,sel-1),render())}
 else if(ev.key=='Enter'&&!big)open(sel<0?0:sel);else if(ev.key=='Escape'&&big)close();else return;ev.preventDefault()});
load().then(render);
setInterval(async()=>{const n=all.length;await load();if(all.length!=n&&!document.getElementById('big').classList.contains('on')){const y=scrollY;render();scrollTo(0,y)}},60000);
</script></body></html>"""


class Handler(BaseHTTPRequestHandler):
    def log_message(self, *args):  # quiet
        pass

    def send(self, code: int, body: bytes, kind: str) -> None:
        self.send_response(code)
        self.send_header("Content-Type", kind)
        self.send_header("Content-Length", str(len(body)))
        self.send_header("Cache-Control", "no-store" if kind.startswith(("text/html", "application/json")) else "max-age=86400")
        self.end_headers()
        self.wfile.write(body)

    def do_GET(self) -> None:
        if self.path in ("/", "/index.html"):
            self.send(200, PAGE.encode("utf-8"), "text/html; charset=utf-8")
        elif self.path == "/data":
            with LOCK:
                body = json.dumps({"items": entries(), "ratings": ratings()})
            self.send(200, body.encode("utf-8"), "application/json")
        elif self.path.startswith("/img/"):
            path = (OUT / self.path[5:]).resolve()
            if OUT.resolve() not in path.parents or not path.is_file() or path.suffix not in (".png", ".jpg"):
                self.send(404, b"", "text/plain")
                return
            self.send(200, path.read_bytes(), "image/png" if path.suffix == ".png" else "image/jpeg")
        else:
            self.send(404, b"", "text/plain")

    def do_POST(self) -> None:
        if self.path != "/rate":
            self.send(404, b"", "text/plain")
            return
        body = json.loads(self.rfile.read(int(self.headers.get("Content-Length", 0))))
        with LOCK:
            r = ratings()
            if body.get("v") in ("love", "ok", "no"):
                r[body["file"]] = {"v": body["v"], "at": time.strftime("%Y-%m-%d %H:%M:%S")}
            else:
                r.pop(body["file"], None)
            tmp = RATINGS.with_suffix(".tmp")
            tmp.write_text(json.dumps(r, indent=1), encoding="utf-8")
            tmp.replace(RATINGS)
        self.send(200, b"{}", "application/json")


def main() -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    url = f"http://127.0.0.1:{PORT}"
    try:
        server = ThreadingHTTPServer(("127.0.0.1", PORT), Handler)
    except OSError:  # already running: just open it
        webbrowser.open(url)
        return
    print(f"Rating page: {url}  (close this window to stop it)", flush=True)
    if "--open" in sys.argv:
        webbrowser.open(url)
    server.serve_forever()


if __name__ == "__main__":
    main()
